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

        private static readonly string[] ValidDepartments =
        {
            "Human Resources",
            "Finance",
            "Marketing",
            "IT",
            "Operations"
        };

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

            // Technicians who can take a ticket: account is active and they have not set themselves Unavailable.
            ViewBag.AssignableTechnicians = _context.Technicians
                .AsNoTracking()
                .Include(technician => technician.User)
                .Where(technician =>
                    technician.User.AccountStatus.ToLower() == "active" &&
                    technician.Availability != null &&
                    (technician.Availability.ToLower() == "available" ||
                     technician.Availability.ToLower() == "busy"))
                .OrderBy(technician => technician.User.LastName)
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

            if (string.IsNullOrWhiteSpace(normalizedDepartment))
            {
                ModelState.AddModelError(
                    "department",
                    "Please select a department.");
            }
            else if (!ValidDepartments.Contains(normalizedDepartment))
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
                TempData["Error"] =
                    "Name (first and last), email, and password are required.";

                return RedirectToAction(nameof(Technicians));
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

        private static (string FirstName, string LastName)? SplitName(string? fullName)
        {
            var parts = fullName?
                .Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return parts is { Length: >= 2 }
                ? (parts[0], string.Join(' ', parts.Skip(1)))
                : null;
        }

        private static bool IsValidMobile(string? number) =>
            !string.IsNullOrWhiteSpace(number) &&
            number.Length == 11 &&
            number.StartsWith("09") &&
            number.All(char.IsDigit);

        private static bool IsFinished(string? status) =>
            string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(status, "Closed", StringComparison.OrdinalIgnoreCase);

        // ---------------------------------------------------------------------------
        // 1. MANAGE EMPLOYEE -> Save Changes / Terminate
        // ---------------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEmployee(
            int userId,
            string firstName,
            string lastName,
            string email,
            string? contactNumber,
            string department,
            string status,
            string? newPassword)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.UserID == userId &&
                u.Role != "Technician" &&
                u.Role != "Admin");

            if (user == null)
                return NotFound("Employee not found.");

            var first = firstName?.Trim() ?? "";
            var last = lastName?.Trim() ?? "";
            var mail = email?.Trim().ToLowerInvariant() ?? "";
            var contact = contactNumber?.Trim() ?? "";
            var dept = department?.Trim() ?? "";

            string? error = null;

            if (first == "" || last == "")
                error = "First name and last name are required.";
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(mail))
                error = "Please enter a valid email address.";
            else if (!IsValidMobile(contact))
                error = "Enter a valid 11-digit mobile number starting with 09.";
            else if (!ValidDepartments.Contains(dept))
                error = "Please select a valid department.";
            else if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 8)
                error = "Password must contain at least 8 characters.";
            else if (await _context.Users.AnyAsync(u =>
                         u.UserID != userId &&
                         (u.Email.ToLower() == mail || u.Username.ToLower() == mail)))
                error = "Another account already uses this email.";

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Employees));
            }

            user.FirstName = first;
            user.LastName = last;
            user.Email = mail;
            user.Username = mail;
            user.ContactNumber = contact;
            user.Department = dept;

            user.AccountStatus = status?.ToLowerInvariant() switch
            {
                "active" => "active",
                "inactive" => "inactive",
                "terminated" => "terminated",
                _ => user.AccountStatus
            };

            if (!string.IsNullOrEmpty(newPassword))
                user.PasswordHash = PasswordHasher.HashPassword(user, newPassword);

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Employee updated successfully!";
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                TempData["Error"] = "Unable to save the changes. Please try again.";
            }

            return RedirectToAction(nameof(Employees));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminateEmployee(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.UserID == userId &&
                u.Role != "Technician" &&
                u.Role != "Admin");

            if (user == null)
                return NotFound("Employee not found.");

            user.AccountStatus = "terminated";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Employee account terminated.";
            return RedirectToAction(nameof(Employees));
        }

        // ---------------------------------------------------------------------------
        // 2. MANAGE TECHNICIAN -> Save Changes / Terminate / Reactivate
        // ---------------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTechnician(
            int technicianId,
            string firstName,
            string lastName,
            string email,
            string? contactNumber,
            string? specialization,
            string? newPassword)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);

            if (technician == null)
                return NotFound("Technician not found.");

            var first = firstName?.Trim() ?? "";
            var last = lastName?.Trim() ?? "";
            var mail = email?.Trim().ToLowerInvariant() ?? "";
            var userId = technician.User.UserID;

            string? error = null;

            if (first == "" || last == "")
                error = "First name and last name are required.";
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(mail))
                error = "Please enter a valid email address.";
            else if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 8)
                error = "Password must contain at least 8 characters.";
            else if (await _context.Users.AnyAsync(u =>
                         u.UserID != userId &&
                         (u.Email.ToLower() == mail || u.Username.ToLower() == mail)))
                error = "Another account already uses this email.";

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Technicians));
            }

            technician.User.FirstName = first;
            technician.User.LastName = last;
            technician.User.Email = mail;
            technician.User.Username = mail;
            technician.User.ContactNumber = contactNumber?.Trim() ?? "";
            technician.Specialization = string.IsNullOrWhiteSpace(specialization)
                ? technician.Specialization
                : specialization.Trim();

            if (!string.IsNullOrEmpty(newPassword))
                technician.User.PasswordHash = PasswordHasher.HashPassword(technician.User, newPassword);

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Technician updated successfully!";
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                TempData["Error"] = "Unable to save the changes. Please try again.";
            }

            return RedirectToAction(nameof(Technicians));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminateTechnician(int technicianId)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);

            if (technician == null)
                return NotFound("Technician not found.");

            technician.User.AccountStatus = "terminated";
            technician.Availability = "Unavailable";

            // Unassign every ticket this technician has not finished
            var openTickets = await _context.SupportTickets
                .Where(t => t.AssignedTechnicianID == technicianId &&
                            t.Status != "Resolved" &&
                            t.Status != "Closed")
                .ToListAsync();

            foreach (var ticket in openTickets)
            {
                ticket.AssignedTechnicianID = null;
                ticket.Status = "Open";
                ticket.LastUpdated = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Technician account terminated.";
            return RedirectToAction(nameof(Technicians));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateTechnician(int technicianId)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);

            if (technician == null)
                return NotFound("Technician not found.");

            technician.User.AccountStatus = "active";
            technician.Availability = "Available";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Technician account reactivated.";
            return RedirectToAction(nameof(Technicians));
        }

        // ---------------------------------------------------------------------------
        // 3. ALL TICKETS -> Assign / Reassign Technician
        // ---------------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTechnician(int ticketId, int technicianId)
        {
            var ticket = await _context.SupportTickets
                .FirstOrDefaultAsync(t => t.TicketID == ticketId);

            if (ticket == null)
                return NotFound("Ticket not found.");

            if (IsFinished(ticket.Status))
            {
                TempData["Error"] = "Resolved or closed tickets can't be reassigned.";
                return RedirectToAction(nameof(Tickets));
            }

            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);

            var canTakeTickets =
                technician != null &&
                technician.User.AccountStatus.Equals("active", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(technician.Availability, "Available", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(technician.Availability, "Busy", StringComparison.OrdinalIgnoreCase));

            if (!canTakeTickets)
            {
                TempData["Error"] = "That technician is not available to take tickets.";
                return RedirectToAction(nameof(Tickets));
            }

            ticket.AssignedTechnicianID = technicianId;
            ticket.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticketId} assigned to {technician!.User.FirstName} {technician.User.LastName}.";
            return RedirectToAction(nameof(Tickets));
        }
    }
}