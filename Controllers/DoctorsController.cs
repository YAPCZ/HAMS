using Microsoft.AspNetCore.Mvc;

namespace HAMS.Controllers;

public class DoctorsController : Controller
{
    // TODO: build this page. Replace the line below with the real view.
    public IActionResult Index()
    {
        ViewData["Title"] = "Find Doctors";
        ViewData["Message"] = "Search doctors by name or specialization and view their availability.";
        return View("~/Views/Shared/ComingSoon.cshtml");
    }
}
