
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;

namespace TickIT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly TickITDbContext _context;

        public AdminController(TickITDbContext context)
        {
            _context = context;
        }

        private static readonly PasswordHasher<User> PasswordHasher = new();

        public IActionResult Dashboard()
        {
            var tickets = _context.SupportTickets
                .AsNoTracking()
                .Include(ticket => ticket.Category)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToList();

            return View("AdminDashboard", tickets);
        }

        public async Task<IActionResult> Profile()
        {
            var userIdClaim = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Challenge();

            var admin = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(user =>
                    user.UserID == userId &&
                    user.Role == "Admin");

            if (admin == null)
                return NotFound("Administrator account not found.");

            return View("AdminProfile", admin);
        }

        public async Task<IActionResult> Employees()
        {
            var employees = await _context.Users
                .AsNoTracking()
                .Where(user =>
                    user.Role != "Technician" &&
                    user.Role != "Admin")
                .OrderBy(user => user.LastName)
                .ToListAsync();

            return View("ManageEmployees", employees);
        }

        public IActionResult Technicians()
        {
            var technicians = _context.Technicians
                .AsNoTracking()
                .Include(technician => technician.User)
                .OrderBy(technician => technician.User.LastName)
                .ToList();

            return View("~/Views/Admin/ManageTechnicians.cshtml", technicians);
        }

        public IActionResult Tickets()
        {
            var tickets = _context.SupportTickets
                .AsNoTracking()
                .Include(ticket => ticket.Requester)
                .Include(ticket => ticket.Category)
                .Include(ticket => ticket.AssignedTechnician)
                    .ThenInclude(technician => technician!.User)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToList();

            return View("~/Views/Admin/AllTickets.cshtml", tickets);
        }

        public IActionResult Categories()
        {
            var categories = _context.TicketCategories
                .AsNoTracking()
                .OrderBy(category => category.CategoryName)
                .ToList();

            return View("~/Views/Admin/ManageCategories.cshtml", categories);
        }

        public IActionResult AddCategory()
        {
            return View("~/Views/Admin/AddCategory.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(
            string categoryName,
            string description,
            string status = "Active")
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ModelState.AddModelError(
                    nameof(categoryName),
                    "Category name is required.");

                return View("~/Views/Admin/AddCategory.cshtml");
            }

            _context.TicketCategories.Add(new TicketCategory
            {
                CategoryName = categoryName.Trim(),
                CategoryDescription = description?.Trim(),
                IsActive = status.Equals(
                    "Active",
                    StringComparison.OrdinalIgnoreCase)
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Categories));
        }

        // ADD EMPLOYEE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEmployee(
            string firstName,
            string lastName,
            string email,
            string contactNumber,
            string department,
            string password,
            string? role = "user",
            string? status = "Active")
        {
            var normalizedFirstName = firstName?.Trim() ?? "";
            var normalizedLastName = lastName?.Trim() ?? "";
            var normalizedEmail = email?.Trim().ToLowerInvariant() ?? "";
            var normalizedContactNumber = contactNumber?.Trim() ?? "";
            var normalizedDepartment = department?.Trim() ?? "";

            string normalizedRole;

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                normalizedRole = "Admin";
            else if (string.Equals(role, "user", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(role, "Employee", StringComparison.OrdinalIgnoreCase))
                normalizedRole = "user";
            else
                normalizedRole = "";

            // VALIDATION

            if (string.IsNullOrWhiteSpace(normalizedFirstName))
                ModelState.AddModelError(
                    "firstName",
                    "First name is required.");

            if (string.IsNullOrWhiteSpace(normalizedLastName))
                ModelState.AddModelError(
                    "lastName",
                    "Last name is required.");

            if (string.IsNullOrWhiteSpace(normalizedEmail))
                ModelState.AddModelError(
                    "email",
                    "Email is required.");
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                         .IsValid(normalizedEmail))
                ModelState.AddModelError(
                    "email",
                    "Please enter a valid email address.");

            // CONTACT NUMBER VALIDATION

            if (string.IsNullOrWhiteSpace(normalizedContactNumber))
            {
                ModelState.AddModelError(
                    "contactNumber",
                    "Contact number is required.");
            }
            else if (normalizedContactNumber.Length != 11 ||
                     !normalizedContactNumber.StartsWith("09") ||
                     !normalizedContactNumber.All(char.IsDigit))
            {
                ModelState.AddModelError(
                    "contactNumber",
                    "Enter a valid 11-digit mobile number starting with 09.");
            }

            // DEPARTMENT VALIDATION

            var validDepartments = new[]
            {
                "Human Resources",
                "Finance",
                "Marketing",
                "IT",
                "Operations"
            };

            if (string.IsNullOrWhiteSpace(normalizedDepartment))
            {
                ModelState.AddModelError(
                    "department",
                    "Please select a department.");
            }
            else if (!validDepartments.Contains(normalizedDepartment))
            {
                ModelState.AddModelError(
                    "department",
                    "Please select a valid department.");
            }

            // PASSWORD VALIDATION

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError(
                    "password",
                    "Password is required.");
            else if (password.Length < 8)
                ModelState.AddModelError(
                    "password",
                    "Password must contain at least 8 characters.");

            if (string.IsNullOrWhiteSpace(normalizedRole))
                ModelState.AddModelError(
                    "",
                    "Invalid account role.");

            // CHECK DUPLICATE EMAIL

            if (!string.IsNullOrWhiteSpace(normalizedEmail) &&
                await _context.Users.AnyAsync(user =>
                    user.Email.ToLower() == normalizedEmail ||
                    user.Username.ToLower() == normalizedEmail))
            {
                ModelState.AddModelError(
                    "email",
                    "An account with this email or username already exists.");
            }

            // RETURN THE SAME VIEW IF VALIDATION FAILS

            if (!ModelState.IsValid)
            {
                return await ReturnEmployeeViewWithErrors();
            }

            // CREATE EMPLOYEE

            var newUser = new User
            {
                FirstName = normalizedFirstName,
                LastName = normalizedLastName,
                Username = normalizedEmail,
                Email = normalizedEmail,
                ContactNumber = normalizedContactNumber,
                Department = normalizedDepartment,
                Role = normalizedRole,
                AccountStatus = string.Equals(
                    status,
                    "Active",
                    StringComparison.OrdinalIgnoreCase)
                        ? "active"
                        : "inactive"
            };

            newUser.PasswordHash =
                PasswordHasher.HashPassword(newUser, password);

            try
            {
                _context.Users.Add(newUser);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Employee successfully added!";

                return RedirectToAction(nameof(Employees));
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();

                ModelState.AddModelError(
                    "",
                    "Unable to save the employee. Please try again.");

                return await ReturnEmployeeViewWithErrors();
            }
        }

        // RELOAD EMPLOYEE LIST WHILE PRESERVING VALIDATION ERRORS

        private async Task<IActionResult> ReturnEmployeeViewWithErrors()
        {
            var employees = await _context.Users
                .AsNoTracking()
                .Where(user =>
                    user.Role != "Technician" &&
                    user.Role != "Admin")
                .OrderBy(user => user.LastName)
                .ToListAsync();

            ViewBag.ShowAddEmployeeModal = true;

            return View("ManageEmployees", employees);
        }

        // ADD TECHNICIAN

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTechnician(
            string fullName,
            string email,
            string contactNumber,
            string department,
            string password,
            string status = "Active")
        {
            var name = SplitName(fullName);

            if (name is null ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Name, email, and password are required.");

                return View();
            }

            var user = new User
            {
                FirstName = name.Value.FirstName,
                LastName = name.Value.LastName,
                Username = email.Trim().ToLowerInvariant(),
                Email = email.Trim().ToLowerInvariant(),
                ContactNumber = contactNumber?.Trim() ?? "",
                Department = department?.Trim() ?? "IT Department",
                Role = "Technician",
                AccountStatus = status.ToLowerInvariant()
            };

            user.PasswordHash =
                PasswordHasher.HashPassword(user, password);

            _context.Users.Add(user);

            _context.Technicians.Add(new Technician
            {
                User = user,
                Specialization = "Technical Support",
                Availability = status.Equals(
                    "Active",
                    StringComparison.OrdinalIgnoreCase)
                        ? "Available"
                        : "Unavailable"
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Technicians));
        }

        private static (string FirstName, string LastName)? SplitName(
            string? fullName)
        {
            var parts = fullName?
                .Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return parts is { Length: >= 2 }
                ? (parts[0], string.Join(' ', parts.Skip(1)))
                : null;
        }
    }
}
