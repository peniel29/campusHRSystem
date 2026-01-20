using CampusHRSystem.Data;
using CampusHRSystem.Services;
using CampusHRSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CampusHRSystem.Controllers
{
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;
        private readonly ISessionService _sessionService;
        private readonly ILogger<AuthController> _logger;
        private readonly ApplicationDbContext _context;

        public AuthController(IAuthService authService, ISessionService sessionService,
                             ILogger<AuthController> logger, ApplicationDbContext context)
        {
            _authService = authService;
            _sessionService = sessionService;
            _logger = logger;
            _context = context;
        }

        // GET: /Auth/Login
        public IActionResult Login()
        {
            // If already logged in as admin, redirect to dashboard
            if (_sessionService.IsAuthenticated() && _sessionService.IsAdmin())
                return RedirectToAction("Dashboard", "Admin");

            return View(new LoginViewModel());
        }

        // POST: /Auth/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Please fill in all required fields correctly.";
                return View(model);
            }

            try
            {
                var user = await _authService.AuthenticateAsync(model.Username, model.Password);

                if (user == null)
                {
                    ViewBag.ErrorMessage = "Invalid username or password.";
                    return View(model);
                }

                // Check if account is locked
                if (await _authService.IsAccountLockedAsync(user))
                {
                    ViewBag.ErrorMessage = "Account is temporarily locked. Please try again later.";
                    return View(model);
                }

                // Check if user is admin
                var isAdmin = user.RoleId == "ADMIN";
                if (!isAdmin)
                {
                    ViewBag.ErrorMessage = "Only administrators can access this system.";
                    return View(model);
                }

                // Set session
                _sessionService.SetUserSession(user);

                // Set remember me cookie
                if (model.RememberMe)
                {
                    Response.Cookies.Append("RememberMe", user.UserId.ToString(), new CookieOptions
                    {
                        Expires = DateTime.Now.AddDays(7),
                        HttpOnly = true
                    });
                }

                _logger.LogInformation("User {Username} logged in successfully", user.Username);

                // Redirect to intended page or dashboard
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // Set single success message in TempData (not ViewBag)
                TempData["SuccessMessage"] = $"Welcome back, {user.FullName}!";
                return RedirectToAction("Dashboard", "Admin");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                ViewBag.ErrorMessage = "An error occurred during login. Please try again.";
                return View(model);
            }
        }

        // GET: /Auth/Register
        public IActionResult Register()
        {
            // Check if any admin exists
            var adminExists = _context.HREmployees.Any(e => e.RoleId == "ADMIN");

            if (adminExists)
            {
                TempData["ErrorMessage"] = "Admin registration is disabled. Please contact system administrator.";
                return RedirectToAction("Login");
            }

            return View(new RegisterViewModel());
        }

        // POST: /Auth/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Double-check: if any admin exists, deny registration
            var adminExists = _context.HREmployees.Any(e => e.RoleId == "ADMIN");
            if (adminExists)
            {
                ViewBag.ErrorMessage = "Admin registration is no longer available.";
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Please correct the errors below.";
                return View(model);
            }

            try
            {
                // First registration always creates an ADMIN
                var success = await _authService.RegisterAsync(model, "ADMIN");

                if (!success)
                {
                    ViewBag.ErrorMessage = "Username or email already exists. Please choose different credentials.";
                    return View(model);
                }

                TempData["SuccessMessage"] = "First admin account created successfully! Please login.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                ViewBag.ErrorMessage = "An error occurred during registration. Please try again.";
                return View(model);
            }
        }

        // POST: /Auth/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            _sessionService.ClearSession();
            Response.Cookies.Delete("RememberMe");

            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Login");
        }

        // GET: /Auth/ChangePassword
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            if (!_sessionService.IsAuthenticated())
                return RedirectToAction("Login");

            return View(new ChangePasswordViewModel());
        }

        // POST: /Auth/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _sessionService.GetCurrentUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login");

            try
            {
                var success = await _authService.ChangePasswordAsync(
                    userId.Value,
                    model.CurrentPassword,
                    model.NewPassword
                );

                if (success)
                {
                    TempData["SuccessMessage"] = "Password changed successfully!";
                    return RedirectToAction("Dashboard", "Admin");
                }
                else
                {
                    ViewBag.ErrorMessage = "Current password is incorrect.";
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                ViewBag.ErrorMessage = "An error occurred while changing password. Please try again.";
                return View(model);
            }
        }

        // GET: /Auth/Profile
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            if (!_sessionService.IsAuthenticated())
                return RedirectToAction("Login");

            var userId = _sessionService.GetCurrentUserId();
            var user = await _authService.GetUserByIdAsync(userId.Value);

            if (user == null)
                return RedirectToAction("Login");

            var model = new UpdateProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Position = user.Position
            };

            return View(model);
        }

        // POST: /Auth/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Profile(UpdateProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _sessionService.GetCurrentUserId();
            if (!userId.HasValue)
                return RedirectToAction("Login");

            try
            {
                var success = await _authService.UpdateUserProfileAsync(userId.Value, model);

                if (success)
                {
                    // Update session data
                    var user = await _authService.GetUserByIdAsync(userId.Value);
                    if (user != null)
                    {
                        _sessionService.SetUserSession(user);
                    }

                    TempData["SuccessMessage"] = "Profile updated successfully!";
                    return RedirectToAction("Dashboard", "Admin");
                }
                else
                {
                    ViewBag.ErrorMessage = "Failed to update profile. Please try again.";
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                ViewBag.ErrorMessage = "An error occurred while updating profile. Please try again.";
                return View(model);
            }
        }
    }
}