using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadSheetThumbnailSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "preview_urls",
                schema: "leadservice",
                table: "leadsheets",
                type: "jsonb",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "thumbnail_file_id",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "thumbnail_object_key",
                schema: "leadservice",
                table: "leadsheets",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "thumbnail_url",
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
                name: "preview_urls",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "thumbnail_file_id",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "thumbnail_object_key",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "thumbnail_url",
                schema: "leadservice",
                table: "leadsheets");
        }
    }
}
