using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    [Authorize]
    public class TicketsController : Controller
    {
        public IActionResult Index(string? status)
        {
            return RedirectToAction("MyTickets", "Employee", new { status });
        }
    }
}
