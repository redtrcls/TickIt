using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    public class RequesterController : Controller
    {
        public IActionResult Dashboard() => View();

        public IActionResult SubmitTicket() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitTicket(string subject, int categoryId, string priority, string description)
        {
            // TODO: create a SupportTicket (RequesterID = logged-in user, Status = "Open")
            //       and a TicketStatusHistory row, then SaveChangesAsync().
            return RedirectToAction(nameof(Dashboard));
        }

        public IActionResult TicketDetails(int id) => View();
    }
}
