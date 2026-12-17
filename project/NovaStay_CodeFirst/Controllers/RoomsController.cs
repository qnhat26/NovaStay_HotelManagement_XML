using NovaStay.Data;
using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin,Reception")]
public class RoomsController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.Rooms.Include(r => r.RoomType).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q));
        ViewBag.Q = q;
        ViewBag.Occupied = (await db.Bookings.Where(b => b.Status == BookingStatus.CheckedIn).Select(b => b.RoomId)
            .ToListAsync()).ToHashSet();
        return View(await query.OrderBy(x => x.Code).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        await Options();
        if (id == 0)
            return View(new Room());
        var entity = await db.Rooms.FindAsync(id);
        return entity == null ? NotFound() : View(entity);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Code,Name,RoomTypeId,NightlyRate,Floor")] Room f)
    {
        f.Code = (f.Code ?? "").Trim().ToUpperInvariant();
        f.Name = (f.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(f.Code) || string.IsNullOrWhiteSpace(f.Name))
            ModelState.AddModelError("", "Mã và tên là bắt buộc.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.Rooms.AnyAsync(x => x.Id != f.Id && x.Code == f.Code))
            ModelState.AddModelError("Code", "Mã đã tồn tại.");
        if (!await db.RoomTypes.AnyAsync(t => t.Id == f.RoomTypeId))
            ModelState.AddModelError("RoomTypeId", "Loại phòng không tồn tại.");
        if (await db.Bookings.AnyAsync(b => b.RoomId == f.Id && (b.Status == BookingStatus.Reserved
            || b.Status == BookingStatus.CheckedIn) && b.Guests > db.RoomTypes.Where(t => t.Id == f.RoomTypeId)
            .Select(t => t.Capacity).FirstOrDefault()))
            ModelState.AddModelError("RoomTypeId", "Sức chứa không đủ cho lịch đặt hiện tại.");
        if (ModelState.IsValid)
        {
            try
            {
                if (f.Id == 0)
                    db.Rooms.Add(f);
                else
                {
                    var old = await db.Rooms.FindAsync(f.Id);
                    if (old == null)
                        return NotFound();
                    old.Code = f.Code;
                    old.Name = f.Name;
                    old.RoomTypeId = f.RoomTypeId;
                    old.NightlyRate = f.NightlyRate;
                    old.Floor = f.Floor;
                }
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                TempData["Ok"] = "Đã lưu dữ liệu.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "Không thể lưu: dữ liệu trùng hoặc ràng buộc không hợp lệ.");
            }
            catch (System.Data.Common.DbException)
            {
                ModelState.AddModelError("", "Xung đột dữ liệu; thử lại.");
            }
        }
        await Options();
        return View(f);
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.Rooms.FindAsync(id);
        if (entity == null)
            return NotFound();
        db.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
            TempData["Ok"] = "Đã xóa.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa dữ liệu đang được sử dụng.";
        }
        return RedirectToAction(nameof(Index));
    }

    async Task Options()
    {
        ViewBag.Types = new SelectList(await db.RoomTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name");
    }

    [HttpPost]
    public async Task<IActionResult> Condition(int id, RoomCondition condition)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(condition) || (condition == RoomCondition.Maintenance
            && !User.IsInRole("Admin")))
        {
            TempData["Error"] = "Không có quyền hoặc trạng thái không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var r = await db.Rooms.FindAsync(id);
            if (r == null)
                return NotFound();
            if (!User.IsInRole("Admin") && r.Condition == RoomCondition.Maintenance)
            {
                TempData["Error"] = "Chỉ admin kết thúc bảo trì.";
                return RedirectToAction(nameof(Index));
            }
            if (await db.Bookings.AnyAsync(b => b.RoomId == id && b.Status == BookingStatus.CheckedIn))
            {
                TempData["Error"] = "Phòng đang có khách.";
                return RedirectToAction(nameof(Index));
            }
            if (condition == RoomCondition.Maintenance && await db.Bookings.AnyAsync(b => b.RoomId == id
                && b.Status == BookingStatus.Reserved))
            {
                TempData["Error"] = "Phòng có lịch đặt; chuyển/hủy lịch trước.";
                return RedirectToAction(nameof(Index));
            }
            r.Condition = condition;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Ok"] = "Đã cập nhật tình trạng phòng.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Xung đột dữ liệu.";
        }
        catch (System.Data.Common.DbException)
        {
            TempData["Error"] = "Xung đột dữ liệu.";
        }
        return RedirectToAction(nameof(Index));
    }
}
