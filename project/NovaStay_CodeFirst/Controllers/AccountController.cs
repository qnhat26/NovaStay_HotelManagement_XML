using NovaStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace NovaStay.Controllers;

public class AccountController(SignInManager<AppUser> signIn, UserManager<AppUser> users) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index",
        "Home") : View(new LoginForm());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (ModelState.IsValid)
        {
            var userName = form.UserName.Trim();
            var result = await signIn.PasswordSignInAsync(userName, form.Password, false, true);
            if (result.Succeeded)
                return RedirectToAction("Index", "Home");
            if (result.IsLockedOut)
            {
                var user = await users.FindByNameAsync(userName);
                // Cùng quy ước với StaffController.Toggle: khóa dài hạn > 1 ngày.
                var manuallyLocked = user?.LockoutEnd is DateTimeOffset lockoutEnd
                    && lockoutEnd > DateTimeOffset.UtcNow.AddDays(1);
                ModelState.AddModelError("",
                    manuallyLocked ? "Tài khoản đã bị quản trị viên khóa. Vui lòng liên hệ quản trị viên để mở khóa." : "Tạm khóa đăng nhập 10 phút do nhập sai mật khẩu nhiều lần.");
            }
            else
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
            }
        }
        return View(form);
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Denied() => View();

    [Authorize, HttpGet]
    public IActionResult Password() => View(new PasswordForm());

    [Authorize, HttpPost]
    public async Task<IActionResult> Password(PasswordForm f)
    {
        if (ModelState.IsValid)
        {
            var u = await users.GetUserAsync(User);
            if (u == null)
                return Challenge();
            var result = await users.ChangePasswordAsync(u, f.Current, f.NewPassword);
            if (result.Succeeded)
            {
                await signIn.RefreshSignInAsync(u);
                TempData["Ok"] = "Đã đổi mật khẩu.";
                return RedirectToAction("Index", "Home");
            }
            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);
        }
        return View(f);
    }
}
