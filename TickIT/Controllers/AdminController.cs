
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;

namespace TickIT.Controllers
{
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

        public IActionResult Profile()
        {
            return View("AdminProfile");
        }

        public IActionResult Employees()
        {
            var employees = _context.Users
                .AsNoTracking()
                .Where(user => user.Role != "Technician" && user.Role != "Admin")
                .OrderBy(user => user.LastName)
                .ToList();

            return View("ManageEmployees", employees);
        }

        public IActionResult AddEmployee()
        {
            return View();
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
        public IActionResult AddTechnician()
        {
            return View();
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
        public async Task<IActionResult> AddCategory(string categoryName, string description, string status = "Active")
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ModelState.AddModelError(nameof(categoryName), "Category name is required.");
                return View("~/Views/Admin/AddCategory.cshtml");
            }

            _context.TicketCategories.Add(new TicketCategory
            {
                CategoryName = categoryName.Trim(),
                CategoryDescription = description?.Trim(),
                IsActive = status.Equals("Active", StringComparison.OrdinalIgnoreCase)
            });

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEmployee(
            string fullName,
            string email,
            string contactNumber,
            string department,
            string password,
            string status = "Active")
        {
            var name = SplitName(fullName);
            if (name is null || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Name, email, and password are required.");
                return View();
            }

            var user = new User
            {
                FirstName = name.Value.FirstName,
                LastName = name.Value.LastName,
                Username = email.Trim().ToLowerInvariant(),
                Email = email.Trim().ToLowerInvariant(),
                ContactNumber = contactNumber?.Trim() ?? "",
                Department = department?.Trim() ?? "General",
                Role = "user",
                AccountStatus = status.ToLowerInvariant()
            };
            user.PasswordHash = PasswordHasher.HashPassword(user, password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Employees));
        }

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
            if (name is null || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Name, email, and password are required.");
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
            user.PasswordHash = PasswordHasher.HashPassword(user, password);

            _context.Users.Add(user);
            _context.Technicians.Add(new Technician
            {
                User = user,
                Specialization = "Technical Support",
                Availability = status.Equals("Active", StringComparison.OrdinalIgnoreCase) ? "Available" : "Unavailable"
            });

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Technicians));
        }

        private static (string FirstName, string LastName)? SplitName(string? fullName)
        {
            var parts = fullName?.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts is { Length: >= 2 }
                ? (parts[0], string.Join(' ', parts.Skip(1)))
                : null;
        }
    }
}
