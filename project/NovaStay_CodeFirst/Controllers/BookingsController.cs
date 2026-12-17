using NovaStay.Data;
using NovaStay.Models;
using NovaStay.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin,Reception")]
public class BookingsController(HotelDbContext db, BookingService svc) : Controller
{
    public async Task<IActionResult> Index(string? q, BookingStatus? status)
    {
        var query = db.Bookings.Include(x => x.Customer).Include(x => x.Room).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(b => b.Customer.FullName.Contains(q) || b.Room.Code.Contains(q));
        if (status.HasValue)
            query = query.Where(b => b.Status == status);
        ViewBag.Q = q;
        ViewBag.Status = status;
        return View(await query.OrderByDescending(b => b.Id).ToListAsync());
    }

    public async Task<IActionResult> Availability(DateTime? arrival, DateTime? departure, int guests = 1)
    {
        var a = arrival?.Date ?? DateTime.Today;
        var d = departure?.Date ?? DateTime.Today.AddDays(1);
        ViewBag.Arrival = a.ToString("yyyy-MM-dd");
        ViewBag.Departure = d.ToString("yyyy-MM-dd");
        ViewBag.Guests = guests;
        if (!ModelState.IsValid || a < DateTime.Today || d <= a || (d - a).Days > 365 || guests < 1 || guests > 30)
        {
            ModelState.AddModelError("", "Khoảng ngày hoặc số khách không hợp lệ.");
            return View(new List<Room>());
        }
        var rooms = await db.Rooms.Include(r => r.RoomType).Where(r => r.Condition != RoomCondition.Maintenance
            && r.RoomType!.Capacity >= guests && !db.Bookings.Any(b => b.RoomId == r.Id
            && (b.Status == BookingStatus.Reserved || b.Status == BookingStatus.CheckedIn) && b.Arrival < d
            && b.Departure > a)).OrderBy(r => r.NightlyRate).ToListAsync();
        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0, int roomId = 0, DateTime? arrival = null, DateTime? departure = null,
        int guests = 1)
    {
        var f = new BookingForm
        {
            RoomId = roomId,
            Arrival = arrival?.Date ?? DateTime.Today,
            Departure = departure?.Date ?? DateTime.Today.AddDays(1),
            Guests = guests
        };
        if (id != 0)
        {
            var b = await db.Bookings.FindAsync(id);
            if (b == null)
                return NotFound();
            if (b.Status != BookingStatus.Reserved) return RedirectToAction(nameof(Detail), new
            {
                id
            });
            f = new BookingForm
            {
                Id = id,
                CustomerId = b.CustomerId,
                RoomId = b.RoomId,
                Arrival = b.Arrival,
                Departure = b.Departure,
                Guests = b.Guests,
                Notes = b.Notes
            };
        }
        await Options(f);
        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(BookingForm f)
    {
        if (ModelState.IsValid) try
        {
            var id = await svc.SaveAsync(f);
            TempData["Ok"] = "Đã lưu đặt phòng.";
            return RedirectToAction(nameof(Detail), new
            {
                id
            });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (System.Data.Common.DbException)
        {
            ModelState.AddModelError("", "Xung đột dữ liệu; thử lại.");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Không thể lưu; dữ liệu vừa thay đổi.");
        }
        await Options(f);
        return View(f);
    }

    async Task Options(BookingForm f)
    {
        ViewBag.Customers = new SelectList(await db.Customers.OrderBy(x => x.FullName).ToListAsync(), "Id", "FullName",
            f.CustomerId);
        ViewBag.Rooms = new SelectList((await db.Rooms.Include(x => x.RoomType).Where(x =>
            x.Condition != RoomCondition.Maintenance).OrderBy(x => x.Code).ToListAsync()).Select(r => new
        {
            r.Id,
            Text = $"{r.Code} · {r.RoomType!.Name} · {r.RoomType.Capacity} khách · {Labels.Money(r.NightlyRate)}"
        }), "Id", "Text", f.RoomId);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var b = await svc.Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (b == null)
            return NotFound();
        ViewBag.Services = new SelectList((await db.HotelServices.Where(x => x.IsActive).ToListAsync()).Select(s => new
        {
            s.Id,
            Text = s.Name + " · " + Labels.Money(s.Price)
        }), "Id", "Text");
        return View(b);
    }

    [HttpPost]
    public Task<IActionResult> Transition(int id, string operation) => Do(id, () => svc.TransitionAsync(id, operation));

    [HttpPost]
    public Task<IActionResult> AddUsage(int id, int serviceId, int quantity) => Do(id, () => svc.AddUsageAsync(id, serviceId,
        quantity));

    [HttpPost]
    public Task<IActionResult> RemoveUsage(int id, int usageId) => Do(id, () => svc.RemoveUsageAsync(id, usageId));

    [HttpPost]
    public Task<IActionResult> Extend(int id, DateTime departure) => Do(id, () => svc.ExtendAsync(id, departure));

    async Task<IActionResult> Do(int id, Func<Task> work)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu không hợp lệ.";
            return RedirectToAction(nameof(Detail), new
            {
                id
            });
        }
        try
        {
            await work();
            TempData["Ok"] = "Thao tác thành công.";
        }
        catch (InvalidOperationException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Xung đột dữ liệu; thử lại.";
        }
        catch (System.Data.Common.DbException)
        {
            TempData["Error"] = "Xung đột dữ liệu; thử lại.";
        }
        return RedirectToAction(nameof(Detail), new
        {
            id
        });
    }
}
