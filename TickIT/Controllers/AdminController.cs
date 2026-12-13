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

        // POST: Admin/AssignTechnician  (from the View pop-up on All Tickets)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTechnician(int ticketId, int technicianId)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.TicketID == ticketId);
            if (ticket is null) return NotFound();

            if (ticket.Status.Equals("Resolved", StringComparison.OrdinalIgnoreCase) ||
                ticket.Status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = $"Ticket #{ticket.TicketID} is already {ticket.Status.ToLowerInvariant()} and can't be assigned.";
                return RedirectToAction(nameof(Tickets));
            }

            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);

            // Same rule as the list in the pop-up, checked again on the server.
            var canTakeTickets = technician is not null &&
                technician.User.AccountStatus.Equals("active", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(technician.Availability, "Available", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(technician.Availability, "Busy", StringComparison.OrdinalIgnoreCase));

            if (technician is null || !canTakeTickets)
            {
                TempData["Error"] = "That technician can't take new tickets right now.";
                return RedirectToAction(nameof(Tickets));
            }

            if (ticket.AssignedTechnicianID == technician.TechnicianID)
            {
                TempData["Error"] = $"Ticket #{ticket.TicketID} is already assigned to {technician.User.FirstName} {technician.User.LastName}.";
                return RedirectToAction(nameof(Tickets));
            }

            var wasAssigned = ticket.AssignedTechnicianID != null;
            var now = DateTime.Now;
            var technicianName = $"{technician.User.FirstName} {technician.User.LastName}";

            ticket.AssignedTechnicianID = technician.TechnicianID;
            ticket.LastUpdated = now;

            // Leave a trace the requester and technician can see, as long as the admin has a user record.
            if (int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var adminId) &&
                await _context.Users.AnyAsync(u => u.UserID == adminId))
            {
                _context.TicketUpdates.Add(new TicketUpdate
                {
                    TicketID = ticket.TicketID,
                    UserID = adminId,
                    UpdateType = wasAssigned ? "Reassigned" : "Assigned",
                    Content = $"{(wasAssigned ? "Reassigned" : "Assigned")} to {technicianName} by the administrator.",
                    DateUpdated = now
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was {(wasAssigned ? "reassigned" : "assigned")} to {technicianName}.";
            return RedirectToAction(nameof(Tickets));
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
            string? role = "user",
            string? status = "Active")
        {
            var name = SplitName(fullName);
            var normalizedEmail = email?.Trim().ToLowerInvariant() ?? "";

            string normalizedRole;

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                normalizedRole = "Admin";
            else if (string.Equals(role, "user", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(role, "Employee", StringComparison.OrdinalIgnoreCase))
                normalizedRole = "user";
            else
                normalizedRole = "";

            string? error = null;

            if (name == null)
                error = "Please enter your first and last name.";
            else if (string.IsNullOrWhiteSpace(normalizedEmail))
                error = "Email is required.";
            else if (string.IsNullOrWhiteSpace(password))
                error = "Password is required.";
            else if (password.Length < 8)
                error = "Password must contain at least 8 characters.";
            else if (normalizedRole == "")
                error = "Invalid account role.";
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                         .IsValid(normalizedEmail))
                error = "Please enter a valid email address.";
            else if (await _context.Users.AnyAsync(user =>
                         user.Email.ToLower() == normalizedEmail ||
                         user.Username.ToLower() == normalizedEmail))
                error = "An account with this email or username already exists.";

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Employees));
            }

            var newUser = new User
            {
                FirstName = name.Value.FirstName,
                LastName = name.Value.LastName,
                Username = normalizedEmail,
                Email = normalizedEmail,
                ContactNumber = contactNumber?.Trim() ?? "",
                Department = string.IsNullOrWhiteSpace(department)
                    ? "General"
                    : department.Trim(),
                Role = normalizedRole,
                AccountStatus = string.Equals(
                    status, "Active", StringComparison.OrdinalIgnoreCase)
                        ? "active"
                        : "inactive"
            };

            newUser.PasswordHash =
                PasswordHasher.HashPassword(newUser, password);

            try
            {
                _context.Users.Add(newUser);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Employee successfully added to the database!";

                return RedirectToAction(nameof(Employees));
            }
            catch (DbUpdateException ex)
            {
                _context.ChangeTracker.Clear();

                TempData["Error"] =
                    "Database error: " + ex.GetBaseException().Message;

                return RedirectToAction(nameof(Employees));
            }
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

        // ---------------------------------------------------------------
        // Edit / terminate employees
        // ---------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEmployee(
            int userId,
            string fullName,
            string email,
            string? contactNumber,
            string? department,
            string status,
            string? newPassword)
        {
            // Same filter as the Employees list: never an Admin or a Technician.
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.UserID == userId && u.Role != "Technician" && u.Role != "Admin");
            if (user is null) return NotFound();

            var error = await ApplyAccountEditAsync(user, fullName, email, contactNumber, department, status, newPassword);
            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Employees));
            }

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = $"{user.FirstName} {user.LastName} was updated.";
            }
            catch (DbUpdateException ex)
            {
                _context.ChangeTracker.Clear();
                TempData["Error"] = "Database error: " + ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(Employees));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminateEmployee(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.UserID == userId && u.Role != "Technician" && u.Role != "Admin");
            if (user is null) return NotFound();

            if (user.AccountStatus.Equals("terminated", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "This account is already terminated.";
                return RedirectToAction(nameof(Employees));
            }

            // The account is kept (their tickets and history stay intact) but it can no longer sign in.
            user.AccountStatus = "terminated";
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{user.FirstName} {user.LastName}'s account was terminated.";
            return RedirectToAction(nameof(Employees));
        }

        // ---------------------------------------------------------------
        // Edit / terminate technicians
        // ---------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTechnician(
            int technicianId,
            string fullName,
            string email,
            string? contactNumber,
            string? specialization,
            string? newPassword)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);
            if (technician is null) return NotFound();

            // Technicians stay in the IT Department, so the department is not edited here.
            // The status is not edited here either: availability (Available / Busy / Unavailable)
            // belongs to the technician, who sets it on their own My Availability page.
            var error = await ApplyAccountEditAsync(technician.User, fullName, email, contactNumber, null, null, newPassword);
            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Technicians));
            }

            if (!string.IsNullOrWhiteSpace(specialization))
                technician.Specialization = specialization.Trim();

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = $"{technician.User.FirstName} {technician.User.LastName} was updated.";
            }
            catch (DbUpdateException ex)
            {
                _context.ChangeTracker.Clear();
                TempData["Error"] = "Database error: " + ex.GetBaseException().Message;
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
            if (technician is null) return NotFound();

            if (technician.User.AccountStatus.Equals("terminated", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "This account is already terminated.";
                return RedirectToAction(nameof(Technicians));
            }

            technician.User.AccountStatus = "terminated";
            technician.Availability = "Unavailable";

            // Tickets this technician has not finished go back to the pool, so nothing is left with
            // someone who can no longer work on it.
            var unfinished = await _context.SupportTickets
                .Where(t => t.AssignedTechnicianID == technician.TechnicianID
                            && t.Status.ToLower() != "resolved"
                            && t.Status.ToLower() != "closed")
                .ToListAsync();

            var now = DateTime.Now;
            foreach (var ticket in unfinished)
            {
                ticket.AssignedTechnicianID = null;
                if (ticket.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase))
                    ticket.Status = "Open";
                ticket.LastUpdated = now;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = unfinished.Count == 0
                ? $"{technician.User.FirstName} {technician.User.LastName}'s account was terminated."
                : $"{technician.User.FirstName} {technician.User.LastName}'s account was terminated and {unfinished.Count} unfinished ticket(s) were unassigned.";
            return RedirectToAction(nameof(Technicians));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateTechnician(int technicianId)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianID == technicianId);
            if (technician is null) return NotFound();

            if (!technician.User.AccountStatus.Equals("terminated", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Only a terminated account can be reactivated.";
                return RedirectToAction(nameof(Technicians));
            }

            // The account works again; the technician chooses their own availability when they sign in.
            technician.User.AccountStatus = "active";
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{technician.User.FirstName} {technician.User.LastName}'s account was reactivated.";
            return RedirectToAction(nameof(Technicians));
        }

        // ---------------------------------------------------------------
        // Shared helpers for editing an account
        // ---------------------------------------------------------------

        // Validates the edit form and applies it to the (tracked) user. Returns an error message, or null on success.
        private async Task<string?> ApplyAccountEditAsync(
            User user,
            string? fullName,
            string? email,
            string? contactNumber,
            string? department,
            string? status,
            string? newPassword)
        {
            var name = SplitName(fullName);
            if (name is null)
                return "Please enter the first and last name.";

            var normalizedEmail = email?.Trim().ToLowerInvariant() ?? "";
            if (normalizedEmail.Length == 0 ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalizedEmail))
                return "Please enter a valid email address.";

            if (await _context.Users.AnyAsync(u =>
                    u.UserID != user.UserID &&
                    (u.Email.ToLower() == normalizedEmail || u.Username.ToLower() == normalizedEmail)))
                return "Another account already uses this email address.";

            string newStatus;
            if (status is null) newStatus = user.AccountStatus;   // status not part of this edit
            else if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) newStatus = "active";
            else if (string.Equals(status, "Inactive", StringComparison.OrdinalIgnoreCase)) newStatus = "inactive";
            else if (string.Equals(status, "Terminated", StringComparison.OrdinalIgnoreCase) &&
                     user.AccountStatus.Equals("terminated", StringComparison.OrdinalIgnoreCase)) newStatus = "terminated";
            else return "Please choose a valid status.";

            if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 8)
                return "The new password must contain at least 8 characters.";

            user.FirstName = name.Value.FirstName;
            user.LastName = name.Value.LastName;
            user.Username = normalizedEmail;
            user.Email = normalizedEmail;
            user.ContactNumber = contactNumber?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(department))
                user.Department = department.Trim();
            user.AccountStatus = newStatus;

            if (!string.IsNullOrEmpty(newPassword))
                user.PasswordHash = PasswordHasher.HashPassword(user, newPassword);

            return null;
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