using NovaStay.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Xml.Linq;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController(XmlService svc) : Controller
{
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, string? format)
    {
        var a = from?.Date ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var b = to?.Date ?? DateTime.Today;
        if (!ModelState.IsValid || b < a || b == DateTime.MaxValue.Date || (b - a).TotalDays > 366)
        {
            TempData["Error"] = "Khoảng ngày không hợp lệ, tối đa 367 ngày.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.From = a.ToString("yyyy-MM-dd");
        ViewBag.To = b.ToString("yyyy-MM-dd");
        var doc = await svc.RevenueAsync(a, b);
        if (format == "xml")
            return File(XmlService.Bytes(doc), "application/xml", "doanhthu.xml");
        if (format == "html")
            return File(svc.Transform(doc), "text/html", "doanhthu.html");
        return View(doc);
    }
}
