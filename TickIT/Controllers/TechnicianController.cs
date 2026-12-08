using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    public class TechnicianController : Controller
    {
        public IActionResult Dashboard()
        {
            return View("TechnicianDashboard");
        }

        public IActionResult AssignedTickets()
        {
            return View();
        }

        public IActionResult Availability()
        {
            return View();
        }

        public IActionResult TicketDetails()
        {
            return View();
        }

        public IActionResult Profile()
        {
            return View("TechnicianProfile");
        }
    }
}
