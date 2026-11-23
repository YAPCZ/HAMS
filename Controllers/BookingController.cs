using Microsoft.AspNetCore.Mvc;

namespace HAMS.Controllers;

public class BookingController : Controller
{
    // TODO: build this page. Replace the line below with the real view.
    public IActionResult Quick()
    {
        ViewData["Title"] = "Quick Booking";
        ViewData["Message"] = "Book an appointment without creating an account.";
        return View("~/Views/Shared/ComingSoon.cshtml");
    }
}
