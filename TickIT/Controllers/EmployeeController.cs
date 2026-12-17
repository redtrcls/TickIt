using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TickIT.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private static readonly string[] ValidPriorities = { "Low", "Medium", "High" };

        private readonly TickITDbContext _context;

        public EmployeeController(TickITDbContext context)
        {
            _context = context;
        }

        // The id of the logged-in requester (set as a claim by AccountController.Login).
        private int? CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        // Only ever returns tickets that belong to the given requester.
        private Task<List<SupportTicket>> LoadTicketsAsync(int userId) =>
            _context.SupportTickets
                .AsNoTracking()
                .Include(t => t.Category)
                .Where(t => t.RequesterID == userId)
                .OrderByDescending(t => t.DateSubmitted)
                .ToListAsync();

        // Shared by Submit and Edit so both apply the same rules.
        private async Task<string?> ValidateTicketInputAsync(string subject, int categoryId, string priority, string description)
        {
            if (subject.Length == 0 || description.Length == 0 || priority.Length == 0)
                return "Please complete all ticket fields.";
            if (subject.Length > 200)
                return "The subject must be 200 characters or fewer.";
            if (description.Length > 1000)
                return "The description must be 1000 characters or fewer.";
            if (!ValidPriorities.Contains(priority))
                return "Please choose a valid priority.";
            if (!await _context.TicketCategories.AnyAsync(c => c.CategoryID == categoryId && c.IsActive))
                return "Please choose a valid category.";
            return null;
        }

        // A requester may only change a ticket that is still Open and not yet assigned.
        private static bool IsEditable(SupportTicket t) =>
            t.Status.Equals("Open", StringComparison.OrdinalIgnoreCase) && t.AssignedTechnicianID == null;

        public async Task<IActionResult> Dashboard()
        {
            if (CurrentUserId is not int userId)
                return Challenge();

            var tickets = await LoadTicketsAsync(userId);

            var categories = await _context.TicketCategories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.Categories = categories;

            return View("~/Views/Employee/EmployeeDashboard.cshtml", tickets);
        }

        // My Tickets: lists the logged-in requester's tickets, optionally filtered by status.
        public async Task<IActionResult> MyTickets(string? status)
        {
            if (CurrentUserId is not int userId)
                return Challenge();

            var tickets = await LoadTicketsAsync(userId);

            var statusMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["open"] = "Open",
                ["in-progress"] = "In Progress",
                ["resolved"] = "Resolved",
                ["closed"] = "Closed",
                ["cancelled"] = "Cancelled"
            };

            string? activeStatus = null;
            var filtered = tickets;

            if (!string.IsNullOrWhiteSpace(status) && statusMap.TryGetValue(status, out var statusName))
            {
                activeStatus = statusName;
                filtered = tickets
                    .Where(t => t.Status.Equals(statusName, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            ViewBag.StatusFilter = activeStatus;
            ViewBag.FilteredTickets = filtered;

            return View("~/Views/Employee/MyTickets.cshtml", tickets);
        }

        // Optional full-page ticket form. Uses the same active database categories as the dashboard modal.
        [HttpGet]
        public async Task<IActionResult> SubmitTicket()
        {
            return RedirectToAction(nameof(Dashboard));
        }

        // Submitted from the pop-up on the dashboard.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitTicket(string subject, int categoryId, string priority, string description)
        {
            if (CurrentUserId is not int userId) return Challenge();

            subject = (subject ?? "").Trim();
            description = (description ?? "").Trim();
            priority = (priority ?? "").Trim();

            var error = await ValidateTicketInputAsync(subject, categoryId, priority, description);

            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Dashboard));
            }

            var requester = await _context.Users.FindAsync(userId);
            if (requester is null)
            {
                TempData["Error"] = "Your account could not be found. Please log in again.";
                return RedirectToAction(nameof(Dashboard));
            }

            var now = DateTime.Now;
            var ticket = new SupportTicket
            {
                RequesterID = userId,
                CategoryID = categoryId,
                Subject = subject,
                Description = description,
                Priority = priority,
                Status = "Open",
                DateSubmitted = now
            };
            // Record the initial ticket status.
            ticket.StatusHistory.Add(new TicketStatusHistory
            {
                ChangedBy = userId,
                ChangedByUser = requester,
                OldStatus = null,
                NewStatus = "Open",
                DateChanged = now
            });

            // Save everything to the database.
            _context.SupportTickets.Add(ticket);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was submitted.";

            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelTicket(int id)
        {
            if (CurrentUserId is not int userId)
                return Challenge();

            var ticket = await _context.SupportTickets
                .FirstOrDefaultAsync(item => item.TicketID == id && item.RequesterID == userId);

            if (ticket is null)
                return NotFound();

            if (!ticket.Status.Equals("Open", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Only open tickets can be cancelled.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            var requester = await _context.Users.FindAsync(userId);
            if (requester is null)
                return Challenge();

            var oldStatus = ticket.Status;
            var now = DateTime.Now;

            ticket.Status = "Cancelled";
            ticket.LastUpdated = now;

            _context.TicketStatusHistories.Add(new TicketStatusHistory
            {
                TicketID = ticket.TicketID,
                ChangedBy = userId,
                ChangedByUser = requester,
                OldStatus = oldStatus,
                NewStatus = "Cancelled",
                DateChanged = now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was cancelled.";
            return RedirectToAction(nameof(TicketDetails), new { id });
        }

        public async Task<IActionResult> TicketDetails(int id)
        {
            if (CurrentUserId is not int userId) return Challenge();

            // Filtering on RequesterID means a requester can never open someone else's ticket.
            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .Include(t => t.Category)
                .Include(t => t.AssignedTechnician).ThenInclude(tech => tech!.User)
                .Include(t => t.Updates).ThenInclude(u => u.User)
                .FirstOrDefaultAsync(t => t.TicketID == id && t.RequesterID == userId);

            return ticket is null
                ? NotFound()
                : View("~/Views/Employee/TicketDetails.cshtml", ticket);
        }

        // GET: Requester/EditTicket/5  (only for the requester's own Open, unassigned ticket)
        [HttpGet]
        public async Task<IActionResult> EditTicket(int id)
        {
            if (CurrentUserId is not int userId) return Challenge();

            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TicketID == id && t.RequesterID == userId);
            if (ticket is null) return NotFound();

            if (!IsEditable(ticket))
            {
                TempData["Error"] = "This ticket can no longer be edited because it has been assigned or is no longer open.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            var categories = await _context.TicketCategories
                .AsNoTracking()
                .Where(c => c.IsActive || c.CategoryID == ticket.CategoryID)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories,
                "CategoryID",
                "CategoryName",
                ticket.CategoryID
            );

            return View("~/Views/Employee/EditTicket.cshtml", ticket);
        }

        // POST: Requester/EditTicket/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTicket(int id, string subject, int categoryId, string priority, string description)
        {
            if (CurrentUserId is not int userId) return Challenge();

            // Same ownership filter as everywhere else: other users' tickets are simply "not found".
            var ticket = await _context.SupportTickets
                .FirstOrDefaultAsync(t => t.TicketID == id && t.RequesterID == userId);
            if (ticket is null) return NotFound();

            // Re-checked on save, in case a technician picked the ticket up in the meantime.
            if (!IsEditable(ticket))
            {
                TempData["Error"] = "This ticket can no longer be edited because it has been assigned or is no longer open.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            subject = (subject ?? "").Trim();
            description = (description ?? "").Trim();
            priority = (priority ?? "").Trim();

            var error = await ValidateTicketInputAsync(subject, categoryId, priority, description);
            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(EditTicket), new { id });
            }

            var now = DateTime.Now;
            ticket.Subject = subject;
            ticket.CategoryID = categoryId;
            ticket.Priority = priority;
            ticket.Description = description;
            ticket.LastUpdated = now;

            // Leave a trace so the technician can see the ticket was changed.
            _context.TicketUpdates.Add(new TicketUpdate
            {
                TicketID = ticket.TicketID,
                UserID = userId,
                UpdateType = "Edited",
                Content = "The requester edited the ticket details.",
                DateUpdated = now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was updated.";
            return RedirectToAction(nameof(TicketDetails), new { id });
        }

        public async Task<IActionResult> Profile()
        {
            if (CurrentUserId is not int userId) return Challenge();

            // The logged-in user's own record, not a fixed demo user.
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserID == userId);

            return user is null
                ? NotFound()
                : View("~/Views/Employee/EmployeeProfile.cshtml", user);
        }
    }
}