using CampusHRSystem.Data;
using CampusHRSystem.Models;
using CampusHRSystem.Utilities;
using CampusHRSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusHRSystem.Services
{
    public interface IAuthService
    {
        Task<HREmployee?> AuthenticateAsync(string username, string password);
        Task<bool> RegisterAsync(RegisterViewModel model, string role = "DATA_CLERK");
        Task<bool> CanRegisterAdminAsync(int currentUserId);
        Task<bool> RegisterAdminAsync(RegisterViewModel model, int createdByAdminId);
        Task<HREmployee?> GetUserByIdAsync(int userId);
        Task UpdateLastLoginAsync(int userId);
        Task<bool> IsAccountLockedAsync(HREmployee user);
        Task IncrementFailedAttemptsAsync(HREmployee user);
        Task ResetFailedAttemptsAsync(HREmployee user);
        Task LockAccountAsync(HREmployee user);
        Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
        Task<bool> ResetPasswordAsync(int userId, string newPassword);
        Task<bool> DeactivateAccountAsync(int userId, int deactivatedByAdminId);
        Task<bool> ReactivateAccountAsync(int userId, int reactivatedByAdminId);
        Task<bool> UpdateUserProfileAsync(int userId, UpdateProfileViewModel model);
        Task<List<HREmployee>> GetAllUsersAsync();
        Task<HREmployee?> GetUserByUsernameAsync(string username);
        Task<HREmployee?> GetUserByEmailAsync(string email);
        Task<bool> UsernameExistsAsync(string username);
        Task<bool> EmailExistsAsync(string email);

       
    }

    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuthService> _logger;
        private const int MAX_FAILED_ATTEMPTS = 5;
        private const int LOCKOUT_MINUTES = 15;

        public AuthService(ApplicationDbContext context, ILogger<AuthService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public string HashPassword(string password)
        {
            return PasswordHasher.HashPassword(password);
        }

        public async Task<HREmployee?> AuthenticateAsync(string username, string password)
        {
            try
            {
                var user = await _context.HREmployees
                    .FirstOrDefaultAsync(u => u.Username == username);

                if (user == null)
                {
                    _logger.LogWarning("Authentication failed: User '{Username}' not found", username);
                    return null;
                }

                // Check if account is active
                if (user.AccountStatus != "ACTIVE")
                {
                    _logger.LogWarning("Authentication failed: User '{Username}' account status is {Status}",
                        username, user.AccountStatus);
                    return null;
                }

                // Check if account is locked
                if (await IsAccountLockedAsync(user))
                {
                    _logger.LogWarning("Authentication failed: User '{Username}' account is locked until {LockedUntil}",
                        username, user.AccountLockedUntil);
                    return null;
                }

                // Verify password
                if (PasswordHasher.VerifyPassword(password, user.PasswordHash))
                {
                    await ResetFailedAttemptsAsync(user);
                    await UpdateLastLoginAsync(user.UserId);

                    _logger.LogInformation("User '{Username}' authenticated successfully", username);
                    return user;
                }
                else
                {
                    await IncrementFailedAttemptsAsync(user);

                    _logger.LogWarning("Authentication failed: Invalid password for user '{Username}'", username);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during authentication for user '{Username}'", username);
                return null;
            }
        }

        public async Task<bool> RegisterAsync(RegisterViewModel model, string role = "DATA_CLERK")
        {
            try
            {
                // Check if username exists
                if (await UsernameExistsAsync(model.Username))
                {
                    _logger.LogWarning("Registration failed: Username '{Username}' already exists", model.Username);
                    return false;
                }

                // Check if email exists
                if (await EmailExistsAsync(model.Email))
                {
                    _logger.LogWarning("Registration failed: Email '{Email}' already exists", model.Email);
                    return false;
                }

                // Validate password strength
                if (model.Password.Length < 6)
                {
                    _logger.LogWarning("Registration failed: Password too short for user '{Username}'", model.Username);
                    return false;
                }

                var newEmployee = new HREmployee
                {
                    Username = model.Username,
                    Password = model.Password,
                    PasswordHash = HashPassword(model.Password),
                    FullName = model.FullName,
                    Position = GetDefaultPositionByRole(role),
                    RoleId = role,
                    Email = model.Email,
                    PhoneNumber = null,
                    AccountStatus = "ACTIVE",
                    DateHired = DateTime.Now,
                    CreatedDate = DateTime.Now,
                    FailedLoginAttempts = 0,
                    LastLoginDate = null,
                    AccountLockedUntil = null
                };

                _context.HREmployees.Add(newEmployee);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User '{Username}' registered successfully with role '{Role}'",
                    model.Username, role);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration for user '{Username}'", model.Username);
                return false;
            }
        }

        public async Task<bool> CanRegisterAdminAsync(int currentUserId)
        {
            try
            {
                var currentUser = await _context.HREmployees.FindAsync(currentUserId);
                return currentUser?.RoleId == "ADMIN";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin registration permission for user ID {UserId}", currentUserId);
                return false;
            }
        }

        public async Task<bool> RegisterAdminAsync(RegisterViewModel model, int createdByAdminId)
        {
            try
            {
                // Verify the creator is an admin
                var creator = await _context.HREmployees.FindAsync(createdByAdminId);
                if (creator?.RoleId != "ADMIN")
                {
                    _logger.LogWarning("Admin registration failed: Creator {CreatorId} is not an admin", createdByAdminId);
                    return false;
                }

                // Check if username exists
                if (await UsernameExistsAsync(model.Username))
                {
                    _logger.LogWarning("Admin registration failed: Username '{Username}' already exists", model.Username);
                    return false;
                }

                // Check if email exists
                if (await EmailExistsAsync(model.Email))
                {
                    _logger.LogWarning("Admin registration failed: Email '{Email}' already exists", model.Email);
                    return false;
                }

                // Validate password strength for admin (stronger requirements)
                if (model.Password.Length < 8 ||
                    !model.Password.Any(char.IsUpper) ||
                    !model.Password.Any(char.IsLower) ||
                    !model.Password.Any(char.IsDigit))
                {
                    _logger.LogWarning("Admin registration failed: Password does not meet strength requirements");
                    return false;
                }

                var newAdmin = new HREmployee
                {
                    Username = model.Username,
                    Password = model.Password,
                    PasswordHash = HashPassword(model.Password),
                    FullName = model.FullName,
                    Position = "System Administrator",
                    RoleId = "ADMIN",
                    Email = model.Email,
                    PhoneNumber = null,
                    AccountStatus = "ACTIVE",
                    DateHired = DateTime.Now,
                    CreatedDate = DateTime.Now,
                    FailedLoginAttempts = 0,
                    LastLoginDate = null,
                    AccountLockedUntil = null
                };

                _context.HREmployees.Add(newAdmin);
                await _context.SaveChangesAsync();

                _logger.LogInformation("New admin '{AdminUsername}' created successfully by '{CreatorUsername}'",
                    model.Username, creator.Username);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating admin user '{Username}'", model.Username);
                return false;
            }
        }

        public async Task<HREmployee?> GetUserByIdAsync(int userId)
        {
            try
            {
                return await _context.HREmployees.FindAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by ID {UserId}", userId);
                return null;
            }
        }

        public async Task UpdateLastLoginAsync(int userId)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                if (user != null)
                {
                    user.LastLoginDate = DateTime.Now;
                    await _context.SaveChangesAsync();

                    _logger.LogDebug("Updated last login for user ID {UserId}", userId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating last login for user ID {UserId}", userId);
            }
        }

        public async Task<bool> IsAccountLockedAsync(HREmployee user)
        {
            try
            {
                if (user.AccountLockedUntil.HasValue && user.AccountLockedUntil.Value > DateTime.Now)
                {
                    return true;
                }

                // If lockout period has expired, reset the lock
                if (user.AccountLockedUntil.HasValue && user.AccountLockedUntil.Value <= DateTime.Now)
                {
                    user.AccountLockedUntil = null;
                    user.FailedLoginAttempts = 0;
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Account lock expired for user '{Username}'", user.Username);
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking account lock status for user '{Username}'", user.Username);
                return false;
            }
        }

        public async Task IncrementFailedAttemptsAsync(HREmployee user)
        {
            try
            {
                user.FailedLoginAttempts = (user.FailedLoginAttempts ?? 0) + 1;

                _logger.LogWarning("Failed login attempt {AttemptNumber} for user '{Username}'",
                    user.FailedLoginAttempts, user.Username);

                if (user.FailedLoginAttempts >= MAX_FAILED_ATTEMPTS)
                {
                    await LockAccountAsync(user);
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing failed attempts for user '{Username}'", user.Username);
            }
        }

        public async Task ResetFailedAttemptsAsync(HREmployee user)
        {
            try
            {
                user.FailedLoginAttempts = 0;
                user.AccountLockedUntil = null;
                await _context.SaveChangesAsync();

                _logger.LogDebug("Reset failed attempts for user '{Username}'", user.Username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting failed attempts for user '{Username}'", user.Username);
            }
        }

        public async Task LockAccountAsync(HREmployee user)
        {
            try
            {
                user.AccountLockedUntil = DateTime.Now.AddMinutes(LOCKOUT_MINUTES);
                await _context.SaveChangesAsync();

                _logger.LogWarning("Account locked for user '{Username}' until {LockedUntil}",
                    user.Username, user.AccountLockedUntil);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error locking account for user '{Username}'", user.Username);
            }
        }

        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                if (user == null)
                    return false;

                // Verify current password
                if (!PasswordHasher.VerifyPassword(currentPassword, user.PasswordHash))
                    return false;

                // Update to new password
                user.PasswordHash = HashPassword(newPassword);
                user.Password = newPassword;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Password changed successfully for user ID {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password for user ID {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> ResetPasswordAsync(int userId, string newPassword)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                if (user == null)
                    return false;

                user.PasswordHash = HashPassword(newPassword);
                user.Password = newPassword;
                user.AccountLockedUntil = null;
                user.FailedLoginAttempts = 0;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Password reset successfully for user ID {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for user ID {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> DeactivateAccountAsync(int userId, int deactivatedByAdminId)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                var admin = await _context.HREmployees.FindAsync(deactivatedByAdminId);

                if (user == null || admin?.RoleId != "ADMIN")
                    return false;

                user.AccountStatus = "INACTIVE";
                await _context.SaveChangesAsync();

                _logger.LogInformation("Account deactivated for user '{Username}' by admin '{AdminUsername}'",
                    user.Username, admin.Username);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating account for user ID {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> ReactivateAccountAsync(int userId, int reactivatedByAdminId)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                var admin = await _context.HREmployees.FindAsync(reactivatedByAdminId);

                if (user == null || admin?.RoleId != "ADMIN")
                    return false;

                user.AccountStatus = "ACTIVE";
                user.AccountLockedUntil = null;
                user.FailedLoginAttempts = 0;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Account reactivated for user '{Username}' by admin '{AdminUsername}'",
                    user.Username, admin.Username);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reactivating account for user ID {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> UpdateUserProfileAsync(int userId, UpdateProfileViewModel model)
        {
            try
            {
                var user = await _context.HREmployees.FindAsync(userId);
                if (user == null)
                    return false;

                user.FullName = model.FullName;
                user.Email = model.Email;
                user.PhoneNumber = model.PhoneNumber;
                user.Position = model.Position;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Profile updated successfully for user ID {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile for user ID {UserId}", userId);
                return false;
            }
        }

        public async Task<List<HREmployee>> GetAllUsersAsync()
        {
            try
            {
                return await _context.HREmployees
                    .OrderBy(e => e.RoleId)
                    .ThenBy(e => e.FullName)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                return new List<HREmployee>();
            }
        }

        public async Task<HREmployee?> GetUserByUsernameAsync(string username)
        {
            try
            {
                return await _context.HREmployees
                    .FirstOrDefaultAsync(u => u.Username == username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by username '{Username}'", username);
                return null;
            }
        }

        public async Task<HREmployee?> GetUserByEmailAsync(string email)
        {
            try
            {
                return await _context.HREmployees
                    .FirstOrDefaultAsync(u => u.Email == email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by email '{Email}'", email);
                return null;
            }
        }

        public async Task<bool> UsernameExistsAsync(string username)
        {
            try
            {
                return await _context.HREmployees
                    .AnyAsync(u => u.Username == username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking username existence '{Username}'", username);
                return true; // Return true to prevent registration on error
            }
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            try
            {
                return await _context.HREmployees
                    .AnyAsync(u => u.Email == email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking email existence '{Email}'", email);
                return true; // Return true to prevent registration on error
            }
        }

        // Helper methods
        private string GetDefaultPositionByRole(string role)
        {
            return role switch
            {
                "ADMIN" => "System Administrator",
                "HR_MANAGER" => "HR Manager",
                "CLUSTER_HEAD" => "Cluster Head",
                "DATA_CLERK" => "Data Clerk",
                "ACADEMIC_STAFF" => "Academic Staff",
                _ => "Staff Member"
            };
        }
    }
}