using NovaStay.Data;
using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin,Reception")]
public class CustomersController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Code.Contains(q) || x.FullName.Contains(q));
        ViewBag.Q = q;
        return View(await query.OrderBy(x => x.Code).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0)
            return View(new Customer());
        var entity = await db.Customers.FindAsync(id);
        return entity == null ? NotFound() : View(entity);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Code,FullName,Phone,Email,IdentityNumber,Address")] Customer f)
    {
        f.Code = (f.Code ?? "").Trim().ToUpperInvariant();
        f.FullName = (f.FullName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(f.Code) || string.IsNullOrWhiteSpace(f.FullName))
            ModelState.AddModelError("", "Mã và tên là bắt buộc.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.Customers.AnyAsync(x => x.Id != f.Id && x.Code == f.Code))
            ModelState.AddModelError("Code", "Mã đã tồn tại.");
        f.IdentityNumber = string.IsNullOrWhiteSpace(f.IdentityNumber) ? null : f.IdentityNumber.Trim();
        if (f.IdentityNumber != null && await db.Customers.AnyAsync(x => x.Id != f.Id
            && x.IdentityNumber == f.IdentityNumber))
            ModelState.AddModelError("IdentityNumber", "CCCD đã tồn tại.");
        if (ModelState.IsValid)
        {
            try
            {
                if (f.Id == 0)
                    db.Customers.Add(f);
                else
                {
                    var old = await db.Customers.FindAsync(f.Id);
                    if (old == null)
                        return NotFound();
                    old.Code = f.Code;
                    old.FullName = f.FullName;
                    old.Phone = f.Phone;
                    old.Email = f.Email;
                    old.IdentityNumber = f.IdentityNumber;
                    old.Address = f.Address;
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
        var entity = await db.Customers.FindAsync(id);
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
