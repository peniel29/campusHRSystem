using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusHRSystem.Data;
using CampusHRSystem.Services;
using CampusHRSystem.Filters;
using CampusHRSystem.Models;
using CampusHRSystem.ViewModels;

namespace CampusHRSystem.Controllers
{
    [TypeFilter(typeof(AuthorizeAdminAttribute))]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;
        private readonly ISessionService _sessionService;
        private readonly IAuthService _authService;

        public AdminController(ApplicationDbContext context, ILogger<AdminController> logger,
                              ISessionService sessionService, IAuthService authService)
        {
            _context = context;
            _logger = logger;
            _sessionService = sessionService;
            _authService = authService;
        }

        // GET: Dashboard
        public IActionResult Dashboard()
        {
            SetSidebarStats();
            try
            {
                // Get current user info for display
                var currentUser = _sessionService.GetCurrentUser();
                ViewBag.CurrentUser = currentUser;

                var stats = new
                {
                    TotalAcademicUnits = _context.AcademicUnits.Count(),
                    TotalHREmployees = _context.HREmployees.Count(),
                    ActiveAcademicUnits = _context.AcademicUnits.Count(a =>
                        a.Status == null || a.Status == "ACTIVE"),
                    ActiveHREmployees = _context.HREmployees.Count(e => e.AccountStatus == "ACTIVE"),
                    MaleEmployees = _context.HREmployees.Count(e => e.Gender == "Male"),
                    FemaleEmployees = _context.HREmployees.Count(e => e.Gender == "Female")
                };

                ViewBag.Stats = stats;

                // Don't set TempData here - it should come from AuthController
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard. Please try again.";
                return View();
            }
        }

        // GET: Create new admin
        [HttpGet]
        public IActionResult CreateAdmin()
        {
            SetSidebarStats();
            // Verify current user is admin
            var currentUser = _sessionService.GetCurrentUser();
            if (currentUser?.RoleId != "ADMIN")
            {
                TempData["ErrorMessage"] = "Only administrators can create new admin accounts.";
                return RedirectToAction(nameof(Dashboard));
            }

            return View(new RegisterViewModel());
        }

        // POST: Create new admin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdmin(RegisterViewModel model)
        {
            // Verify current user is admin
            var currentUser = _sessionService.GetCurrentUser();
            if (currentUser?.RoleId != "ADMIN")
            {
                TempData["ErrorMessage"] = "Only administrators can create new admin accounts.";
                return RedirectToAction(nameof(Dashboard));
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var success = await _authService.RegisterAdminAsync(model, currentUser.UserId);

                if (!success)
                {
                    ModelState.AddModelError("", "Username or email already exists");
                    return View(model);
                }

                TempData["SuccessMessage"] = $"Administrator '{model.FullName}' created successfully!";
                return RedirectToAction("Index", "Employee");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating admin");
                ModelState.AddModelError("", "An error occurred while creating the administrator. Please try again.");
                return View(model);
            }
        }

        // POST: Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            SetSidebarStats();
            _sessionService.ClearSession();
            Response.Cookies.Delete("RememberMe");

            TempData["SuccessMessage"] = "Logged out successfully";
            return RedirectToAction("Login", "Auth");
        }

        [HttpGet]
        public async Task<IActionResult> DebugInfo()
        {
            var debugInfo = new
            {
                DatabaseExists = await _context.Database.CanConnectAsync(),
                TotalEmployees = await _context.HREmployees.CountAsync(),
                TotalAdmins = await _context.HREmployees.CountAsync(e => e.RoleId == "ADMIN"),
                EmployeesList = await _context.HREmployees
                    .Select(e => new { e.UserId, e.Username, e.FullName, e.RoleId, e.AccountStatus })
                    .ToListAsync(),
                ModelProperties = typeof(HREmployee).GetProperties()
                    .Select(p => new { Name = p.Name, Type = p.PropertyType.Name })
                    .ToList()
            };

            return Json(debugInfo);
        }

        // GET: Dashboard statistics (API endpoint)
        [HttpGet]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                // Fetch real statistics from database
                var totalAcademicUnits = await _context.AcademicUnits.CountAsync();
                var totalHREmployees = await _context.HREmployees.CountAsync();
                var activeAcademicUnits = await _context.AcademicUnits
                    .CountAsync(a => a.Status == null || a.Status == "ACTIVE");
                var activeHREmployees = await _context.HREmployees
                    .CountAsync(e => e.AccountStatus == "ACTIVE");

                // Get recent activity (last 24 hours)
                var yesterday = DateTime.Now.AddDays(-1);
                var recentActivity = await _context.HREmployees
                    .CountAsync(e => e.CreatedDate >= yesterday) +
                    await _context.AcademicUnits
                        .CountAsync(a => a.CreatedDate >= yesterday);

                var stats = new
                {
                    TotalAcademicUnits = totalAcademicUnits,
                    TotalHREmployees = totalHREmployees,
                    ActiveAcademicUnits = activeAcademicUnits,
                    ActiveHREmployees = activeHREmployees,
                    InactiveEmployees = totalHREmployees - activeHREmployees,
                    InactiveUnits = totalAcademicUnits - activeAcademicUnits,
                    RecentActivity = recentActivity,
                    LastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching dashboard stats");
                return Json(new
                {
                    TotalAcademicUnits = 0,
                    TotalHREmployees = 0,
                    ActiveAcademicUnits = 0,
                    ActiveHREmployees = 0,
                    InactiveEmployees = 0,
                    InactiveUnits = 0,
                    RecentActivity = 0,
                    LastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRecentActivity(int count = 5)
        {
            try
            {
                // Get recent academic units created (last 7 days)
                var sevenDaysAgo = DateTime.Now.AddDays(-7);

                var recentUnits = await _context.AcademicUnits
                    .Where(a => a.CreatedDate >= sevenDaysAgo)
                    .OrderByDescending(a => a.CreatedDate)
                    .Take(count)
                    .Select(a => new
                    {
                        Id = a.Id,
                        Type = "AcademicUnit",
                        Title = "New Academic Unit Created",
                        Description = $"{a.UnitName} ({a.UnitType})",
                        Time = a.CreatedDate,
                        Icon = "building",
                        Color = "primary"
                    })
                    .ToListAsync();

                // Get recent employees created (last 7 days)
                var recentEmployees = await _context.HREmployees
                    .Where(e => e.CreatedDate >= sevenDaysAgo)
                    .OrderByDescending(e => e.CreatedDate)
                    .Take(count)
                    .Select(e => new
                    {
                        Id = e.UserId,
                        Type = "Employee",
                        Title = "New Employee Registered",
                        Description = $"{e.FullName} - {e.Position}",
                        Time = e.CreatedDate,
                        Icon = "person-plus",
                        Color = "success"
                    })
                    .ToListAsync();

                // Get recent employee updates (last 7 days)
                var recentUpdates = await _context.HREmployees
                    .Where(e => e.LastLoginDate >= sevenDaysAgo)
                    .OrderByDescending(e => e.LastLoginDate)
                    .Take(count)
                    .Select(e => new
                    {
                        Id = e.UserId,
                        Type = "Login",
                        Title = "User Login",
                        Description = $"{e.FullName} logged in",
                        Time = e.LastLoginDate,
                        Icon = "box-arrow-in-right",
                        Color = "info"
                    })
                    .ToListAsync();

                // Combine all activities
                var allActivities = new List<object>();
                allActivities.AddRange(recentUnits);
                allActivities.AddRange(recentEmployees);
                allActivities.AddRange(recentUpdates);

                // Sort by time and take top
                var recentActivities = allActivities
                    .OrderByDescending(a => ((dynamic)a).Time)
                    .Take(count)
                    .Select(a => {
                        dynamic activity = a;
                        return new
                        {
                            activity.Id,
                            activity.Type,
                            activity.Title,
                            activity.Description,
                            Time = FormatTimeAgo(activity.Time),
                            activity.Icon,
                            activity.Color
                        };
                    })
                    .ToList();

                return Json(new { success = true, activities = recentActivities });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching recent activity");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Helper method to format time ago
        private string FormatTimeAgo(DateTime? dateTime)
        {
            if (!dateTime.HasValue) return "Just now";

            var timeSpan = DateTime.Now.Subtract(dateTime.Value);

            if (timeSpan <= TimeSpan.FromSeconds(60))
                return "Just now";

            if (timeSpan <= TimeSpan.FromMinutes(60))
                return $"{(int)timeSpan.TotalMinutes} min ago";

            if (timeSpan <= TimeSpan.FromHours(24))
                return $"{(int)timeSpan.TotalHours} hours ago";

            if (timeSpan <= TimeSpan.FromDays(30))
                return $"{(int)timeSpan.TotalDays} days ago";

            if (timeSpan <= TimeSpan.FromDays(365))
                return $"{(int)(timeSpan.TotalDays / 30)} months ago";

            return $"{(int)(timeSpan.TotalDays / 365)} years ago";
        }
        // Add this method to your AdminController.cs
        [HttpGet]
        public async Task<IActionResult> GetSidebarStats()
        {
            try
            {
                var totalUnits = await _context.AcademicUnits.CountAsync();
                var totalEmployees = await _context.HREmployees.CountAsync();
                var activeEmployees = await _context.HREmployees
                    .CountAsync(e => e.AccountStatus == "ACTIVE");
                var inactiveEmployees = totalEmployees - activeEmployees;

                return Json(new
                {
                    success = true,
                    totalUnits,
                    totalEmployees,
                    activeEmployees,
                    inactiveEmployees,
                    lastUpdated = DateTime.Now.ToString("HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sidebar stats");
                return Json(new
                {
                    success = false,
                    totalUnits = 0,
                    totalEmployees = 0,
                    inactiveEmployees = 0
                });
            }
        }
        private void SetSidebarStats()
        {
            try
            {
                var totalUnits = _context.AcademicUnits.Count();
                var totalEmployees = _context.HREmployees.Count();
                var activeEmployees = _context.HREmployees.Count(e => e.AccountStatus == "ACTIVE");
                var inactiveEmployees = totalEmployees - activeEmployees;

                ViewBag.SidebarUnits = totalUnits;
                ViewBag.SidebarEmployees = totalEmployees;
                ViewBag.SidebarInactiveEmployees = inactiveEmployees;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting sidebar stats");
                ViewBag.SidebarUnits = 0;
                ViewBag.SidebarEmployees = 0;
                ViewBag.SidebarInactiveEmployees = 0;
            }
        }
    }
}
