using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusHRSystem.Data;
using CampusHRSystem.Models;
using CampusHRSystem.Filters;

namespace CampusHRSystem.Controllers
{
    [AuthorizeAdmin]
    public class AcademicUnitController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AcademicUnitController> _logger;

        public AcademicUnitController(ApplicationDbContext context, ILogger<AcademicUnitController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: List all academic units
        public IActionResult Index()
        {
            try
            {
                var units = _context.AcademicUnits
                    .OrderBy(a => a.UnitType)
                    .ThenBy(a => a.UnitName)
                    .ToList();
                return View(units);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading academic units list");
                TempData["ErrorMessage"] = "Error loading academic units. Please try again.";
                return View(new List<AcademicUnit>());
            }
        }

        // GET: Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Academic unit ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var unit = await _context.AcademicUnits
                .FirstOrDefaultAsync(m => m.Id == id);

            if (unit == null)
            {
                TempData["ErrorMessage"] = "Academic unit not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(unit);
        }

        // GET: Create form
        public IActionResult Create()
        {
            return View();
        }

        // POST: Create academic unit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AcademicUnit unit)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Set default values for new academic units
                    unit.Status = "ACTIVE";
                    unit.CreatedDate = DateTime.Now;

                    // Check for duplicate Code (if provided)
                    if (!string.IsNullOrEmpty(unit.Code))
                    {
                        var existingUnit = await _context.AcademicUnits
                            .FirstOrDefaultAsync(a => a.Code == unit.Code);

                        if (existingUnit != null)
                        {
                            ModelState.AddModelError("Code", "Code already exists. Please use a different code.");
                            return View(unit);
                        }
                    }

                    _context.Add(unit);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Academic unit '{unit.UnitName}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                return View(unit);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error creating academic unit");
                ModelState.AddModelError("", "Unable to save changes. Please try again.");
                return View(unit);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating academic unit");
                ModelState.AddModelError("", "An unexpected error occurred. Please try again.");
                return View(unit);
            }
        }

        // GET: Edit form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Academic unit ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var unit = await _context.AcademicUnits.FindAsync(id);
            if (unit == null)
            {
                TempData["ErrorMessage"] = "Academic unit not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(unit);
        }

        // POST: Edit academic unit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AcademicUnit unit)
        {
            if (id != unit.Id)
            {
                TempData["ErrorMessage"] = "Academic unit ID mismatch.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Check for duplicate Code (excluding current unit)
                    if (!string.IsNullOrEmpty(unit.Code))
                    {
                        var existingUnit = await _context.AcademicUnits
                            .FirstOrDefaultAsync(a => a.Code == unit.Code && a.Id != id);

                        if (existingUnit != null)
                        {
                            ModelState.AddModelError("Code", "Code already exists. Please use a different code.");
                            return View(unit);
                        }
                    }

                    // Preserve CreatedDate
                    var existing = await _context.AcademicUnits.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.Id == id);
                    if (existing != null)
                    {
                        unit.CreatedDate = existing.CreatedDate;
                    }

                    _context.Update(unit);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Academic unit '{unit.UnitName}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AcademicUnitExists(unit.Id))
                    {
                        TempData["ErrorMessage"] = "Academic unit no longer exists.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(unit);
        }

        // GET: Delete confirmation
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Academic unit ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var unit = await _context.AcademicUnits
                .FirstOrDefaultAsync(m => m.Id == id);

            if (unit == null)
            {
                TempData["ErrorMessage"] = "Academic unit not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(unit);
        }

        // POST: Delete academic unit (soft delete)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var unit = await _context.AcademicUnits.FindAsync(id);
                if (unit == null)
                {
                    TempData["ErrorMessage"] = "Academic unit not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check current status
                var currentStatus = unit.Status ?? "ACTIVE";
                if (currentStatus == "INACTIVE")
                {
                    TempData["ErrorMessage"] = $"Academic unit '{unit.UnitName}' is already inactive.";
                    return RedirectToAction(nameof(Index));
                }

                // Soft delete by changing status
                unit.Status = "INACTIVE";
                _context.AcademicUnits.Update(unit);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Academic unit '{unit.UnitName}' deactivated successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating academic unit");
                TempData["ErrorMessage"] = "An error occurred while deactivating the academic unit. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Activate Academic Unit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            try
            {
                var unit = await _context.AcademicUnits.FindAsync(id);
                if (unit == null)
                {
                    TempData["ErrorMessage"] = "Academic unit not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if already active
                var currentStatus = unit.Status ?? "ACTIVE";
                if (currentStatus == "ACTIVE")
                {
                    TempData["ErrorMessage"] = $"Academic unit '{unit.UnitName}' is already active.";
                    return RedirectToAction(nameof(Index));
                }

                // Activate by changing status
                unit.Status = "ACTIVE";
                _context.AcademicUnits.Update(unit);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Academic unit '{unit.UnitName}' activated successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating academic unit");
                TempData["ErrorMessage"] = "An error occurred while activating the academic unit. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool AcademicUnitExists(int id)
        {
            return _context.AcademicUnits.Any(e => e.Id == id);
        }
    }
}
