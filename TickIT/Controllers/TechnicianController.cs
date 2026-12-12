using Microsoft.AspNetCore.Mvc;
using TickIT.Data;

namespace TickIT.Controllers
{
    public class TechnicianController : Controller
    {
        private readonly TickITDbContext _context;

        public TechnicianController(TickITDbContext context)
        {
            _context = context;
        }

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
