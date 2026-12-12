
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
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
                return RedirectToAction("Dashboard", "Requester");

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

            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email.ToLower() == loginInput ||
                u.Username.ToLower() == loginInput);

            if (user == null ||
                user.AccountStatus?.ToLower() != "active")
            {
                ViewBag.Error = "Invalid login credentials or inactive account.";
                return View();
            }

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

            return RedirectToAction("Dashboard", "Requester");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Dashboard", "Requester");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string FullName,
            string Email,
            string Username,
            string PhoneNumber,
            string Address,
            string Password,
            string ConfirmPassword)
        {
            if (string.IsNullOrWhiteSpace(FullName) ||
                string.IsNullOrWhiteSpace(Email) ||
                string.IsNullOrWhiteSpace(Username) ||
                string.IsNullOrWhiteSpace(PhoneNumber) ||
                string.IsNullOrWhiteSpace(Address) ||
                string.IsNullOrWhiteSpace(Password) ||
                string.IsNullOrWhiteSpace(ConfirmPassword))
            {
                ViewBag.Error = "Please complete all required fields.";
                return View();
            }

            if (Password.Length < 8)
            {
                ViewBag.Error = "Password must contain at least 8 characters.";
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            string normalizedEmail = Email.Trim().ToLower();
            string normalizedUsername = Username.Trim();

            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                .IsValid(normalizedEmail))
            {
                ViewBag.Error = "Please enter a valid email address.";
                return View();
            }

            bool emailExists = await _context.Users.AnyAsync(u =>
                u.Email.ToLower() == normalizedEmail);

            if (emailExists)
            {
                ViewBag.Error = "This email address is already registered.";
                return View();
            }

            bool usernameExists = await _context.Users.AnyAsync(u =>
                u.Username.ToLower() == normalizedUsername.ToLower());

            if (usernameExists)
            {
                ViewBag.Error = "This username is already taken.";
                return View();
            }

            string[] nameParts = FullName.Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (nameParts.Length == 0)
            {
                ViewBag.Error = "Please enter your full name.";
                return View();
            }

            var user = new User
            {
                FirstName = nameParts[0],
                LastName = nameParts.Length > 1
                    ? string.Join(" ", nameParts.Skip(1))
                    : "",

                Username = normalizedUsername,
                Email = normalizedEmail,
                ContactNumber = PhoneNumber.Trim(),
                Address = Address.Trim(),
                Department = "General",
                Role = "user",
                AccountStatus = "active"
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                Password
            );

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Account created successfully! You can now log in.";

            return RedirectToAction(nameof(Login));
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

        public IActionResult Profile()
        {
            return View();
        }
    }
}
