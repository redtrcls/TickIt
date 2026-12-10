<<<<<<< HEAD
﻿using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
=======
﻿using Microsoft.AspNetCore.Mvc;
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e

namespace TickIT.Controllers
{
    public class TechnicianController : Controller
    {
<<<<<<< HEAD
        // GET: TechnicianController
        public ActionResult Index()
=======
        public IActionResult Dashboard()
        {
            return View("TechnicianDashboard");
        }

        public IActionResult AssignedTickets()
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        {
            return View();
        }

<<<<<<< HEAD
        // GET: TechnicianController/Details/5
        public ActionResult Details(int id)
=======
        public IActionResult Availability()
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        {
            return View();
        }

<<<<<<< HEAD
        // GET: TechnicianController/Create
        public ActionResult Create()
=======
        public IActionResult TicketDetails()
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        {
            return View();
        }

<<<<<<< HEAD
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
=======
        public IActionResult Profile()
        {
            return View("TechnicianProfile");
>>>>>>> 602263d45a9bebc7586e55c05f2dc55c135a2a4e
        }
    }
}
