using NovaStay.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Xml;
using System.Xml.Linq;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin")]
public class XmlCenterController(XmlService svc) : Controller
{
    public IActionResult Index() => View();

    public async Task<IActionResult> Export(string kind)
    {
        try
        {
            return File(XmlService.Bytes(await svc.ExportAsync(kind)), "application/xml", kind + ".xml");
        }
        catch (InvalidOperationException)
        {
            return BadRequest("Loại dữ liệu không hợp lệ.");
        }
    }

    public async Task<IActionResult> Html(string kind)
    {
        if (kind != "customers" && kind != "services")
            return BadRequest();
        return File(svc.Transform(await svc.ExportAsync(kind), "Catalog.xslt"), "text/html", kind + ".html");
    }

    [HttpPost, RequestSizeLimit(2_500_000)]
    public async Task<IActionResult> Import(string kind, IFormFile? file)
    {
        return await Run(async() =>
        {
            if (file == null || file.Length == 0 || file.Length > 2_000_000)
                throw new InvalidOperationException("Chọn tệp XML tối đa 2 MB.");
            using var s = file.OpenReadStream();
            return await svc.ImportAsync(kind, XmlService.Read(s));
        });
    }

    public async Task<IActionResult> Preview(string kind)
    {
        try
        {
            var doc = await svc.ExportAsync(kind);
            ViewBag.Kind = kind;
            return View("Preview", doc.ToString());
        }
        catch (InvalidOperationException)
        {
            return BadRequest();
        }
    }

    public async Task<IActionResult> MySqlExport()
    {
        try
        {
            return File(XmlService.Bytes(await svc.ReadMySqlAsync()), "application/xml", "dichvu_mysql.xml");
        }
        catch (InvalidOperationException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (System.Data.Common.DbException)
        {
            TempData["Error"] = "Không kết nối được MySQL; kiểm tra cấu hình.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public Task<IActionResult> Sync() => Run(async() =>
    {
        var source = await svc.ReadMySqlAsync();
        using var stream = new MemoryStream(XmlService.Bytes(source));
        return await svc.ImportAsync("services", XmlService.Read(stream));
    });

    async Task<IActionResult> Run(Func<Task<string>> f)
    {
        try
        {
            TempData["Ok"] = await f();
        }
        catch (InvalidOperationException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (XmlException)
        {
            TempData["Error"] = "XML không hợp lệ hoặc có DTD bị cấm.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Import thất bại: trùng mã/CCCD hoặc vi phạm ràng buộc. Không lưu bản ghi nào.";
        }
        catch (System.Data.Common.DbException)
        {
            TempData["Error"] = "Lỗi cơ sở dữ liệu; không hoàn tất thao tác.";
        }
        return RedirectToAction(nameof(Index));
    }
}
