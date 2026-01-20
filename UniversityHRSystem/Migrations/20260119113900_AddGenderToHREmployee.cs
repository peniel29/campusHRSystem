using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusHRSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddGenderToHREmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "HREmployees",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Gender",
                table: "HREmployees");
        }
    }
}
