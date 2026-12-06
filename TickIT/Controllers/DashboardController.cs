using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View("Dashboard");
        }
    }
}