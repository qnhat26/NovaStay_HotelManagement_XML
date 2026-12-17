using NovaStay.Data;
using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin")]
public class RoomTypesController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.RoomTypes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q));
        ViewBag.Q = q;
        return View(await query.OrderBy(x => x.Code).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0)
            return View(new RoomType());
        var entity = await db.RoomTypes.FindAsync(id);
        return entity == null ? NotFound() : View(entity);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Code,Name,Capacity,Description")] RoomType f)
    {
        f.Code = (f.Code ?? "").Trim().ToUpperInvariant();
        f.Name = (f.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(f.Code) || string.IsNullOrWhiteSpace(f.Name))
            ModelState.AddModelError("", "Mã và tên là bắt buộc.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.RoomTypes.AnyAsync(x => x.Id != f.Id && x.Code == f.Code))
            ModelState.AddModelError("Code", "Mã đã tồn tại.");
        if (await db.Bookings.AnyAsync(b => b.Room.RoomTypeId == f.Id && (b.Status == BookingStatus.Reserved
            || b.Status == BookingStatus.CheckedIn) && b.Guests > f.Capacity))
            ModelState.AddModelError("Capacity", "Sức chứa không đủ cho lịch đặt hiện tại.");
        if (ModelState.IsValid)
        {
            try
            {
                if (f.Id == 0)
                    db.RoomTypes.Add(f);
                else
                {
                    var old = await db.RoomTypes.FindAsync(f.Id);
                    if (old == null)
                        return NotFound();
                    old.Code = f.Code;
                    old.Name = f.Name;
                    old.Capacity = f.Capacity;
                    old.Description = f.Description;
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
        return View(f);
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.RoomTypes.FindAsync(id);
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
}
