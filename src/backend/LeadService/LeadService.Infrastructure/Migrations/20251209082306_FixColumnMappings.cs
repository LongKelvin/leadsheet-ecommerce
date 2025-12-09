using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixColumnMappings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Status",
                schema: "leadservice",
                table: "leadsheets",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "StatisticsId",
                schema: "leadservice",
                table: "leadsheets",
                newName: "statistics_id");

            migrationBuilder.RenameColumn(
                name: "PricingId",
                schema: "leadservice",
                table: "leadsheets",
                newName: "pricing_id");

            migrationBuilder.RenameColumn(
                name: "CopyrightId",
                schema: "leadservice",
                table: "leadsheets",
                newName: "copyright_id");

            migrationBuilder.AlterColumn<int>(
                name: "status",
                schema: "leadservice",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<Guid>(
                name: "audio_preview_file_id",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "audio_preview_object_key",
                schema: "leadservice",
                table: "leadsheets",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "audio_preview_url",
                schema: "leadservice",
                table: "leadsheets",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "main_file_file_id",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "main_file_object_key",
                schema: "leadservice",
                table: "leadsheets",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "main_file_url",
                schema: "leadservice",
                table: "leadsheets",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "audio_preview_file_id",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "audio_preview_object_key",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "audio_preview_url",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "main_file_file_id",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "main_file_object_key",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "main_file_url",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.RenameColumn(
                name: "status",
                schema: "leadservice",
                table: "leadsheets",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "statistics_id",
                schema: "leadservice",
                table: "leadsheets",
                newName: "StatisticsId");

            migrationBuilder.RenameColumn(
                name: "pricing_id",
                schema: "leadservice",
                table: "leadsheets",
                newName: "PricingId");

            migrationBuilder.RenameColumn(
                name: "copyright_id",
                schema: "leadservice",
                table: "leadsheets",
                newName: "CopyrightId");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "leadservice",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);
        }
    }
}
