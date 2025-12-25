using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialNormalizedSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_leadsheets",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "IX_leadsheets_category",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "IX_leadsheets_composer",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "IX_leadsheets_genre",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "arranger",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "average_rating",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "base_price",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "category",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "composer",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "copyright_notice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "discount_price",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "discount_reason",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "discount_valid_from",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "discount_valid_to",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "download_count",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "genre",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "is_public_domain",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "key_signature",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "lyricist",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "publication_year",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "publisher",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "rating_count",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "tags",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "view_count",
                table: "leadsheets");

            migrationBuilder.EnsureSchema(
                name: "leadservice");

            migrationBuilder.RenameTable(
                name: "leadsheets",
                newName: "leadsheets",
                newSchema: "leadservice");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_visibility",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_visibility");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_title",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_title");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_is_published",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_is_published");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_difficulty",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_difficulty");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_created_by",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_created_by");

            migrationBuilder.RenameIndex(
                name: "IX_leadsheets_created_at",
                schema: "leadservice",
                table: "leadsheets",
                newName: "idx_leadsheets_created_at");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                schema: "leadservice",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "NOW()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "leadservice",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "NOW()");

            migrationBuilder.AddColumn<Guid>(
                name: "CopyrightId",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PricingId",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StatisticsId",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "musical_key_id",
                schema: "leadservice",
                table: "leadsheets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "pk_leadsheets",
                schema: "leadservice",
                table: "leadsheets",
                column: "id");

            migrationBuilder.CreateTable(
                name: "genres",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    parent_genre_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_genres", x => x.id);
                    table.ForeignKey(
                        name: "FK_genres_genres_parent_genre_id",
                        column: x => x.parent_genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_copyrights",
                schema: "leadservice",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    copyright_notice = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    publisher = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    publication_year = table.Column<int>(type: "integer", nullable: true),
                    is_public_domain = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    copyright_holder = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    rights_info = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leadsheet_copyrights", x => x.id);
                    table.ForeignKey(
                        name: "fk_leadsheet_copyrights_leadsheet",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_files",
                schema: "leadservice",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    object_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    mime_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    is_current_version = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    upload_completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leadsheet_files", x => x.id);
                    table.ForeignKey(
                        name: "fk_leadsheet_files_leadsheet",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_pricing",
                schema: "leadservice",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    base_price = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "USD"),
                    discount_percentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    discount_start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    discount_end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    effective_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    effective_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leadsheet_pricing", x => x.id);
                    table.ForeignKey(
                        name: "fk_leadsheet_pricing_leadsheet",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_statistics",
                schema: "leadservice",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    download_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    view_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    purchase_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    favorite_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    average_rating = table.Column<decimal>(type: "numeric(3,2)", nullable: false),
                    rating_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    last_downloaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_viewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_purchased_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_rated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leadsheet_statistics", x => x.id);
                    table.ForeignKey(
                        name: "fk_leadsheet_statistics_leadsheet",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "musical_keys",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    key_letter = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sharps_flats = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_musical_keys", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    birth_year = table.Column<int>(type: "integer", nullable: true),
                    death_year = table.Column<int>(type: "integer", nullable: true),
                    nationality = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_people", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    usage_count = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tags", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_genres",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    genre_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leadsheet_genres", x => x.id);
                    table.ForeignKey(
                        name: "FK_leadsheet_genres_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_leadsheet_genres_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    contribution_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leadsheet_people", x => x.id);
                    table.ForeignKey(
                        name: "FK_leadsheet_people_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leadsheet_people_people_person_id",
                        column: x => x.person_id,
                        principalTable: "people",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "leadsheet_tags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tag_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    is_system_generated = table.Column<bool>(type: "boolean", nullable: false),
                    relevance = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leadsheet_tags", x => x.id);
                    table.ForeignKey(
                        name: "FK_leadsheet_tags_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leadsheet_tags_tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheets_created_by_published",
                schema: "leadservice",
                table: "leadsheets",
                columns: new[] { "created_by", "is_published" });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheets_musical_key_id",
                schema: "leadservice",
                table: "leadsheets",
                column: "musical_key_id");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheets_published_visibility",
                schema: "leadservice",
                table: "leadsheets",
                columns: new[] { "is_published", "visibility" });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheets_updated_at",
                schema: "leadservice",
                table: "leadsheets",
                column: "updated_at");

            migrationBuilder.CreateIndex(
                name: "ix_genres_active_display_order",
                table: "genres",
                columns: new[] { "is_active", "display_order" });

            migrationBuilder.CreateIndex(
                name: "ix_genres_name_unique",
                table: "genres",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_genres_parent_display_order",
                table: "genres",
                columns: new[] { "parent_genre_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "ix_genres_parent_genre_id",
                table: "genres",
                column: "parent_genre_id");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_copyrights_public_domain",
                schema: "leadservice",
                table: "leadsheet_copyrights",
                column: "is_public_domain");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_copyrights_publication_year",
                schema: "leadservice",
                table: "leadsheet_copyrights",
                column: "publication_year");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_copyrights_publisher",
                schema: "leadservice",
                table: "leadsheet_copyrights",
                column: "publisher");

            migrationBuilder.CreateIndex(
                name: "uq_leadsheet_copyrights_leadsheet_id",
                schema: "leadservice",
                table: "leadsheet_copyrights",
                column: "leadsheet_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_files_composite",
                schema: "leadservice",
                table: "leadsheet_files",
                columns: new[] { "leadsheet_id", "file_type", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_files_created_at",
                schema: "leadservice",
                table: "leadsheet_files",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_files_file_type",
                schema: "leadservice",
                table: "leadsheet_files",
                column: "file_type");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_files_is_active",
                schema: "leadservice",
                table: "leadsheet_files",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_files_is_current_version",
                schema: "leadservice",
                table: "leadsheet_files",
                column: "is_current_version");

            migrationBuilder.CreateIndex(
                name: "uq_leadsheet_files_file_id",
                schema: "leadservice",
                table: "leadsheet_files",
                column: "file_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_genres_display_order",
                table: "leadsheet_genres",
                columns: new[] { "leadsheet_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_genres_genre_id",
                table: "leadsheet_genres",
                column: "genre_id");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_genres_primary",
                table: "leadsheet_genres",
                columns: new[] { "leadsheet_id", "is_primary" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_genres_unique",
                table: "leadsheet_genres",
                columns: new[] { "leadsheet_id", "genre_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_people_person_role",
                table: "leadsheet_people",
                columns: new[] { "person_id", "role" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_people_role_primary",
                table: "leadsheet_people",
                columns: new[] { "leadsheet_id", "role", "is_primary" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_people_unique_role",
                table: "leadsheet_people",
                columns: new[] { "leadsheet_id", "person_id", "role" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_is_active",
                schema: "leadservice",
                table: "leadsheet_pricing",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_leadsheet_effective",
                schema: "leadservice",
                table: "leadsheet_pricing",
                columns: new[] { "leadsheet_id", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_leadsheet_id",
                schema: "leadservice",
                table: "leadsheet_pricing",
                column: "leadsheet_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_activity_composite",
                schema: "leadservice",
                table: "leadsheet_statistics",
                columns: new[] { "view_count", "download_count" });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_average_rating",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "average_rating");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_download_count",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "download_count");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_favorite_count",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "favorite_count");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_last_viewed_at",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "last_viewed_at");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_purchase_count",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "purchase_count");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_rating_composite",
                schema: "leadservice",
                table: "leadsheet_statistics",
                columns: new[] { "average_rating", "rating_count" });

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_updated_at",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "updated_at");

            migrationBuilder.CreateIndex(
                name: "idx_leadsheet_statistics_view_count",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "view_count");

            migrationBuilder.CreateIndex(
                name: "uq_leadsheet_statistics_leadsheet_id",
                schema: "leadservice",
                table: "leadsheet_statistics",
                column: "leadsheet_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_tags_created_at",
                table: "leadsheet_tags",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_tags_relevance",
                table: "leadsheet_tags",
                column: "relevance");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_tags_system_generated",
                table: "leadsheet_tags",
                column: "is_system_generated");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_tags_tag_id",
                table: "leadsheet_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_tags_unique",
                table: "leadsheet_tags",
                columns: new[] { "leadsheet_id", "tag_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_musical_keys_letter_mode_unique",
                table: "musical_keys",
                columns: new[] { "key_letter", "mode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_musical_keys_name_unique",
                table: "musical_keys",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_musical_keys_sharps_flats",
                table: "musical_keys",
                column: "sharps_flats");

            migrationBuilder.CreateIndex(
                name: "ix_people_birth_death_years",
                table: "people",
                columns: new[] { "birth_year", "death_year" });

            migrationBuilder.CreateIndex(
                name: "ix_people_name",
                table: "people",
                column: "name");

            migrationBuilder.CreateIndex(
                name: "ix_people_nationality",
                table: "people",
                column: "nationality");

            migrationBuilder.CreateIndex(
                name: "ix_tags_active_usage_count",
                table: "tags",
                columns: new[] { "is_active", "usage_count" });

            migrationBuilder.CreateIndex(
                name: "ix_tags_name_unique",
                table: "tags",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_leadsheets_musical_key",
                schema: "leadservice",
                table: "leadsheets",
                column: "musical_key_id",
                principalTable: "musical_keys",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_leadsheets_musical_key",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropTable(
                name: "leadsheet_copyrights",
                schema: "leadservice");

            migrationBuilder.DropTable(
                name: "leadsheet_files",
                schema: "leadservice");

            migrationBuilder.DropTable(
                name: "leadsheet_genres");

            migrationBuilder.DropTable(
                name: "leadsheet_people");

            migrationBuilder.DropTable(
                name: "leadsheet_pricing",
                schema: "leadservice");

            migrationBuilder.DropTable(
                name: "leadsheet_statistics",
                schema: "leadservice");

            migrationBuilder.DropTable(
                name: "leadsheet_tags");

            migrationBuilder.DropTable(
                name: "musical_keys");

            migrationBuilder.DropTable(
                name: "genres");

            migrationBuilder.DropTable(
                name: "people");

            migrationBuilder.DropTable(
                name: "tags");

            migrationBuilder.DropPrimaryKey(
                name: "pk_leadsheets",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "idx_leadsheets_created_by_published",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "idx_leadsheets_musical_key_id",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "idx_leadsheets_published_visibility",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropIndex(
                name: "idx_leadsheets_updated_at",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "CopyrightId",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "PricingId",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "StatisticsId",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.DropColumn(
                name: "musical_key_id",
                schema: "leadservice",
                table: "leadsheets");

            migrationBuilder.RenameTable(
                name: "leadsheets",
                schema: "leadservice",
                newName: "leadsheets");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_visibility",
                table: "leadsheets",
                newName: "IX_leadsheets_visibility");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_title",
                table: "leadsheets",
                newName: "IX_leadsheets_title");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_is_published",
                table: "leadsheets",
                newName: "IX_leadsheets_is_published");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_difficulty",
                table: "leadsheets",
                newName: "IX_leadsheets_difficulty");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_created_by",
                table: "leadsheets",
                newName: "IX_leadsheets_created_by");

            migrationBuilder.RenameIndex(
                name: "idx_leadsheets_created_at",
                table: "leadsheets",
                newName: "IX_leadsheets_created_at");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<string>(
                name: "arranger",
                table: "leadsheets",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "average_rating",
                table: "leadsheets",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0.0m);

            migrationBuilder.AddColumn<decimal>(
                name: "base_price",
                table: "leadsheets",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "category",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "composer",
                table: "leadsheets",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "copyright_notice",
                table: "leadsheets",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "leadsheets",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "discount_price",
                table: "leadsheets",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "discount_reason",
                table: "leadsheets",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "discount_valid_from",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "discount_valid_to",
                table: "leadsheets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "download_count",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "genre",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_public_domain",
                table: "leadsheets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "key_signature",
                table: "leadsheets",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "lyricist",
                table: "leadsheets",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "publication_year",
                table: "leadsheets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "publisher",
                table: "leadsheets",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "rating_count",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<List<string>>(
                name: "tags",
                table: "leadsheets",
                type: "jsonb",
                nullable: false);

            migrationBuilder.AddColumn<int>(
                name: "view_count",
                table: "leadsheets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_leadsheets",
                table: "leadsheets",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_category",
                table: "leadsheets",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_composer",
                table: "leadsheets",
                column: "composer");

            migrationBuilder.CreateIndex(
                name: "IX_leadsheets_genre",
                table: "leadsheets",
                column: "genre");
        }
    }
}
