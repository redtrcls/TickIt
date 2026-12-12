using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace TickIT.Controllers
{
    [Authorize]
    public class RequesterController : Controller
    {
        public IActionResult Dashboard() => View("~/Views/User/UserDashboard.cshtml");

        public IActionResult SubmitTicket() => View("~/Views/User/SubmitTicket.cshtml");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitTicket(string subject, int categoryId, string priority, string description)
        {
            // TODO: create a SupportTicket (RequesterID = logged-in user, Status = "Open")
            //       and a TicketStatusHistory row, then SaveChangesAsync().
            return RedirectToAction(nameof(Dashboard));
        }

        public IActionResult TicketDetails(int id) => View("~/Views/User/TicketDetails.cshtml");

        public IActionResult Profile() => View("~/Views/User/UserProfile.cshtml");
    }
}