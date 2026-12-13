using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;
using TickIT.Services;

namespace TickIT.Controllers
{
    [Authorize]
    public class RequesterController : Controller
    {
        private static readonly string[] ValidPriorities = { "Low", "Medium", "High" };

        private readonly TickITDbContext _context;
        private const int DemoRequesterId = 1;
        private readonly InMemoryUserStore _userStore;

        public RequesterController(InMemoryUserStore userStore, TickITDbContext context)
        {
            _userStore = userStore;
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

        public async Task<IActionResult> Dashboard()
        {
            if (CurrentUserId is not int userId) return Challenge();

            var tickets = await LoadTicketsAsync(userId);
            return View("~/Views/User/UserDashboard.cshtml", tickets);
        }

        // My Tickets is the page in Views/Tickets (TicketsController.Index).
        public IActionResult MyTickets() => RedirectToAction("Index", "Tickets");

        // Submitted from the pop-up on the dashboard.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitTicket(string subject, int categoryId, string priority, string description)
        {
            if (CurrentUserId is not int userId) return Challenge();

            subject = (subject ?? "").Trim();
            description = (description ?? "").Trim();
            priority = (priority ?? "").Trim();

            string? error = null;
            if (subject.Length == 0 || description.Length == 0 || priority.Length == 0)
                error = "Please complete all ticket fields.";
            else if (subject.Length > 200)
                error = "The subject must be 200 characters or fewer.";
            else if (description.Length > 1000)
                error = "The description must be 1000 characters or fewer.";
            else if (!ValidPriorities.Contains(priority))
                error = "Please choose a valid priority.";
            else if (!await _context.TicketCategories.AnyAsync(c => c.CategoryID == categoryId && c.IsActive))
                error = "Please choose a valid category.";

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
            ticket.StatusHistory.Add(new TicketStatusHistory
            {
                ChangedBy = userId,
                ChangedByUser = requester,   // sets the real foreign key column (ChangedByUserUserID)
                OldStatus = null,
                NewStatus = "Open",
                DateChanged = now
            });

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was submitted.";
            return RedirectToAction(nameof(Dashboard));
        }

        public async Task<IActionResult> TicketDetails(int id)
        {
            if (CurrentUserId is not int userId) return Challenge();

            // Filtering on RequesterID means a requester can never open someone else's ticket.
            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.TicketID == id && t.RequesterID == userId);

            return ticket is null
                ? NotFound()
                : View("~/Views/User/TicketDetails.cshtml", ticket);
        }

        public IActionResult Profile()
        {
            var user = _userStore.GetRequester(DemoRequesterId);
            return View("~/Views/User/UserProfile.cshtml", user);
        }
    }
}