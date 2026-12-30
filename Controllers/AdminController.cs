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

    public AdminController(AppDbContext db, IdGenerator ids)
    {
        _db = db;
        _ids = ids;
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