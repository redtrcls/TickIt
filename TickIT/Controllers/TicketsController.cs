using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    public class TicketsController : Controller
    {
        public IActionResult Index()
        {
            return View("MyTickets");
        }

        public IActionResult Create()
        {
            return View();
        }
        public IActionResult Details()
        {
            return View();
        }
    }
}