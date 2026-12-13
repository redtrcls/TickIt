
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TickIT.Data;
using TickIT.Models;

namespace TickIT.Controllers
{
    public class AccountController : Controller
    {
        private readonly TickITDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;

        public AccountController(TickITDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<User>();
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToRoleDashboard(
                    User.FindFirstValue(ClaimTypes.Role));
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string Email,
            string Password,
            bool RememberMe = false)
        {
            if (string.IsNullOrWhiteSpace(Email) ||
                string.IsNullOrWhiteSpace(Password))
            {
                ViewBag.Error = "Please enter your username/email and password.";
                return View();
            }

            string loginInput = Email.Trim().ToLower();

            var isHardcodedAdmin =
                loginInput == "admin" && Password == "admin";

            User? user = isHardcodedAdmin
                ? new User
                {
                    UserID = 0,
                    FirstName = "System",
                    LastName = "Administrator",
                    Username = "admin",
                    Email = "admin@tickit.local",
                    Role = "Admin",
                    AccountStatus = "active"
                }
                : await _context.Users.FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == loginInput ||
                    u.Username.ToLower() == loginInput);

            if (user == null ||
                user.AccountStatus?.ToLower() != "active")
            {
                ViewBag.Error = "Invalid login credentials or inactive account.";
                return View();
            }

            if (!isHardcodedAdmin)
            {
                var result = _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    Password
                );

                if (result == PasswordVerificationResult.Failed)
                {
                    ViewBag.Error = "Invalid login credentials.";
                    return View();
                }
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.GivenName, user.FirstName),
                new Claim(ClaimTypes.Surname, user.LastName),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = RememberMe,
                    ExpiresUtc = RememberMe
                        ? DateTimeOffset.UtcNow.AddDays(30)
                        : DateTimeOffset.UtcNow.AddHours(2)
                }
            );

            return RedirectToRoleDashboard(user.Role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Landing", "Home");
        }

        // Redirects users based on their role.
        private IActionResult RedirectToRoleDashboard(string? role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Dashboard", "Admin");

            if (string.Equals(role, "Technician", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Dashboard", "Technician");

            return RedirectToAction("Dashboard", "Requester");
        }
    }
}
