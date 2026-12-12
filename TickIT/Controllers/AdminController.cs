
using Microsoft.AspNetCore.Mvc;

namespace TickIT.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Dashboard()
        {
            return View("AdminDashboard");
        }

        public IActionResult Employees()
        {
            return View("ManageEmployees");
        }

        public IActionResult AddEmployee()
        {
            return View();
        }

        public IActionResult Technicians()
        {
            return View("~/Views/Admin/ManageTechnicians.cshtml");
        }
        public IActionResult AddTechnician()
        {
            return View();
        }
        public IActionResult Tickets()
        {
            return View("~/Views/Admin/AllTickets.cshtml");
        }
        public IActionResult Categories()
        {
            return View("~/Views/Admin/ManageCategories.cshtml");
        }
        public IActionResult AddCategory()
        {
            return View("~/Views/Admin/AddCategory.cshtml");
        }
    }
}
