using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;

namespace PassSlot.Controllers
{
    public class AccountController : Controller
    {
        private readonly PassSlotDbContext _db;
        private readonly IPasswordHasher<User> _hasher;

        public AccountController(PassSlotDbContext db, IPasswordHasher<User> hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        // ==========================================
        // 1. ĐĂNG NHẬP (LOGIN)
        // ==========================================
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectBasedOnRole(returnUrl);
            }

            var model = new LoginViewModel
            {
                ReturnUrl = returnUrl
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedUsername = model.Username.Trim().ToLower();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác.");
                return View(model);
            }

            var verifyResult = _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác.");
                return View(model);
            }

            // Tạo danh sách Claims định danh
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("FullName", user.FullName)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

            TempData["SuccessMessage"] = $"Chào mừng trở lại, {user.FullName}!";
            return RedirectBasedOnRole(model.ReturnUrl, user.Role);
        }

        // ==========================================
        // 2. ĐĂNG KÝ (REGISTER) - MẶC ĐỊNH LÀ "PLAYER"
        // ==========================================
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectBasedOnRole(null);
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedUsername = model.Username.Trim().ToLower();
            var exists = await _db.Users.AnyAsync(u => u.Username.ToLower() == normalizedUsername);

            if (exists)
            {
                ModelState.AddModelError("Username", "Tên đăng nhập này đã được đăng ký. Vui lòng chọn tên khác.");
                return View(model);
            }

            var newUser = new User
            {
                Username = model.Username.Trim(),
                FullName = model.FullName.Trim(),
                Phone = model.Phone?.Trim(),
                Role = "Player", // Bắt buộc mặc định là Player, không cho phép leo thang quyền
                CreatedAt = DateTime.UtcNow,
                PasswordHash = ""
            };

            newUser.PasswordHash = _hasher.HashPassword(newUser, model.Password);

            _db.Users.Add(newUser);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đăng ký tài khoản Người chơi thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // 3. ĐĂNG XUẤT (LOGOUT)
        // ==========================================
        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Bạn đã đăng xuất an toàn khỏi hệ thống.";
            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // 4. TRUY CẬP BỊ TỪ CHỐI (ACCESS DENIED - HTTP 403)
        // ==========================================
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View();
        }

        // Helper điều hướng theo vai trò
        private IActionResult RedirectBasedOnRole(string? returnUrl, string? userRole = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && !returnUrl.Contains("/Account/Login"))
            {
                return Redirect(returnUrl);
            }

            var role = userRole ?? User.FindFirstValue(ClaimTypes.Role);
            if (role == "Admin" || role == "CourtOwner")
            {
                return RedirectToAction("Index", "CourtOwner");
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
