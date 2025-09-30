using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadSheetStatusAndFileIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "leadservice",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                schema: "leadservice",
                table: "leadsheets");
        }
    }
}
