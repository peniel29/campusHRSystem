using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusHRSystem.Data;
using CampusHRSystem.Models;
using CampusHRSystem.Services;
using CampusHRSystem.ViewModels;
using CampusHRSystem.Filters;

namespace CampusHRSystem.Controllers
{
    [AuthorizeAdmin]
    public class EmployeeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeController> _logger;
        private readonly IAuthService _authService;
        private readonly ISessionService _sessionService;

        public EmployeeController(ApplicationDbContext context, ILogger<EmployeeController> logger,
                                 IAuthService authService, ISessionService sessionService)
        {
            _context = context;
            _logger = logger;
            _authService = authService;
            _sessionService = sessionService;
        }

        // GET: List all HR employees
        public IActionResult Index()
        {
            try
            {
                var employees = _context.HREmployees
                    .OrderBy(e => e.RoleId)
                    .ThenBy(e => e.FullName)
                    .ToList();
                return View(employees);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading HR employees list");
                TempData["ErrorMessage"] = "Error loading HR employees. Please try again.";
                return View(new List<HREmployee>());
            }
        }

        // GET: Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Employee ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var employee = await _context.HREmployees
                .FirstOrDefaultAsync(m => m.UserId == id);

            if (employee == null)
            {
                TempData["ErrorMessage"] = "HR employee not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(employee);
        }

        // GET: Create form
        public IActionResult Create()
        {
            var model = new CreateEmployeeViewModel
            {
                AccountStatus = "ACTIVE",
                DateHired = DateTime.Now,
                RoleId = "DATA_CLERK"
            };
            return View(model);
        }

        // POST: Create HR employee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateEmployeeViewModel model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Check for duplicate username
                    var existingUser = await _context.HREmployees
                        .FirstOrDefaultAsync(u => u.Username == model.Username);

                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Username", "Username already exists. Please choose a different username.");
                        return View(model);
                    }

                    // Check for duplicate email
                    existingUser = await _context.HREmployees
                        .FirstOrDefaultAsync(u => u.Email == model.Email);

                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Email", "Email already registered. Please use a different email.");
                        return View(model);
                    }

                    // Hash the password
                    var passwordHash = HashPassword(model.Password);

                    // Create new employee entity
                    var employee = new HREmployee
                    {
                        Username = model.Username,
                        Password = model.Password,
                        PasswordHash = passwordHash,
                        FullName = model.FullName,
                        Gender = model.Gender,
                        Position = model.Position,
                        RoleId = model.RoleId,
                        Email = model.Email,
                        PhoneNumber = model.PhoneNumber,
                        AccountStatus = model.AccountStatus,
                        DateHired = model.DateHired,
                        CreatedDate = DateTime.Now
                    };

                    _context.Add(employee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"HR employee '{employee.FullName}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating HR employee");
                ModelState.AddModelError("", "An error occurred while creating the employee. Please try again.");
                return View(model);
            }
        }

        // GET: Edit form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Employee ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var employee = await _context.HREmployees.FindAsync(id);
            if (employee == null)
            {
                TempData["ErrorMessage"] = "HR employee not found.";
                return RedirectToAction(nameof(Index));
            }

            // Create ViewModel from entity
            var model = new EditEmployeeViewModel
            {
                UserId = employee.UserId,
                Username = employee.Username,
                FullName = employee.FullName,
                Position = employee.Position,
                RoleId = employee.RoleId,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                AccountStatus = employee.AccountStatus,
                DateHired = employee.DateHired
            };

            return View(model);
        }

        // POST: Edit HR employee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditEmployeeViewModel model)
        {
            if (id != model.UserId)
            {
                TempData["ErrorMessage"] = "Employee ID mismatch.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Check for duplicate username (excluding current user)
                    var existingUser = await _context.HREmployees
                        .FirstOrDefaultAsync(u => u.Username == model.Username && u.UserId != id);

                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Username", "Username already exists. Please choose a different username.");
                        return View(model);
                    }

                    // Check for duplicate email (excluding current user)
                    existingUser = await _context.HREmployees
                        .FirstOrDefaultAsync(u => u.Email == model.Email && u.UserId != id);

                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Email", "Email already registered. Please use a different email.");
                        return View(model);
                    }

                    // Get existing employee
                    var existingEmployee = await _context.HREmployees.FindAsync(id);
                    if (existingEmployee == null)
                    {
                        TempData["ErrorMessage"] = "Employee not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Update employee properties
                    existingEmployee.Username = model.Username;
                    existingEmployee.FullName = model.FullName;
                    existingEmployee.Gender = model.Gender;
                    existingEmployee.Position = model.Position;
                    existingEmployee.RoleId = model.RoleId;
                    existingEmployee.Email = model.Email;
                    existingEmployee.PhoneNumber = model.PhoneNumber;
                    existingEmployee.AccountStatus = model.AccountStatus;
                    existingEmployee.DateHired = model.DateHired;

                    // Only update password if provided
                    if (!string.IsNullOrEmpty(model.NewPassword))
                    {
                        existingEmployee.PasswordHash = HashPassword(model.NewPassword);
                        existingEmployee.Password = model.NewPassword;
                    }

                    _context.Update(existingEmployee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"HR employee '{existingEmployee.FullName}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(model.UserId))
                    {
                        TempData["ErrorMessage"] = "Employee no longer exists.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(model);
        }

        // GET: Delete confirmation
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Employee ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var employee = await _context.HREmployees
                .FirstOrDefaultAsync(m => m.UserId == id);

            if (employee == null)
            {
                TempData["ErrorMessage"] = "HR employee not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(employee);
        }

        // POST: Delete HR employee (soft delete)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var employee = await _context.HREmployees.FindAsync(id);
                if (employee == null)
                {
                    TempData["ErrorMessage"] = "HR employee not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Don't allow deleting if already inactive
                if (employee.AccountStatus == "INACTIVE")
                {
                    TempData["ErrorMessage"] = $"Employee '{employee.FullName}' is already inactive.";
                    return RedirectToAction(nameof(Index));
                }

                // Soft delete by changing account status
                employee.AccountStatus = "INACTIVE";
                _context.HREmployees.Update(employee);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"HR employee '{employee.FullName}' deactivated successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating HR employee");
                TempData["ErrorMessage"] = "An error occurred while deactivating the employee. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Activate HR Employee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            try
            {
                var employee = await _context.HREmployees.FindAsync(id);
                if (employee == null)
                {
                    TempData["ErrorMessage"] = "HR employee not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if already active
                if (employee.AccountStatus == "ACTIVE")
                {
                    TempData["ErrorMessage"] = $"Employee '{employee.FullName}' is already active.";
                    return RedirectToAction(nameof(Index));
                }

                // Activate by changing account status
                employee.AccountStatus = "ACTIVE";
                _context.HREmployees.Update(employee);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"HR employee '{employee.FullName}' activated successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating HR employee");
                TempData["ErrorMessage"] = "An error occurred while activating the employee. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool EmployeeExists(int id)
        {
            return _context.HREmployees.Any(e => e.UserId == id);
        }

        private string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }
}
