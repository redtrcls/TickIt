using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TickIT.Data;
using TickIT.Models;
using TickIT.Services;

namespace TickIT.Controllers
{
    public class TechnicianController : Controller
    {
        private readonly TickITDbContext _context;
        private const int DemoRequesterId = 1;
        private readonly InMemoryTicketStore _ticketStore;
        private readonly InMemoryUserStore _userStore;

        public TechnicianController(InMemoryTicketStore ticketStore, InMemoryUserStore userStore, TickITDbContext context)
        {
            _ticketStore = ticketStore;
            _userStore = userStore;
            _context = context;
        }

        private const int DemoTechnicianId = 1;

        // GET: TechnicianController
        public ActionResult Dashboard()
        {
            var tickets = _ticketStore.GetTicketsForTechnician(DemoTechnicianId);
            return View("TechnicianDashboard", tickets);
        }

        // GET: TechnicianController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: TechnicianController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: TechnicianController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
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

        // GET: TechnicianController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: TechnicianController/Edit/5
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

        // GET: TechnicianController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: TechnicianController/Delete/5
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

        public IActionResult AssignedTickets()
        {
            var tickets = _ticketStore.GetTicketsForTechnician(DemoTechnicianId);
            return View(tickets);
        }

        private static readonly string[] AvailabilityOptions = { "Available", "Busy", "Unavailable" };

        // The Technician row that belongs to the logged-in user (null if there is none).
        private async Task<Technician?> GetCurrentTechnicianAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return null;

            return await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.UserID == userId);
        }

        // GET: Technician/Availability
        [HttpGet]
        [Authorize(Roles = "Technician")]
        public async Task<IActionResult> Availability()
        {
            var technician = await GetCurrentTechnicianAsync();
            return technician is null ? NotFound() : View(technician);
        }

        // POST: Technician/Availability
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Technician")]
        public async Task<IActionResult> Availability(string availability)
        {
            var technician = await GetCurrentTechnicianAsync();
            if (technician is null) return NotFound();

            // Only the three known values are accepted.
            var chosen = AvailabilityOptions.FirstOrDefault(o =>
                o.Equals((availability ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

            if (chosen is null)
            {
                TempData["Error"] = "Please choose an availability status.";
                return RedirectToAction(nameof(Availability));
            }

            technician.Availability = chosen;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Your availability is now set to {chosen}.";
            return RedirectToAction(nameof(Availability));
        }

        public IActionResult TicketDetails(int id)
        {
            var ticket = _ticketStore.GetTicketForTechnician(DemoTechnicianId, id);
            return ticket is null ? NotFound() : View(ticket);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateTicketStatus(int id, string status)
        {
            _ticketStore.UpdateStatus(DemoTechnicianId, id, status);
            return RedirectToAction(nameof(TicketDetails), new { id });
        }

        public IActionResult Profile()
        {
            var technician = _userStore.GetTechnician(DemoTechnicianId);
            return View("TechnicianProfile", technician);
        }
    }
}