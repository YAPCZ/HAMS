using System.Net.Mail;
using HAMS.Data;
using HAMS.Models;
using HAMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HAMS.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IdGenerator _ids;
    private readonly EmailSender _mail;
    private readonly ILogger<AdminController> _logger;

    private const string Active = "Active";
    private const string Inactive = "Inactive";

    public AdminController(AppDbContext db, IdGenerator ids, EmailSender mail, ILogger<AdminController> logger)
    {
        _db = db;
        _ids = ids;
        _mail = mail;
        _logger = logger;
    }

    // ---------------------------------- Doctors ----------------------------------
    [HttpGet]
    public async Task<IActionResult> Doctors(string? id, string? q)
    {
        var form = new DoctorForm();

        if (id != null)
        {
            var doctor = await _db.Doctors.AsNoTracking()
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor != null)
            {
                form = new DoctorForm
                {
                    DoctorId = doctor.DoctorId,
                    FullName = doctor.User!.FullName,
                    Email = doctor.User.Email,
                    Phone = doctor.User.Phone,
                    SpecializationId = doctor.SpecializationId,
                    LicenseNo = doctor.LicenseNo
                };
            }
        }

        return View(await BuildDoctorsPageAsync(q, form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDoctor([Bind(Prefix = "Form")] DoctorForm form)
    {
        Doctor? doctor = null;
        if (!string.IsNullOrEmpty(form.DoctorId))
        {
            doctor = await _db.Doctors.Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == form.DoctorId);

            if (doctor == null)
            {
                TempData["Error"] = "That doctor no longer exists.";
                return RedirectToAction(nameof(Doctors));
            }
        }

        if (ModelState.IsValid)
        {
            await CheckDuplicatesAsync(form, doctor);
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Doctors), await BuildDoctorsPageAsync(null, form));
        }

        var fullName = form.FullName.Trim();
        var email = form.Email.Trim().ToLowerInvariant();
        var phone = CleanPhone(form.Phone);
        var license = form.LicenseNo.Trim();

        if (doctor != null)
        {
            if (doctor.User!.Email != email)
            {
                // A link sent to the old address must stop working
                doctor.User.token = null;
                doctor.User.token_expiry = null;
            }

            doctor.User.FullName = fullName;
            doctor.User.Email = email;
            doctor.User.Phone = phone;
            doctor.SpecializationId = form.SpecializationId;
            doctor.LicenseNo = license;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{fullName} was updated.";
            return RedirectToAction(nameof(Doctors));
        }

        var token = Guid.NewGuid().ToString();
        var user = new User
        {
            UserId = await _ids.NextUserIdAsync(Roles.Doctor),
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = Roles.Doctor,
            AccountStatus = Active,
            // Nobody knows this password. The doctor chooses their own from the emailed link.
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
            email_verified = true,   // without this the doctor cannot log in
            token = token,
            token_expiry = DateTime.Now.AddHours(24)
        };

        _db.Users.Add(user);
        _db.Doctors.Add(new Doctor
        {
            DoctorId = await _ids.NextDoctorIdAsync(),
            UserId = user.UserId,
            SpecializationId = form.SpecializationId,
            LicenseNo = license
        });
        await _db.SaveChangesAsync();   // saves both rows, or neither

        try
        {
            SendSetPasswordEmail(email, token);
            TempData["Success"] = $"{fullName} was added. A link to set a password was emailed.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Doctor saved but the email failed.");
            TempData["Error"] = $"{fullName} was added, but the email failed. The doctor can use Forgot password.";
        }

        return RedirectToAction(nameof(Doctors));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDoctor(string id)
    {
        var doctor = await _db.Doctors.Include(d => d.User)
            .FirstOrDefaultAsync(d => d.DoctorId == id);

        if (doctor == null)
        {
            TempData["Error"] = "That doctor no longer exists.";
            return RedirectToAction(nameof(Doctors));
        }

        else if (await _db.Availabilities.AnyAsync(a => a.DoctorId == id))
        {
            doctor.User!.AccountStatus = Inactive;
            await _db.SaveChangesAsync();
            TempData["Error"] = $"{doctor.User.FullName} cannot be deleted because they have availabilities. Their account was set to Inactive.";
            return RedirectToAction(nameof(Doctors));
        }

        else
        {
            _db.Users.Remove(doctor.User!);
            _db.Doctors.Remove(doctor);
            _db.Specializations.Remove(_db.Specializations.Where(s => s.SpecializationId == doctor.SpecializationId && !_db.Doctors.Any(d => d.SpecializationId == s.SpecializationId)).FirstOrDefault());
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{doctor.User!.FullName} was deleted.";
        }
        
        return RedirectToAction(nameof(Doctors));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateDoctor(string id)
    {
        var doctor = await _db.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.DoctorId == id);

        if (doctor != null)
        {
            doctor.User!.AccountStatus = Active;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{doctor.User.FullName} was activated.";
        }

        return RedirectToAction(nameof(Doctors));
    }

    private async Task<DoctorsPageViewModel> BuildDoctorsPageAsync(string? q, DoctorForm form)
    {
        var query = _db.Doctors.AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(d =>
                d.User!.FullName.ToLower().Contains(term) ||
                d.Specialization!.SpecializationName.ToLower().Contains(term) ||
                d.LicenseNo.ToLower().Contains(term));
        }

        return new DoctorsPageViewModel
        {
            Search = q,
            Form = form,
            Doctors = await query.OrderBy(d => d.DoctorId).ToListAsync(),
            Specializations = await _db.Specializations.AsNoTracking()
                .OrderBy(s => s.SpecializationId).ToListAsync()
        };
    }

    private async Task CheckDuplicatesAsync(DoctorForm form, Doctor? current)
    {
        var userId = current?.UserId;
        var doctorId = current?.DoctorId;
        var email = form.Email.Trim().ToLowerInvariant();
        var phone = CleanPhone(form.Phone);
        var license = form.LicenseNo.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email && u.UserId != userId))
            ModelState.AddModelError("Form.Email", "This email is already used by another account.");

        if (await _db.Users.AnyAsync(u => u.Phone == phone && u.Role != Roles.Admin && u.UserId != userId))
            ModelState.AddModelError("Form.Phone", "This phone number is already used by another account.");

        if (await _db.Doctors.AnyAsync(d => d.LicenseNo.ToLower() == license && d.DoctorId != doctorId))
            ModelState.AddModelError("Form.LicenseNo", "This license number is already registered.");

        if (!await _db.Specializations.AnyAsync(s => s.SpecializationId == form.SpecializationId))
            ModelState.AddModelError("Form.SpecializationId", "Please choose a specialization.");
    }

    private static string CleanPhone(string phone) =>
    new string(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());

    private void SendSetPasswordEmail(string email, string token)
    {
        var link = Url.Action("ResetPassword", "Account", new { token }, Request.Scheme);
        var mail = new MailMessage
        {
            Subject = "Your HAMS doctor account",
            Body = $"An account was created for you. Set your password within 24 hours: {link}"
        };
        mail.To.Add(new MailAddress(email));
        _mail.SendEmail(mail);
    }

    // ---------------------------------- Specializations ----------------------------------
    [HttpGet]
    public async Task<IActionResult> Specializations()
    {
        var specialties = await _db.Specializations
            .AsNoTracking()
            .OrderBy(s => s.SpecializationId)
            .ToListAsync();

        return View(specialties);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSpecialization(string? name)
    {

        if (!await IsNameValidAsync(name, null))
        {
            TempData["Error"] = "Specialization name already exists.";
            return RedirectToAction(nameof(Specializations));
        }

        var newSpecialization = new Specialization
        {
            SpecializationId = await _ids.NextSpecializationIdAsync(),
            SpecializationName = name.Trim()
        };

        _db.Specializations.Add(newSpecialization);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{name} was added.";

        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSpecialization(string id, string name)
    {
        var specialization = await _db.Specializations.FirstOrDefaultAsync(s => s.SpecializationId == id);
        if (specialization == null)
        {
            TempData["Error"] = "Specialization not found.";
            return RedirectToAction(nameof(Specializations));
        }

        else if (!await IsNameValidAsync(name, id))
        {
            return RedirectToAction(nameof(Specializations));
        }

        else{
        specialization.SpecializationName = name.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Specialization was updated.";
        }

        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpecialization(string id)
    {
        var specialization = await _db.Specializations.FirstOrDefaultAsync(s => s.SpecializationId == id);
        if (specialization == null)
        {
            TempData["Error"] = "Specialization not found.";
            return RedirectToAction(nameof(Specializations));
        }
        else if (await _db.Doctors.AnyAsync(d => d.SpecializationId == id))
        {
            TempData["Error"] = $"{specialization.SpecializationName} cannot be deleted because doctors are assigned to it.";
            return RedirectToAction(nameof(Specializations));
        }

        else {
            _db.Specializations.Remove(specialization);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{specialization.SpecializationName} was deleted.";
        }
        return RedirectToAction(nameof(Specializations));
    }

    private async Task<bool> IsNameValidAsync(string name, string? currentId)
    {
        if (name.Length < 3 || name.Length > 50)
        {
            TempData["Error"] = "Specialization name must be between 3 and 50 characters.";
            return false;
        }
        var lowerName = name.ToLower();
        if (_db.Specializations.Any(s => s.SpecializationName.ToLower() == lowerName && s.SpecializationId != currentId))
        {
            TempData["Error"] = "Specialization name already exists.";
            return false;
        }
        return true;
    }
}    