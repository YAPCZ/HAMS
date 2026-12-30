using System.Net.Mail;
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

public class AccountController : Controller
{
    private const string ActiveStatus = "Active";

    private readonly AppDbContext _db;
    private readonly IdGenerator _ids;
    private readonly ILogger<AccountController> _logger;
    private readonly EmailSender _mailService;

    public AccountController(AppDbContext db, IdGenerator ids, ILogger<AccountController> logger, EmailSender mailService)
    {
        _db = db;
        _ids = ids;
        _logger = logger;
        _mailService = mailService;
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

        if (user is null || !PasswordMatches(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect. Please check them and try again.");
            return View(model);
        }

        if (!user.email_verified)
        {
            ModelState.AddModelError(string.Empty, "Your email has not been verified. Please check your inbox for the verification email.");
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

    // ---------------------------------------------------------------- ADMIN LOGIN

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

    // ---------------------------------------------------------------- ADMIN FORGOT PASSWORD

    [HttpGet]
    public IActionResult AdminForgotPassword()
    {
        SetAdminForgotPasswordViewData();
        return View("ForgotPassword", new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AdminForgotPassword(ForgotPasswordViewModel model)
    {
        SetAdminForgotPasswordViewData();
        if (!ModelState.IsValid)
        {
            return View("ForgotPassword", model);
        }

        var email = NormalizeEmail(model.Email);
        var user = _db.Users.FirstOrDefault(u => u.Email == email && u.Role == Roles.Admin);

        if (user == null)
        {
            TempData["Error"] = "Email not found. Please check the email address and try again.";
            return RedirectToAction("AdminLogin");
        }

        // Generate a unique token for the password reset
        user.token = Guid.NewGuid().ToString();
        user.token_expiry = DateTime.Now.AddMinutes(5); // Token expires in 5 minutes
        _db.SaveChanges(); 
        SendPasswordResetEmail(user.Email, user.token);
        TempData["Success"] = "If an account with that email exists, a password reset link has been sent.";
        return RedirectToAction("AdminLogin");
    }

    private void SetAdminForgotPasswordViewData()
    {
        ViewData["Title"] = "Admin Forgot Password";
        ViewData["FormAction"] = nameof(AdminForgotPassword);
        ViewData["BackAction"] = nameof(AdminLogin);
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

            if (await _db.Users.AnyAsync(u => u.Phone == NormalizePhone(model.Phone) && u.Role != Roles.Admin))
            {
                ModelState.AddModelError(nameof(model.Phone),
                    "An account with this phone number already exists. Please log in instead.");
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
                CreatedAt = DateTime.UtcNow,
                email_verified = false
            };

            var token = Guid.NewGuid().ToString(); // Generate a unique token for email verification
            user.token = token;
            user.token_expiry = DateTime.Now.AddHours(24); // Token expires in 24 hours
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            SendEmailVerification(user.Email, token); // Send email verification
            TempData["Success"] = "Your account has been created. Please check your email to verify your account before logging in.";
            return RedirectToAction("Login", "Account");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed because the database could not be reached.");
            ModelState.AddModelError(string.Empty,
                "We could not create your account right now because the system is not connected to the database. Please try again later.");
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult VerifyEmail(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            TempData["Error"] = "Invalid verification link.";
            return RedirectToAction("Index", "Home");
        }

        var user = _db.Users.FirstOrDefault(u => u.token == token);

        if (user == null)
        {
            TempData["Error"] = "Invalid verification link.";
            return RedirectToAction("Index", "Home");
        }

        if (user.token_expiry < DateTime.Now)
        {
            TempData["Error"] = "Verification link has expired. Please request a new verification email.";
            return RedirectToAction(nameof(ResendVerification));
        }

        user.email_verified = true;
        user.token = null; // Clear the token after successful verification
        user.token_expiry = null; // Clear the token expiry after successful verification
        _db.SaveChanges();

        TempData["Success"] = "Your email has been successfully verified. You can now log in.";
        return RedirectToAction("Login", "Account");
    }

    [HttpGet]
    public IActionResult ResendVerification() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendVerification(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email.ToLower() == email && u.Role != Roles.Admin && !u.email_verified);

        if (user != null)
        {
            user.token = Guid.NewGuid().ToString();
            user.token_expiry = DateTime.Now.AddHours(24);
            await _db.SaveChangesAsync();
            SendEmailVerification(user.Email, user.token);
        }

        // Same message either way, so nobody can check which emails are registered
        TempData["Success"] = "If that account still needs verification, a new link has been sent.";
        return RedirectToAction(nameof(Login));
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

    // --------------------------------------------------------------- FORGOT PASSWORD & RESET
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        ViewData["Title"] = "Reset password";
        ViewData["Message"] = "Enter your email to receive a password reset link.";
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        var user = _db.Users.FirstOrDefault(u => u.Email == email && u.Role != Roles.Admin && u.email_verified);

        if (user == null)
        {
            TempData["Error"] = "If an account with that email exists, a password reset link has been sent.";
            return RedirectToAction("Index", "Home");
        }

        // Generate a unique token for the password reset
        user.token = Guid.NewGuid().ToString();
        user.token_expiry = DateTime.Now.AddMinutes(5); // Token expires in 5 minutes
        _db.SaveChanges();

        // Send the password reset email (implementation for MailKit would go here)
        // Example: await _emailService.SendPasswordResetEmailAsync(user);
        SendPasswordResetEmail(user.Email, user.token);
        TempData["Success"] = "If an account with that email exists, a password reset link has been sent.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ResetPassword(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            TempData["Error"] = "Invalid password reset link.";
            return RedirectToAction("Index", "Home");
        }

        var user = _db.Users.FirstOrDefault(u => u.token == token && u.email_verified);

        if (user == null || user.token_expiry < DateTime.Now)
        {
            TempData["Error"] = "Invalid or expired password reset link.";
            return RedirectToAction("Index", "Home");
        }

        ViewData["Title"] = "Reset password";
        return View(new ResetPasswordViewModel { Token = token });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);

        }
        var user = _db.Users.FirstOrDefault(u => u.token == model.Token && u.email_verified);

        if (user == null || user.token_expiry < DateTime.Now)
        {
            TempData["Error"] = "Invalid or expired password reset link.";
            return RedirectToAction("Index", "Home");
        }

        if (BCrypt.Net.BCrypt.Verify(model.ConfirmPassword, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "The new password cannot be the same as the old password.");
            return View(model);
        }

        // Update the user's password and clear the token
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.ConfirmPassword);
        user.token = null;
        user.token_expiry = null;
        _db.SaveChanges();
        TempData["Success"] = "Your password has been reset successfully.";
        return RedirectToAction(user.Role == Roles.Admin ? nameof(AdminLogin) : nameof(Login));
    }
    // ---------------------------------------------------------------- PROFILE
    [Authorize]
    [HttpGet]
    public IActionResult Profile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login");
        }

        var user = _db.Users.AsNoTracking().FirstOrDefault(u => u.UserId == userId);

        if (user == null)
        {
            return RedirectToAction("Login");
        }

        var model = new ProfileViewModel
        {
            FullName = user.FullName,
            Phone = user.Phone,
            Email = user.Email,
            EmailVerified = user.email_verified,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
        };

        if (user.Role == Roles.Doctor)
        {
            var doctor = _db.Doctors.AsNoTracking().Include(d => d.Specialization).FirstOrDefault(d => d.UserId == userId);
            if (doctor != null)
            {
                model.Specialization = doctor?.Specialization?.SpecializationName;
                model.LicenseNo = doctor?.LicenseNo;
            }
        }

        ViewData["Title"] = "My profile";
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        foreach (var key in ModelState.Keys
                    .Where(k => k != nameof(model.FullName) && k != nameof(model.Phone))
                    .ToList())
        {
            ModelState.Remove(key);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);   // tracked, so we can save
        if (user == null)
            return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid)
        {
            model.Email = user.Email;
            model.EmailVerified = user.email_verified;
            model.Role = user.Role;
            model.CreatedAt = user.CreatedAt;
            // for doctors, also reload Specialization and LicenseNo as in the GET action
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.Phone = model.Phone.Trim();
        await _db.SaveChangesAsync();

        await SignInUserAsync(user);

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please correct the errors in the form.";
            return RedirectToAction("Profile");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            return RedirectToAction("Login");
        }

        if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, user.PasswordHash))
        {
            TempData["Error"] = "The current password is incorrect.";
            return RedirectToAction("Profile");
        }

        if (BCrypt.Net.BCrypt.Verify(model.NewPassword, user.PasswordHash))
        {
            TempData["Error"] = "The new password cannot be the same as the old password.";
            return RedirectToAction("Profile");
        }

        // Update the user's password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your password has been changed successfully. Please log in again.";
        await Logout(); 
        return RedirectToAction("Login");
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

    // Send an email verification link to the user's email address for registration confirmation.
    public void SendEmailVerification(string email, string token)
    {
        var link = Url.Action("VerifyEmail", "Account", new { token }, Request.Scheme);
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(email));
        mail.Subject = "HAMS Email Verification";
        mail.Body = $"Please verify your email by clicking the following link: <b>{link}</b>";
        mail.IsBodyHtml = true;

        _mailService.SendEmail(mail);
    }

    // Send a password reset link to the user's email address.
    public void SendPasswordResetEmail(string email, string token)
    {
        var link = Url.Action("ResetPassword", "Account", new { token }, Request.Scheme);
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(email));
        mail.Subject = "HAMS Password Reset";
        mail.Body = $"Please reset your password by clicking the following link: <b>{link}</b>";
        mail.IsBodyHtml = true;

        _mailService.SendEmail(mail);
    }
}
