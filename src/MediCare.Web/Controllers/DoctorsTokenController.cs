
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class DoctorsTokenController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(string accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                TempData["TokenError"] = "Please enter a valid access token.";
                return RedirectToAction(nameof(Index));
            }

            HttpContext.Session.SetString("DoctorsAccessToken", accessToken.Trim());

            return RedirectToAction("Index", "Doctors");
        }
    }
}
