using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TickIT.Data;
using TickIT.Services;

namespace TickIT.Controllers
{
    [Authorize]
    public class RequesterController : Controller
    {
        private readonly TickITDbContext _context;
        private const int DemoRequesterId = 1;
        private readonly InMemoryTicketStore _ticketStore;
        private readonly InMemoryUserStore _userStore;

        public RequesterController(InMemoryTicketStore ticketStore, InMemoryUserStore userStore, TickITDbContext context)
        {
            _ticketStore = ticketStore;
            _userStore = userStore;
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var tickets = _ticketStore.GetTicketsForRequester(DemoRequesterId);
            return View("~/Views/User/UserDashboard.cshtml", tickets);
        }

        public IActionResult SubmitTicket() => View("~/Views/User/SubmitTicket.cshtml");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitTicket(string subject, int categoryId, string priority, string description)
        {
            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(priority) || string.IsNullOrWhiteSpace(description))
            {
                ModelState.AddModelError(string.Empty, "All ticket fields are required.");
                return View("~/Views/User/SubmitTicket.cshtml");
            }

            _ticketStore.AddTicket(DemoRequesterId, subject, categoryId, priority, description);
            return RedirectToAction(nameof(Dashboard));
        }

        public IActionResult TicketDetails(int id)
        {
            var ticket = _ticketStore.GetTicketForRequester(DemoRequesterId, id);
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