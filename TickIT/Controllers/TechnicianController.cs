using Microsoft.AspNetCore.Mvc;
using TickIT.Services;

namespace TickIT.Controllers
{
    public class TechnicianController : Controller
    {
        private const int DemoTechnicianId = 1;
        private readonly InMemoryTicketStore _ticketStore;
        private readonly InMemoryUserStore _userStore;

        public TechnicianController(InMemoryTicketStore ticketStore, InMemoryUserStore userStore)
        {
            _ticketStore = ticketStore;
            _userStore = userStore;
        }

        public IActionResult Dashboard()
        {
            var tickets = _ticketStore.GetTicketsForTechnician(DemoTechnicianId);
            return View("TechnicianDashboard", tickets);
        }

        public IActionResult AssignedTickets()
        {
            var tickets = _ticketStore.GetTicketsForTechnician(DemoTechnicianId);
            return View(tickets);
        }

        public IActionResult Availability()
        {
            return View();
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
