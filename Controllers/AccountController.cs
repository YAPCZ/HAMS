using Microsoft.AspNetCore.Mvc;

namespace HAMS.Controllers;

public class AccountController : Controller
{
    // TODO: implement login (check email + password hash, then sign in with a cookie) and registration.
    public IActionResult Login()
    {
        ViewData["Title"] = "Login";
        ViewData["Message"] = "Patients, doctors and administrators sign in here.";
        return View("~/Views/Shared/ComingSoon.cshtml");
    }

    public IActionResult Register()
    {
        ViewData["Title"] = "Create patient account";
        ViewData["Message"] = "New patients create their account here.";
        return View("~/Views/Shared/ComingSoon.cshtml");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        // TODO: await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
