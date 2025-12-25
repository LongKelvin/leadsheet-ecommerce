using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileDeliveryService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "file_deliveries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lead_sheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    buyer_email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    token = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    downloaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    download_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    lead_sheet_title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    storage_object_key = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_file_deliveries", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_file_deliveries_order_id",
                table: "file_deliveries",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_deliveries_order_token",
                table: "file_deliveries",
                columns: new[] { "order_id", "token" });

            migrationBuilder.CreateIndex(
                name: "ix_file_deliveries_token",
                table: "file_deliveries",
                column: "token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_file_deliveries_user_id",
                table: "file_deliveries",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "file_deliveries");
        }
    }
}
