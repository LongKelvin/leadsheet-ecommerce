using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCurrencyAndPricingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_leadsheet_pricing_leadsheet_effective",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropColumn(
                name: "currency",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.AlterColumn<DateTime>(
                name: "effective_from",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "discount_percentage",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "discount_amount",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "base_price",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)");

            migrationBuilder.AddColumn<Guid>(
                name: "currency_id",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "currencies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    symbol = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    decimal_places = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_currencies", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_base_price",
                schema: "leadservice",
                table: "leadsheet_pricing",
                column: "base_price");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_currency_id",
                schema: "leadservice",
                table: "leadsheet_pricing",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_discount_period",
                schema: "leadservice",
                table: "leadsheet_pricing",
                columns: new[] { "discount_start_date", "discount_end_date" });

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_effective_period",
                schema: "leadservice",
                table: "leadsheet_pricing",
                columns: new[] { "effective_from", "effective_until", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_currencies_code",
                table: "currencies",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_currencies_is_active",
                table: "currencies",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_currencies_name",
                table: "currencies",
                column: "name");

            migrationBuilder.AddForeignKey(
                name: "fk_leadsheet_pricing_currency",
                schema: "leadservice",
                table: "leadsheet_pricing",
                column: "currency_id",
                principalTable: "currencies",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_leadsheet_pricing_currency",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropTable(
                name: "currencies");

            migrationBuilder.DropIndex(
                name: "ix_leadsheet_pricing_base_price",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropIndex(
                name: "ix_leadsheet_pricing_currency_id",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropIndex(
                name: "ix_leadsheet_pricing_discount_period",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropIndex(
                name: "ix_leadsheet_pricing_effective_period",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropColumn(
                name: "currency_id",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.DropColumn(
                name: "updated_at",
                schema: "leadservice",
                table: "leadsheet_pricing");

            migrationBuilder.AlterColumn<DateTime>(
                name: "effective_from",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "NOW()");

            migrationBuilder.AlterColumn<decimal>(
                name: "discount_percentage",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldDefaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "discount_amount",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(10,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldDefaultValue: 0m);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "NOW()");

            migrationBuilder.AlterColumn<decimal>(
                name: "base_price",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "numeric(10,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AddColumn<string>(
                name: "currency",
                schema: "leadservice",
                table: "leadsheet_pricing",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "USD");

            migrationBuilder.CreateIndex(
                name: "ix_leadsheet_pricing_leadsheet_effective",
                schema: "leadservice",
                table: "leadsheet_pricing",
                columns: new[] { "leadsheet_id", "effective_from" });
        }
    }
}
