using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace NovaStay.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController(UserManager<AppUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await users.Users.OrderBy(x => x.UserName).ToListAsync();
        var roles = new Dictionary<string, string>();
        foreach (var u in list)
            roles[u.Id] = string.Join(", ", await users.GetRolesAsync(u));
        ViewBag.Roles = roles;
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new StaffForm());

    [HttpPost]
    public async Task<IActionResult> Create(StaffForm f)
    {
        if (f.Role != "Admin" && f.Role != "Reception")
            ModelState.AddModelError("Role", "Vai trò không hợp lệ.");
        if (ModelState.IsValid)
        {
            var u = new AppUser
            {
                UserName = f.UserName.Trim(),
                FullName = f.FullName.Trim()
            };
            var result = await users.CreateAsync(u, f.Password);
            if (result.Succeeded)
            {
                var r = await users.AddToRoleAsync(u, f.Role);
                if (r.Succeeded)
                {
                    TempData["Ok"] = "Đã tạo tài khoản.";
                    return RedirectToAction(nameof(Index));
                }
                await users.DeleteAsync(u);
                result = r;
            }
            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);
        }
        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(string id)
    {
        var u = await users.FindByIdAsync(id);
        if (u == null)
            return NotFound();
        if (await users.IsInRoleAsync(u, "Admin") || u.Id == users.GetUserId(User))
        {
            TempData["Error"] = "Không khóa tài khoản quản trị.";
            return RedirectToAction(nameof(Index));
        }
        var locked = u.LockoutEnd > DateTimeOffset.UtcNow.AddDays(1);
        var r = await users.SetLockoutEndDateAsync(u, locked ? null : DateTimeOffset.UtcNow.AddYears(10));
        if (r.Succeeded)
        {
            await users.UpdateSecurityStampAsync(u);
            TempData["Ok"] = "Đã cập nhật tài khoản.";
        }
        else
            TempData["Error"] = "Không thể cập nhật.";
        return RedirectToAction(nameof(Index));
    }
}
