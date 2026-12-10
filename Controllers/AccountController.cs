using System.Security.Claims;
using HAMS.Data;
using HAMS.Models;
using HAMS.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HAMS.Controllers;

// User Management module: login (FR-01, FR-10, FR-15), patient registration (FR-01) and logout.
// Passwords are stored as BCrypt hashes in users.password_hash (same format as the demo data).
public class AccountController : Controller
{
    private const string ActiveStatus = "Active";

    private readonly AppDbContext _db;
    private readonly IdGenerator _ids;
    private readonly ILogger<AccountController> _logger;

    public AccountController(AppDbContext db, IdGenerator ids, ILogger<AccountController> logger)
    {
        _db = db;
        _ids = ids;
        _logger = logger;
    }

    // ---------------------------------------------------------------- LOGIN

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectAfterLogin(GetCurrentRole(), returnUrl);
        }

        ViewData["Title"] = "Login";
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewData["Title"] = "Login";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);

        User? user;
        try
        {
            user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.Role != Roles.Admin);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed because the database could not be reached.");
            ModelState.AddModelError(string.Empty,
                "We could not sign you in right now because the system is not connected to the database. Please try again later.");
            return View(model);
        }

        // Same message for "no such email" and "wrong password", so the page does not reveal which emails are registered.
        if (user is null || !PasswordMatches(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect. Please check them and try again.");
            return View(model);
        }

        if (!string.Equals(user.AccountStatus, ActiveStatus, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty,
                "This account has been deactivated. Please contact the clinic administrator.");
            return View(model);
        }

        await SignInUserAsync(user);
        _logger.LogInformation("User {UserId} ({Role}) signed in.", user.UserId, user.Role);

        TempData["Success"] = $"Welcome back, {user.FullName}.";
        return RedirectAfterLogin(user.Role, model.ReturnUrl);
    }

        // ---------------------------------------------------------------- ADMINLOGIN

    [HttpGet]
    public IActionResult AdminLogin(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectAfterLogin(GetCurrentRole(), returnUrl);
        }

        ViewData["Title"] = "Admin Login";
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminLogin(LoginViewModel model)
    {
        ViewData["Title"] = "Admin Login";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);

        User? user;
        try
        {
            user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.Role == Roles.Admin);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed because the database could not be reached.");
            ModelState.AddModelError(string.Empty,
                "We could not sign you in right now because the system is not connected to the database. Please try again later.");
            return View(model);
        }

        // Same message for "no such email" and "wrong password", so the page does not reveal which emails are registered.
        if (user is null || !PasswordMatches(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect. Please check them and try again.");
            return View(model);
        }

        if (!string.Equals(user.AccountStatus, ActiveStatus, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty,
                "This account has been deactivated. Please contact the clinic administrator.");
            return View(model);
        }

        await SignInUserAsync(user);
        _logger.LogInformation("User {UserId} ({Role}) signed in.", user.UserId, user.Role);

        TempData["Success"] = $"Welcome back, {user.FullName}.";
        return RedirectAfterLogin(user.Role, model.ReturnUrl);
    }

    // ---------------------------------------------------------------- REGISTER (patients only)

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectAfterLogin(GetCurrentRole(), null);
        }

        ViewData["Title"] = "Create patient account";
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewData["Title"] = "Create patient account";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);

        try
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email && u.Role != Roles.Admin))
            {
                ModelState.AddModelError(nameof(model.Email),
                    "An account with this email already exists. Please log in instead.");
                return View(model);
            }

            var user = new User
            {
                // Doctors and admins are created by the administrator, so self-registration is always a Patient.
                UserId = await _ids.NextUserIdAsync(Roles.Patient),
                FullName = model.FullName.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Role = Roles.Patient,
                Phone = NormalizePhone(model.Phone),
                AccountStatus = ActiveStatus,
                CreatedAt = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            await SignInUserAsync(user);
            _logger.LogInformation("New patient account {UserId} registered.", user.UserId);

            TempData["Success"] = $"Your account has been created. Welcome to HAMS, {user.FullName}.";
            return RedirectToAction("Index", "Home");
        }
        catch (DbUpdateException ex)
        {
            // Two people registering the same email at the same moment: the UNIQUE constraint on users.email stops the second one.
            _logger.LogWarning(ex, "Registration could not be saved.");
            ModelState.AddModelError(nameof(model.Email),
                "An account with this email already exists. Please log in instead.");
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed because the database could not be reached.");
            ModelState.AddModelError(string.Empty,
                "We could not create your account right now because the system is not connected to the database. Please try again later.");
            return View(model);
        }
    }

    // ---------------------------------------------------------------- LOGOUT

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    // ---------------------------------------------------------------- OTHER PAGES

    // Shown when a signed-in user opens a page that belongs to another role (NFR-01).
    [HttpGet]
    public IActionResult AccessDenied()
    {
        ViewData["Title"] = "Access denied";
        return View();
    }

    // FR-03 placeholder: password reset is built together with the email (MailKit) module.
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        ViewData["Title"] = "Reset password";
        ViewData["Message"] = "Enter your email to receive a password reset link.";
        return View("~/Views/Shared/ComingSoon.cshtml");
    }

    // ---------------------------------------------------------------- HELPERS

    private async Task SignInUserAsync(User user)
    {
        // These claims are what the rest of the system reads:
        //   User.Identity.Name                      -> full name (shown in the navigation bar)
        //   User.IsInRole(Roles.Patient)            -> menu and [Authorize(Roles = ...)] checks
        //   User.FindFirstValue(ClaimTypes.NameIdentifier) -> user_id, e.g. USR-P-00001
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // The session cookie lasts 2 hours and is renewed while the user is active (see Program.cs).
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { AllowRefresh = true });
    }

    private IActionResult RedirectAfterLogin(string? role, string? returnUrl)
    {
        // Only follow local links, so a crafted ?returnUrl=https://evil.site cannot redirect the user away.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        // Every role goes to the home page for now. When the Doctor and Admin pages exist, send each role
        // to its own start page, e.g.:
        //   if (role == Roles.Doctor) return RedirectToAction("Index", "Schedule");
        //   if (role == Roles.Admin)  return RedirectToAction("Doctors", "Admin");
        return RedirectToAction("Index", "Home");
    }

    private string? GetCurrentRole() => User.FindFirstValue(ClaimTypes.Role);

    private static bool PasswordMatches(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, storedHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // The stored value is not a BCrypt hash (for example a row typed in by hand in Supabase).
            return false;
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    // "012-345 6789" -> "0123456789"
    private static string NormalizePhone(string phone) =>
        new string(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
}
