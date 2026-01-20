using System.ComponentModel.DataAnnotations;

namespace CampusHRSystem.Models
{
    public class HREmployee
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Username is required")]
        [StringLength(50, ErrorMessage = "Username cannot exceed 50 characters")]
        [Display(Name = "Username")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        // NEW: Gender field
        [Required(ErrorMessage = "Gender is required")]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = "Male"; // Default value

        [Required(ErrorMessage = "Position is required")]
        [StringLength(100, ErrorMessage = "Position cannot exceed 100 characters")]
        [Display(Name = "Position")]
        public string Position { get; set; }

        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "User Role")]
        public string RoleId { get; set; } // ADMIN, HR_MANAGER, CLUSTER_HEAD, DATA_CLERK

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [Display(Name = "Phone Number")]
        [Phone(ErrorMessage = "Invalid phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Account Status")]
        public string AccountStatus { get; set; } = "ACTIVE"; // ACTIVE, INACTIVE, LOCKED

        [Display(Name = "Date Hired")]
        [DataType(DataType.Date)]
        public DateTime DateHired { get; set; } = DateTime.Now;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Password Hash")]
        public string PasswordHash { get; set; }
        public int? AssignedClusterId { get; set; }
        public int? AssignedUnitId { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public int? FailedLoginAttempts { get; set; }
        public DateTime? AccountLockedUntil { get; set; }
    }
}
