using NovaStay.Data;
using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin,Reception")]
public class SearchController(HotelDbContext db) : Controller
{
    public IActionResult Index() => View();

    public async Task<IActionResult> Results(string? q)
    {
        q = q?.Trim();
        if (string.IsNullOrWhiteSpace(q) || q.Length > 100)
            return Json(Array.Empty<object>());
        var c = await db.Customers.Where(c => c.Code.Contains(q) || c.FullName.Contains(q)).Take(10).ToListAsync();
        var r = await db.Rooms.Where(r => r.Code.Contains(q) || r.Name.Contains(q)).Take(10).ToListAsync();
        var s = await db.HotelServices.Where(s => s.Code.Contains(q) || s.Name.Contains(q)).Take(10).ToListAsync();
        return Json(c.Select(x => new
        {
            type = "Khách hàng",
            name = x.Code + " · " + x.FullName,
            url = Url.Action("Index", "Customers", new
            {
                q = x.Code
            })
        }).Concat(r.Select(x => new
        {
            type = "Phòng",
            name = x.Code + " · " + x.Name,
            url = Url.Action("Index", "Rooms", new
            {
                q = x.Code
            })
        })).Concat(s.Select(x => new
        {
            type = "Dịch vụ",
            name = x.Code + " · " + x.Name,
            url = Url.Action("Index", "Services", new
            {
                q = x.Code
            })
        })));
    }
}
