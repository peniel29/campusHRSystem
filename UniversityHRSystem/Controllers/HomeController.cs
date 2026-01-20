using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusHRSystem.Data;
using CampusHRSystem.Models;
using System.Diagnostics;
using CampusHRSystem.ViewModels;

namespace CampusHRSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Home Page
        public async Task<IActionResult> Index()
        {
            try
            {
                // Fetch statistics from database
                var totalAcademicUnits = await _context.AcademicUnits.CountAsync();
                var totalHREmployees = await _context.HREmployees.CountAsync();
                var activeAcademicUnits = await _context.AcademicUnits
                    .CountAsync(a => a.Status == null || a.Status == "ACTIVE");
                var activeHREmployees = await _context.HREmployees
                    .CountAsync(e => e.AccountStatus == "ACTIVE");
                var recentUnits = await _context.AcademicUnits
                    .CountAsync(a => a.CreatedDate >= DateTime.Now.AddDays(-7));
                var recentEmployees = await _context.HREmployees
                    .CountAsync(e => e.CreatedDate >= DateTime.Now.AddDays(-7));

                var stats = new
                {
                    TotalAcademicUnits = totalAcademicUnits,
                    TotalHREmployees = totalHREmployees,
                    ActiveAcademicUnits = activeAcademicUnits,
                    ActiveHREmployees = activeHREmployees,
                    RecentUnits = recentUnits,
                    RecentEmployees = recentEmployees,
                    InactiveUnits = totalAcademicUnits - activeAcademicUnits,
                    InactiveEmployees = totalHREmployees - activeHREmployees
                };

                ViewBag.Stats = stats;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page");

                // Return default stats if database error
                ViewBag.Stats = new
                {
                    TotalAcademicUnits = 0,
                    TotalHREmployees = 0,
                    ActiveAcademicUnits = 0,
                    ActiveHREmployees = 0,
                    RecentUnits = 0,
                    RecentEmployees = 0,
                    InactiveUnits = 0,
                    InactiveEmployees = 0
                };

                return View();
            }
        }

        // GET: Real-time statistics for AJAX calls
        [HttpGet]
        public async Task<IActionResult> GetRealTimeStats()
        {
            try
            {
                var totalAcademicUnits = await _context.AcademicUnits.CountAsync();
                var totalHREmployees = await _context.HREmployees.CountAsync();
                var activeAcademicUnits = await _context.AcademicUnits
                    .CountAsync(a => a.Status == null || a.Status == "ACTIVE");
                var activeHREmployees = await _context.HREmployees
                    .CountAsync(e => e.AccountStatus == "ACTIVE");
                var recentUnits = await _context.AcademicUnits
                    .CountAsync(a => a.CreatedDate >= DateTime.Now.AddDays(-7));
                var recentEmployees = await _context.HREmployees
                    .CountAsync(e => e.CreatedDate >= DateTime.Now.AddDays(-7));

                var stats = new
                {
                    TotalAcademicUnits = totalAcademicUnits,
                    TotalHREmployees = totalHREmployees,
                    ActiveAcademicUnits = activeAcademicUnits,
                    ActiveHREmployees = activeHREmployees,
                    RecentUnits = recentUnits,
                    RecentEmployees = recentEmployees,
                    InactiveUnits = totalAcademicUnits - activeAcademicUnits,
                    InactiveEmployees = totalHREmployees - activeHREmployees,
                    LastUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching real-time stats");
                return Json(new
                {
                    success = false,
                    message = "Error fetching statistics. Please try again."
                });
            }
        }

        // GET: Privacy Policy
        public IActionResult Privacy()
        {
            return View();
        }

        // GET: About Page
        public IActionResult About()
        {
            return View();
        }

        // GET: Contact Page
        public IActionResult Contact()
        {
            return View();
        }

        // GET: Error Page
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var errorViewModel = new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            };
            return View(errorViewModel);
        }

        // GET: System Health Check
        [HttpGet]
        public async Task<IActionResult> HealthCheck()
        {
            try
            {
                var healthInfo = new
                {
                    DatabaseConnected = await _context.Database.CanConnectAsync(),
                    TotalRecords = await _context.AcademicUnits.CountAsync() +
                                  await _context.HREmployees.CountAsync(),
                    ServerTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Uptime = Environment.TickCount / 1000 // Convert to seconds
                };

                return Json(new
                {
                    status = "healthy",
                    data = healthInfo,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    status = "unhealthy",
                    error = ex.Message,
                    timestamp = DateTime.UtcNow
                });
            }
        }

        // GET: Recent Activity for Home Page
        [HttpGet]
        public async Task<IActionResult> GetRecentActivity(int count = 3)
        {
            try
            {
                var sevenDaysAgo = DateTime.Now.AddDays(-7);

                // Get recent academic units
                var recentUnits = await _context.AcademicUnits
                    .Where(a => a.CreatedDate >= sevenDaysAgo)
                    .OrderByDescending(a => a.CreatedDate)
                    .Take(count)
                    .Select(a => new
                    {
                        Type = "AcademicUnit",
                        Title = "New Academic Unit",
                        Description = $"{a.UnitName} ({a.UnitType})",
                        Time = a.CreatedDate,
                        Icon = "building"
                    })
                    .ToListAsync();

                // Get recent employees
                var recentEmployees = await _context.HREmployees
                    .Where(e => e.CreatedDate >= sevenDaysAgo)
                    .OrderByDescending(e => e.CreatedDate)
                    .Take(count)
                    .Select(e => new
                    {
                        Type = "Employee",
                        Title = "New HR Employee",
                        Description = $"{e.FullName} - {e.Position}",
                        Time = e.CreatedDate,
                        Icon = "person-plus"
                    })
                    .ToListAsync();

                // Combine and sort
                var allActivities = new List<object>();
                allActivities.AddRange(recentUnits);
                allActivities.AddRange(recentEmployees);

                var recentActivities = allActivities
                    .OrderByDescending(a => ((dynamic)a).Time)
                    .Take(count)
                    .Select(a => {
                        dynamic activity = a;
                        return new
                        {
                            activity.Type,
                            activity.Title,
                            activity.Description,
                            Time = FormatTimeAgo(activity.Time),
                            activity.Icon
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
    }
}