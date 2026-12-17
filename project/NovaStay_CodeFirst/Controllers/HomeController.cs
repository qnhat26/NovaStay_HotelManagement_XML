using NovaStay.Data;
using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize]
public class HomeController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        ViewBag.Rooms = await db.Rooms.CountAsync();
        ViewBag.Occupied = await db.Bookings.CountAsync(b => b.Status == BookingStatus.CheckedIn);
        ViewBag.Arrivals = await db.Bookings.CountAsync(b => b.Status == BookingStatus.Reserved && b.Arrival == today);
        ViewBag.Departures = await db.Bookings.CountAsync(b => b.Status == BookingStatus.CheckedIn && b.Departure <= today);
        ViewBag.Pending = await db.Invoices.CountAsync(i => i.PaidAt == null);
        ViewBag.Revenue = await db.Invoices.Where(i => i.PaidAt >= today && i.PaidAt < tomorrow).SumAsync(i =>
            (decimal?)(i.RoomAmount + i.ServiceAmount)) ?? 0m;
        return View(await db.Bookings.Include(b => b.Room).Include(b => b.Customer).OrderByDescending(b => b.Id).Take(8)
            .ToListAsync());
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
