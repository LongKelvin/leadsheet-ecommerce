using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OrderService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "order_events",
                columns: table => new
                {
                    event_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    aggregate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    event_data = table.Column<string>(type: "jsonb", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_events", x => x.event_id);
                });

            migrationBuilder.CreateTable(
                name: "order_read_models",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "USD"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    user_email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    user_full_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    is_anonymous_user = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    leadsheet_title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    leadsheet_composer = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    delivery_file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delivery_file_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    delivery_file_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    email_sent = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    email_sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    email_delivery_attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_read_models", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "idx_order_events_aggregate_id",
                table: "order_events",
                column: "aggregate_id");

            migrationBuilder.CreateIndex(
                name: "idx_order_events_created_at",
                table: "order_events",
                column: "created_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "idx_order_events_event_type",
                table: "order_events",
                column: "event_type");

            migrationBuilder.CreateIndex(
                name: "uq_order_events_aggregate_version",
                table: "order_events",
                columns: new[] { "aggregate_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_created_at",
                table: "order_read_models",
                column: "created_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_email_sent",
                table: "order_read_models",
                column: "email_sent",
                filter: "email_sent = false AND status = 'Completed'");

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_leadsheet_id",
                table: "order_read_models",
                column: "leadsheet_id");

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_status",
                table: "order_read_models",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_user_email",
                table: "order_read_models",
                column: "user_email");

            migrationBuilder.CreateIndex(
                name: "idx_order_read_models_user_id",
                table: "order_read_models",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_events");

            migrationBuilder.DropTable(
                name: "order_read_models");
        }
    }
}
