using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhancedEcommerceFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "leadsheets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    composer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    arranger = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    lyricist = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    genre = table.Column<int>(type: "integer", nullable: false),
                    category = table.Column<int>(type: "integer", nullable: false),
                    key_signature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tempo = table.Column<int>(type: "integer", nullable: true),
                    time_signature = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    difficulty = table.Column<int>(type: "integer", nullable: false),
                    duration_seconds = table.Column<int>(type: "integer", nullable: true),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    chord_progression = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    form = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    base_price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    discount_price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    discount_valid_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    discount_valid_to = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    discount_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    license_type = table.Column<int>(type: "integer", nullable: false),
                    visibility = table.Column<int>(type: "integer", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    preview_page_count = table.Column<int>(type: "integer", nullable: true),
                    preview_duration_seconds = table.Column<int>(type: "integer", nullable: true),
                    copyright_notice = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    publisher = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    publication_year = table.Column<int>(type: "integer", nullable: true),
                    is_public_domain = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    download_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    view_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    average_rating = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false, defaultValue: 0.0m),
                    rating_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    tags = table.Column<List<string>>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leadsheets", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_category",
                table: "leadsheets",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_composer",
                table: "leadsheets",
                column: "composer");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_created_at",
                table: "leadsheets",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_created_by",
                table: "leadsheets",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_difficulty",
                table: "leadsheets",
                column: "difficulty");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_genre",
                table: "leadsheets",
                column: "genre");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_is_published",
                table: "leadsheets",
                column: "is_published");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_title",
                table: "leadsheets",
                column: "title");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_visibility",
                table: "leadsheets",
                column: "visibility");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leadsheets");
        }
    }
}
