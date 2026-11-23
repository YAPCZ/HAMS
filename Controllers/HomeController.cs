using HAMS.Data;
using HAMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HAMS.Controllers;

public class HomeController : Controller
{
    // Shown when the database is not connected yet, so the page still works on the first run.
    private static readonly string[] DefaultSpecialties =
        { "General Medicine", "Cardiology", "Dermatology", "Pediatrics", "Orthopedics" };

    private readonly AppDbContext _db;
    private readonly ILogger<HomeController> _logger;

    public HomeController(AppDbContext db, ILogger<HomeController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel { Specialties = DefaultSpecialties.ToList() };

        try
        {
            var specialties = await _db.Specializations
                .AsNoTracking()
                .OrderBy(s => s.SpecializationName)
                .Select(s => s.SpecializationName)
                .ToListAsync();

            if (specialties.Count > 0)
            {
                vm.Specialties = specialties;
            }

            vm.DoctorCount = await _db.Doctors.CountAsync();
            vm.FromDatabase = true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read the home page data from the database. Showing the default specialties.");
        }

        return View(vm);
    }

    public IActionResult Error() => View();
}
