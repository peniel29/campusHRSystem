using Microsoft.EntityFrameworkCore;
using CampusHRSystem.Models;

namespace CampusHRSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<AcademicUnit> AcademicUnits { get; set; }
        public DbSet<HREmployee> HREmployees { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // AcademicUnit configurations
            modelBuilder.Entity<AcademicUnit>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Code).HasMaxLength(20);
                entity.Property(e => e.UnitName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.UnitType).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.Status);
                entity.Property(e => e.CreatedDate);
            });

            // HREmployee configurations
            modelBuilder.Entity<HREmployee>(entity =>
            {
                entity.HasKey(e => e.UserId);
                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();

                entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Password).IsRequired();
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Position).IsRequired().HasMaxLength(100);
                entity.Property(e => e.RoleId).IsRequired();
                entity.Property(e => e.Email).IsRequired();
                entity.Property(e => e.PhoneNumber);
                entity.Property(e => e.AccountStatus).HasDefaultValue("ACTIVE");
                entity.Property(e => e.DateHired).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.PasswordHash);
            });
        }
    }
}