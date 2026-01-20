// Create new file: Services/SessionService.cs
using CampusHRSystem.Models;
using Microsoft.AspNetCore.Http;

namespace CampusHRSystem.Services
{
    public interface ISessionService
    {
        void SetUserSession(HREmployee user);
        HREmployee? GetCurrentUser();
        int? GetCurrentUserId();
        string? GetCurrentUserRole();
        bool IsAuthenticated();
        bool IsAdmin();
        void ClearSession();
        void SetSessionValue(string key, string value);
        string? GetSessionValue(string key);
    }

    public class SessionService : ISessionService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SessionService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public void SetUserSession(HREmployee user)
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null)
            {
                session.SetInt32("UserId", user.UserId);
                session.SetString("Username", user.Username);
                session.SetString("FullName", user.FullName);
                session.SetString("Role", user.RoleId);
                session.SetString("Email", user.Email);
                session.SetString("IsAuthenticated", "true");
            }
        }

        public HREmployee? GetCurrentUser()
        {
            if (!IsAuthenticated())
                return null;

            return new HREmployee
            {
                UserId = GetCurrentUserId() ?? 0,
                Username = _httpContextAccessor.HttpContext?.Session.GetString("Username") ?? "",
                FullName = _httpContextAccessor.HttpContext?.Session.GetString("FullName") ?? "",
                RoleId = GetCurrentUserRole() ?? "",
                Email = _httpContextAccessor.HttpContext?.Session.GetString("Email") ?? ""
            };
        }

        public int? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.Session.GetInt32("UserId");
        }

        public string? GetCurrentUserRole()
        {
            return _httpContextAccessor.HttpContext?.Session.GetString("Role");
        }

        public bool IsAuthenticated()
        {
            var isAuth = _httpContextAccessor.HttpContext?.Session.GetString("IsAuthenticated");
            return isAuth == "true" && GetCurrentUserId().HasValue;
        }

        public bool IsAdmin()
        {
            return IsAuthenticated() && GetCurrentUserRole() == "ADMIN";
        }

        public void ClearSession()
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null)
            {
                session.Clear();
            }
        }

        public void SetSessionValue(string key, string value)
        {
            _httpContextAccessor.HttpContext?.Session.SetString(key, value);
        }

        public string? GetSessionValue(string key)
        {
            return _httpContextAccessor.HttpContext?.Session.GetString(key);
        }
    }
}