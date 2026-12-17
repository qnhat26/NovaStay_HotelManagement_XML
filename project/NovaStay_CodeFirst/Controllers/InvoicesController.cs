using NovaStay.Data;
using NovaStay.Models;
using NovaStay.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin,Reception")]
public class InvoicesController(HotelDbContext db, BookingService svc) : Controller
{
    public async Task<IActionResult> Index(string? status)
    {
        var q = db.Invoices.Include(i => i.Booking).ThenInclude(b => b.Customer).AsQueryable();
        if (status == "paid")
            q = q.Where(i => i.PaidAt != null);
        if (status == "unpaid")
            q = q.Where(i => i.PaidAt == null);
        return View(await q.OrderByDescending(i => i.Id).ToListAsync());
    }

    public async Task<IActionResult> Detail(int id)
    {
        var i = await db.Invoices.Include(x => x.Booking).ThenInclude(b => b.Customer).Include(x => x.Booking)
            .ThenInclude(b => b.Room).Include(x => x.Booking).ThenInclude(b => b.Usages).ThenInclude(u => u.HotelService)
            .SingleOrDefaultAsync(x => x.Id == id);
        return i == null ? NotFound() : View(i);
    }

    [HttpPost]
    public async Task<IActionResult> Pay(int id, PaymentMethod method)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Phương thức không hợp lệ.";
            return RedirectToAction(nameof(Detail), new
            {
                id
            });
        }
        try
        {
            await svc.PayAsync(id, method);
            TempData["Ok"] = "Đã xác nhận thanh toán đủ.";
        }
        catch (InvalidOperationException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Xung đột dữ liệu.";
        }
        catch (System.Data.Common.DbException)
        {
            TempData["Error"] = "Xung đột dữ liệu.";
        }
        return RedirectToAction(nameof(Detail), new
        {
            id
        });
    }
}
