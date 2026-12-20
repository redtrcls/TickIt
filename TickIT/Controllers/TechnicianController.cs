using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;

namespace TickIT.Controllers
{
    [Authorize(Roles = "Technician")]
    public class TechnicianController : Controller
    {
        private readonly TickITDbContext _context;

        private static readonly string[] AvailabilityOptions =
        {
            "Available", "Busy", "Unavailable"
        };

        private static readonly string[] TicketStatusOptions =
        {
            "Open", "In Progress", "Resolved", "Closed"
        };

        public TechnicianController(TickITDbContext context)
        {
            _context = context;
        }

        // Finds the Technician record linked to the currently logged-in account.
        private async Task<Technician?> GetCurrentTechnicianAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return null;

            return await _context.Technicians
                .Include(technician => technician.User)
                .FirstOrDefaultAsync(technician => technician.UserID == userId);
        }

        // GET: /Technician/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null)
                return NotFound("No technician profile is linked to this account.");

            var tickets = await _context.SupportTickets
                .AsNoTracking()
                .Where(ticket => ticket.AssignedTechnicianID == technician.TechnicianID)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToListAsync();

            return View("TechnicianDashboard", tickets);
        }

        // GET: /Technician/AssignedTickets
        public async Task<IActionResult> AssignedTickets()
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null)
                return NotFound("No technician profile is linked to this account.");

            var tickets = await _context.SupportTickets
                .AsNoTracking()
                .Include(ticket => ticket.Category)
                .Where(ticket => ticket.AssignedTechnicianID == technician.TechnicianID)
                .OrderByDescending(ticket => ticket.DateSubmitted)
                .ToListAsync();

            return View(tickets);
        }

        // GET: /Technician/TicketDetails/5
        public async Task<IActionResult> TicketDetails(int id)
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null)
                return NotFound("No technician profile is linked to this account.");

            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .Include(item => item.Category)
                .Include(item => item.Requester)
                .Include(item => item.Updates)
                    .ThenInclude(update => update.User)
                .Where(item =>
                    item.TicketID == id &&
                    item.AssignedTechnicianID == technician.TechnicianID)
                .FirstOrDefaultAsync();

            if (ticket is null)
                return NotFound();

            ViewBag.TechnicianName = $"{technician.User.FirstName} {technician.User.LastName}";
            return View(ticket);
        }

        // POST: /Technician/UpdateTicketStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTicketStatus(int id, string status, string? note)
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null)
                return NotFound("No technician profile is linked to this account.");

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Forbid();

            var chosenStatus = TicketStatusOptions.FirstOrDefault(option =>
                option.Equals((status ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

            if (chosenStatus is null)
            {
                TempData["Error"] = "Please select a valid ticket status.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(item =>
                item.TicketID == id &&
                item.AssignedTechnicianID == technician.TechnicianID);

            if (ticket is null)
                return NotFound();

            var oldStatus = ticket.Status;

            if (oldStatus.Equals(chosenStatus, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = $"This ticket is already marked as {chosenStatus}.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            // An open ticket must go through "In Progress" before it can be finished.
            if (oldStatus.Equals("Open", StringComparison.OrdinalIgnoreCase) &&
                (chosenStatus == "Resolved" || chosenStatus == "Closed"))
            {
                TempData["Error"] = "Set this ticket to In Progress before marking it as Resolved or Closed.";
                return RedirectToAction(nameof(TicketDetails), new { id });
            }

            ticket.Status = chosenStatus;
            ticket.LastUpdated = DateTime.Now;

            if (chosenStatus == "Resolved")
            {
                ticket.ResolvedDate = DateTime.Now;
                ticket.ClosedDate = null;
            }
            else if (chosenStatus == "Closed")
            {
                ticket.ClosedDate = DateTime.Now;
                ticket.ResolvedDate ??= DateTime.Now;
            }
            else
            {
                ticket.ResolvedDate = null;
                ticket.ClosedDate = null;
            }

            _context.TicketStatusHistories.Add(new TicketStatusHistory
            {
                TicketID = ticket.TicketID,
                ChangedBy = userId,
                ChangedByUser = technician.User,   // sets the real foreign key column (ChangedByUserUserID)
                OldStatus = oldStatus,
                NewStatus = chosenStatus,
                DateChanged = DateTime.Now
            });

            // Shows up under "Ticket Updates" on the details page.
            var trimmedNote = (note ?? "").Trim();
            if (trimmedNote.Length > 1000)
                trimmedNote = trimmedNote[..1000];

            _context.TicketUpdates.Add(new TicketUpdate
            {
                TicketID = ticket.TicketID,
                UserID = userId,
                UpdateType = "Status Change",
                Content = $"Status changed from {oldStatus} to {chosenStatus}."
                          + (trimmedNote.Length > 0 ? $" Note: {trimmedNote}" : ""),
                DateUpdated = DateTime.Now
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Ticket status updated to {chosenStatus}.";
            }
            catch (DbUpdateException ex)
            {
                _context.ChangeTracker.Clear();

                TempData["Error"] = "Unable to update the ticket status: "
                                    + ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(TicketDetails), new { id });
        }

        // GET: /Technician/Availability
        [HttpGet]
        public async Task<IActionResult> Availability()
        {
            var technician = await GetCurrentTechnicianAsync();
            return technician is null
                ? NotFound("No technician profile is linked to this account.")
                : View(technician);
        }

        // POST: /Technician/Availability
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Availability(string availability)
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null)
                return NotFound("No technician profile is linked to this account.");

            var chosenAvailability = AvailabilityOptions.FirstOrDefault(option =>
                option.Equals((availability ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

            if (chosenAvailability is null)
            {
                TempData["Error"] = "Please choose a valid availability status.";
                return RedirectToAction(nameof(Availability));
            }

            technician.Availability = chosenAvailability;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Your availability is now set to {chosenAvailability}.";
            return RedirectToAction(nameof(Availability));
        }

        // GET: /Technician/Profile
        public async Task<IActionResult> Profile()
        {
            var technician = await GetCurrentTechnicianAsync();
            return technician is null
                ? NotFound("No technician profile is linked to this account.")
                : View("TechnicianProfile", technician);
        }
    }
}