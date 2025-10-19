using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonRoleProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "people",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_arranger",
                table: "people",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_composer",
                table: "people",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_producer",
                table: "people",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_active",
                table: "people");

            migrationBuilder.DropColumn(
                name: "is_arranger",
                table: "people");

            migrationBuilder.DropColumn(
                name: "is_composer",
                table: "people");

            migrationBuilder.DropColumn(
                name: "is_producer",
                table: "people");
        }
    }
}
