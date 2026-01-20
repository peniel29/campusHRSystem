using System.ComponentModel.DataAnnotations;

namespace CampusHRSystem.Models
{
    public class AcademicUnit
    {
        [Key]
        public int Id { get; set; }

        // Rename from UnitCode to Code to match database column
        [Display(Name = "Code")]
        [StringLength(20, ErrorMessage = "Code cannot exceed 20 characters")]
        public string? Code { get; set; } // This was UnitCode

        [Required(ErrorMessage = "Unit name is required")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        [Display(Name = "Unit Name")]
        public string UnitName { get; set; }

        [Required(ErrorMessage = "Unit type is required")]
        [Display(Name = "Unit Type")]
        public string UnitType { get; set; } // College / School / Department

        [Display(Name = "Description")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string? Description { get; set; }

        // Add these back since they exist in database
        [Display(Name = "Status")]
        public string? Status { get; set; } = "ACTIVE";

        [Display(Name = "Created Date")]
        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        // Add other columns that exist in database
        public int? ClusterId { get; set; }
        public int? StructureId { get; set; }
    }
}