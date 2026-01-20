using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusHRSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthenticationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Phone",
                table: "HREmployees");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                table: "HREmployees",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AccountLockedUntil",
                table: "HREmployees",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "HREmployees",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginDate",
                table: "HREmployees",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountLockedUntil",
                table: "HREmployees");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "HREmployees");

            migrationBuilder.DropColumn(
                name: "LastLoginDate",
                table: "HREmployees");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                table: "HREmployees",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "HREmployees",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
