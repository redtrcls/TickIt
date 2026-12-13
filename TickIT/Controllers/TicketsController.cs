using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;

namespace TickIT.Controllers
{
    [Authorize]
    public class TicketsController : Controller
    {
        private readonly TickITDbContext _context;
        private static readonly string[] ValidPriorities = { "Low", "Medium", "High" };

        public TicketsController(TickITDbContext context)
        {
            _context = context;
        }
        // GET: Tickets/Index?status=open|in-progress|resolved|closed
        public async Task<IActionResult> Index(string? status)
        {
            var userId = GetCurrentUserId();

            // Always scoped to the logged-in requester.
            var tickets = await _context.SupportTickets
                .AsNoTracking()
                .Include(t => t.Category)
                .Where(t => t.RequesterID == userId)
                .OrderByDescending(t => t.DateSubmitted)
                .ToListAsync();

            // Only known filter values are accepted; anything else shows all tickets.
            string? filterStatus = (status ?? "").Trim().ToLowerInvariant() switch
            {
                "open" => "Open",
                "in-progress" => "In Progress",
                "resolved" => "Resolved",
                "closed" => "Closed",
                _ => null
            };

            ViewBag.StatusFilter = filterStatus;
            ViewBag.FilteredTickets = filterStatus is null
                ? tickets
                : tickets.Where(t => t.Status.Equals(filterStatus, StringComparison.OrdinalIgnoreCase)).ToList();

            return View("MyTickets", tickets);
        }

        // GET: TicketsController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: Tickets/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View(new SupportTicket());
        }

        // POST: Tickets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Subject,CategoryID,Priority,Description")] SupportTicket ticket)
        {
            // Navigation properties are non-nullable on the model but never posted by the form.
            ModelState.Remove(nameof(SupportTicket.Requester));
            ModelState.Remove(nameof(SupportTicket.Category));

            ticket.Subject = (ticket.Subject ?? "").Trim();
            ticket.Description = ticket.Description?.Trim();

            if (ticket.Subject.Length == 0)
                ModelState.AddModelError(nameof(ticket.Subject), "Please enter an issue title.");
            else if (ticket.Subject.Length > 100)
                ModelState.AddModelError(nameof(ticket.Subject), "Title must be 100 characters or fewer.");

            if (string.IsNullOrEmpty(ticket.Description))
                ModelState.AddModelError(nameof(ticket.Description), "Please describe the issue.");
            else if (ticket.Description.Length > 1000)
                ModelState.AddModelError(nameof(ticket.Description), "Description must be 1000 characters or fewer.");

            ModelState.Remove(nameof(ticket.CategoryID));
            if (!await _context.TicketCategories.AnyAsync(c => c.CategoryID == ticket.CategoryID && c.IsActive))
                ModelState.AddModelError(nameof(ticket.CategoryID), "Please select a valid category.");

            ModelState.Remove(nameof(ticket.Priority));
            if (string.IsNullOrEmpty(ticket.Priority))
                ModelState.AddModelError(nameof(ticket.Priority), "Please select a priority.");
            else if (!ValidPriorities.Contains(ticket.Priority))
                ModelState.AddModelError(nameof(ticket.Priority), "Invalid priority.");

            if (!ModelState.IsValid)
            {
                await LoadCategories();
                return View(ticket);
            }

            ticket.RequesterID = GetCurrentUserId();

            var requester = await _context.Users.FindAsync(ticket.RequesterID);
            if (requester is null)
            {
                ModelState.AddModelError(string.Empty, "Your account could not be found. Please log in again.");
                await LoadCategories();
                return View(ticket);
            }

            ticket.Status = "Open";
            ticket.DateSubmitted = DateTime.Now;
            ticket.StatusHistory.Add(new TicketStatusHistory
            {
                ChangedBy = ticket.RequesterID,
                ChangedByUser = requester,   // sets the real foreign key column (ChangedByUserUserID)
                OldStatus = null,
                NewStatus = "Open",
                DateChanged = DateTime.Now
            });

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketID} was submitted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadCategories()
        {
            var categories = await _context.TicketCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.Categories = new SelectList(categories, "CategoryID", "CategoryName");
        }

        // The id of the logged-in requester (set as a claim by AccountController.Login).
        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        // GET: TicketsController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: TicketsController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: TicketsController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: TicketsController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}