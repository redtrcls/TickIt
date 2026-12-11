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

        public IActionResult Dashboard()
        {
            return View("TechnicianDashboard");
        }

        public IActionResult AssignedTickets()
        {
            return View();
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
    }
}
