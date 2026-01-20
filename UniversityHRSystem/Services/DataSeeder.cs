using CampusHRSystem.Data;
using CampusHRSystem.Models;
using CampusHRSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace CampusHRSystem.Services
{
    public interface IDataSeeder
    {
        Task SeedAdminUserAsync();
        bool IsFirstTimeSetup();
    }

    public class DataSeeder : IDataSeeder
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DataSeeder> _logger;
        private readonly IConfiguration _configuration;

        public DataSeeder(ApplicationDbContext context, ILogger<DataSeeder> logger, IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _configuration = configuration;
        }

        public bool IsFirstTimeSetup()
        {
            return !_context.HREmployees.Any(e => e.RoleId == "ADMIN");
        }

        public async Task SeedAdminUserAsync()
        {
            try
            {
                // Check if any admin already exists
                var adminExists = await _context.HREmployees
                    .AnyAsync(e => e.RoleId == "ADMIN");

                if (adminExists)
                {
                    _logger.LogInformation("Admin user already exists. Skipping seed.");
                    return;
                }

                // Get seeded admin credentials from configuration or use defaults
                var defaultAdminUsername = _configuration["SeededAdmin:Username"] ?? "admin";
                var defaultAdminPassword = _configuration["SeededAdmin:Password"] ?? "Admin@123";
                var defaultAdminEmail = _configuration["SeededAdmin:Email"] ?? "admin@haramaya.edu.et";
                var defaultAdminFullName = _configuration["SeededAdmin:FullName"] ?? "System Administrator";

                // Hash the password using utility class
                var hashedPassword = PasswordHasher.HashPassword(defaultAdminPassword);

                // Create seeded admin
                var adminUser = new HREmployee
                {
                    Username = defaultAdminUsername,
                    Password = defaultAdminPassword,
                    PasswordHash = hashedPassword,
                    FullName = defaultAdminFullName,
                    Position = "System Administrator",
                    RoleId = "ADMIN",
                    Email = defaultAdminEmail,
                    PhoneNumber = null,
                    AccountStatus = "ACTIVE",
                    DateHired = DateTime.Now,
                    CreatedDate = DateTime.Now,
                    FailedLoginAttempts = 0,
                    LastLoginDate = null,
                    AccountLockedUntil = null
                };

                _context.HREmployees.Add(adminUser);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Seeded admin user created successfully: {Username}", defaultAdminUsername);

                // Create a sample academic unit
                var academicUnit = new AcademicUnit
                {
                    Code = "CS",
                    UnitName = "Computer Science Department",
                    UnitType = "DEPARTMENT",
                    Description = "Department of Computer Science",
                    Status = "ACTIVE",
                    CreatedDate = DateTime.Now
                };

                _context.AcademicUnits.Add(academicUnit);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Sample academic unit created");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding admin user");
                throw;
            }
        }
    }
}