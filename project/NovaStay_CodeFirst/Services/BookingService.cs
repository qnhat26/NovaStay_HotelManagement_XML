using System.Data;
using NovaStay.Data;
using NovaStay.Models;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Services;

public class BookingService(HotelDbContext db)
{
    public IQueryable<Booking> Query() => db.Bookings.Include(x => x.Customer).Include(x => x.Room)
        .ThenInclude(r => r.RoomType).Include(x => x.Usages).ThenInclude(u => u.HotelService).Include(x => x.Invoice);

    public async Task<int> SaveAsync(BookingForm f)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var arrival = f.Arrival.Date;
        var departure = f.Departure.Date;
        if (arrival < DateTime.Today || departure <= arrival || (departure - arrival).Days > 365)
            throw new InvalidOperationException("Ngày nhận phải từ hôm nay; thời gian lưu trú từ 1 đến 365 đêm.");
        var room = await db.Rooms.Include(x => x.RoomType).SingleOrDefaultAsync(x => x.Id == f.RoomId)
            ?? throw new InvalidOperationException("Phòng không tồn tại.");
        if (room.Condition == RoomCondition.Maintenance)
            throw new InvalidOperationException("Phòng đang bảo trì.");
        if (f.Guests < 1 || f.Guests > room.RoomType!.Capacity)
            throw new InvalidOperationException("Số khách vượt sức chứa phòng.");
        if (!await db.Customers.AnyAsync(x => x.Id == f.CustomerId))
            throw new InvalidOperationException("Khách hàng không tồn tại.");
        if (await db.Bookings.AnyAsync(x => x.Id != f.Id && x.RoomId == f.RoomId && (x.Status == BookingStatus.Reserved
            || x.Status == BookingStatus.CheckedIn) && x.Arrival < departure && x.Departure > arrival))
            throw new InvalidOperationException("Phòng đã có lịch đặt trùng khoảng ngày.");
        var b = f.Id == 0 ? new Booking() : await db.Bookings.FindAsync(f.Id)
            ?? throw new InvalidOperationException("Không tìm thấy đặt phòng.");
        if (b.Status != BookingStatus.Reserved)
            throw new InvalidOperationException("Chỉ sửa phiếu chưa nhận phòng.");
        if (b.Id == 0 || b.RoomId != f.RoomId)
            b.NightlyRate = room.NightlyRate;
        b.CustomerId = f.CustomerId;
        b.RoomId = f.RoomId;
        b.Arrival = arrival;
        b.Departure = departure;
        b.Guests = f.Guests;
        b.Notes = f.Notes;
        if (b.Id == 0)
            db.Bookings.Add(b);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return b.Id;
    }

    public async Task TransitionAsync(int id, string action)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var b = await Query().SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new InvalidOperationException("Không tìm thấy phiếu.");
        switch (action)
        {
            case "checkin" when b.Status == BookingStatus.Reserved:
                if (DateTime.Today != b.Arrival.Date)
                    throw new InvalidOperationException("Chỉ nhận phòng đúng ngày đã đặt; sửa lịch trước nếu cần.");
                if (b.Room.Condition != RoomCondition.Ready || await db.Bookings.AnyAsync(x => x.Id != id
                    && x.RoomId == b.RoomId && x.Status == BookingStatus.CheckedIn))
                    throw new InvalidOperationException("Phòng chưa sẵn sàng hoặc đang có khách.");
                b.Status = BookingStatus.CheckedIn;
                b.CheckedInAt = DateTime.Now;
                break;
            case "cancel" when b.Status == BookingStatus.Reserved:
                b.Status = BookingStatus.Cancelled;
                break;
            case "checkout" when b.Status == BookingStatus.CheckedIn:
                // Trả sớm vẫn thu đủ số đêm đã đặt.
                if (DateTime.Today > b.Departure.Date)
                    throw new InvalidOperationException("Quá ngày trả; dùng chức năng gia hạn trước khi trả phòng.");
                b.Status = BookingStatus.CheckedOut;
                b.CheckedOutAt = DateTime.Now;
                b.Room.Condition = RoomCondition.Cleaning;
                db.Invoices.Add(new Invoice
                {
                    BookingId = b.Id,
                    RoomAmount = b.RoomTotal,
                    ServiceAmount = b.ServiceTotal
                });
                break;
            default:
                throw new InvalidOperationException("Trạng thái không cho phép thao tác này.");
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task ExtendAsync(int id, DateTime departure)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var b = await db.Bookings.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy phiếu.");
        departure = departure.Date;
        if (b.Status != BookingStatus.CheckedIn || departure <= b.Departure || departure < DateTime.Today
            || (departure - b.Arrival).Days > 365)
            throw new InvalidOperationException("Ngày gia hạn phải sau ngày trả cũ, không trước hôm nay, tối đa 365 đêm.");
        if (await db.Bookings.AnyAsync(x => x.Id != id && x.RoomId == b.RoomId && (x.Status == BookingStatus.Reserved
            || x.Status == BookingStatus.CheckedIn) && x.Arrival < departure && x.Departure > b.Arrival))
            throw new InvalidOperationException("Gia hạn trùng lịch đặt khác.");
        b.Departure = departure;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task AddUsageAsync(int id, int serviceId, int quantity)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (quantity < 1 || quantity > 1000)
            throw new InvalidOperationException("Số lượng từ 1 đến 1000.");
        if (!await db.Bookings.AnyAsync(x => x.Id == id && x.Status == BookingStatus.CheckedIn))
            throw new InvalidOperationException("Chỉ thêm dịch vụ khi đang lưu trú.");
        var s = await db.HotelServices.SingleOrDefaultAsync(x => x.Id == serviceId && x.IsActive)
            ?? throw new InvalidOperationException("Dịch vụ không khả dụng.");
        db.ServiceUsages.Add(new ServiceUsage
        {
            BookingId = id,
            HotelServiceId = s.Id,
            Quantity = quantity,
            UnitPrice = s.Price
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task RemoveUsageAsync(int id, int usageId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var u = await db.ServiceUsages.Include(x => x.Booking).SingleOrDefaultAsync(x => x.Id == usageId
            && x.BookingId == id);
        if (u == null || u.Booking.Status != BookingStatus.CheckedIn)
            throw new InvalidOperationException("Không thể xóa dịch vụ.");
        db.Remove(u);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task PayAsync(int id, PaymentMethod method)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var i = await db.Invoices.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy hóa đơn.");
        if (i.PaidAt != null || !Enum.IsDefined(method))
            throw new InvalidOperationException("Hóa đơn đã thanh toán hoặc phương thức không hợp lệ.");
        i.PaidAt = DateTime.Now;
        i.Method = method;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
