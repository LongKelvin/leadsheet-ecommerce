using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeadService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdvancedPricingFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bulk_pricing_tiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency_id = table.Column<Guid>(type: "uuid", nullable: false),
                    min_quantity = table.Column<int>(type: "integer", nullable: false),
                    max_quantity = table.Column<int>(type: "integer", nullable: true),
                    discount_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    fixed_discount_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    tier_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    priority = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeadSheetId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId1 = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bulk_pricing_tiers", x => x.id);
                    table.CheckConstraint("CK_bulk_pricing_tiers_discount_valid", "(discount_percentage IS NOT NULL AND discount_percentage > 0 AND discount_percentage <= 100) OR (fixed_discount_amount IS NOT NULL AND fixed_discount_amount > 0)");
                    table.CheckConstraint("CK_bulk_pricing_tiers_max_quantity_greater_than_min", "max_quantity IS NULL OR max_quantity >= min_quantity");
                    table.CheckConstraint("CK_bulk_pricing_tiers_min_quantity_positive", "min_quantity > 0");
                    table.CheckConstraint("CK_bulk_pricing_tiers_single_discount_type", "(discount_percentage IS NOT NULL AND fixed_discount_amount IS NULL) OR (discount_percentage IS NULL AND fixed_discount_amount IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_bulk_pricing_tiers_currencies_CurrencyId1",
                        column: x => x.CurrencyId1,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bulk_pricing_tiers_currencies_currency_id",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulk_pricing_tiers_leadsheets_LeadSheetId1",
                        column: x => x.LeadSheetId1,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bulk_pricing_tiers_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "price_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency_id = table.Column<Guid>(type: "uuid", nullable: false),
                    old_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    new_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    change_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    change_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    effective_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    effective_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    metadata = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    LeadSheetId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId1 = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_price_history_currencies_CurrencyId1",
                        column: x => x.CurrencyId1,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_price_history_currencies_currency_id",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_price_history_leadsheets_LeadSheetId1",
                        column: x => x.LeadSheetId1,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_price_history_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "promotional_pricing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    leadsheet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PromotionalPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    discount_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    max_uses = table.Column<int>(type: "integer", nullable: true),
                    current_uses = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    target_audience = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeadSheetId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId1 = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotional_pricing", x => x.id);
                    table.ForeignKey(
                        name: "FK_promotional_pricing_currencies_CurrencyId1",
                        column: x => x.CurrencyId1,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_promotional_pricing_currencies_currency_id",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_promotional_pricing_leadsheets_LeadSheetId1",
                        column: x => x.LeadSheetId1,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_promotional_pricing_leadsheets_leadsheet_id",
                        column: x => x.leadsheet_id,
                        principalSchema: "leadservice",
                        principalTable: "leadsheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_created_at",
                table: "bulk_pricing_tiers",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_created_by",
                table: "bulk_pricing_tiers",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_currency_id",
                table: "bulk_pricing_tiers",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_is_active",
                table: "bulk_pricing_tiers",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_leadsheet_currency",
                table: "bulk_pricing_tiers",
                columns: new[] { "leadsheet_id", "currency_id" });

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_leadsheet_id",
                table: "bulk_pricing_tiers",
                column: "leadsheet_id");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_lookup",
                table: "bulk_pricing_tiers",
                columns: new[] { "leadsheet_id", "currency_id", "min_quantity", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_max_quantity",
                table: "bulk_pricing_tiers",
                column: "max_quantity");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_min_quantity",
                table: "bulk_pricing_tiers",
                column: "min_quantity");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_priority",
                table: "bulk_pricing_tiers",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_quantity_range",
                table: "bulk_pricing_tiers",
                columns: new[] { "min_quantity", "max_quantity" });

            migrationBuilder.CreateIndex(
                name: "idx_bulk_pricing_tiers_tier_name",
                table: "bulk_pricing_tiers",
                column: "tier_name");

            migrationBuilder.CreateIndex(
                name: "IX_bulk_pricing_tiers_CurrencyId1",
                table: "bulk_pricing_tiers",
                column: "CurrencyId1");

            migrationBuilder.CreateIndex(
                name: "IX_bulk_pricing_tiers_LeadSheetId1",
                table: "bulk_pricing_tiers",
                column: "LeadSheetId1");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_change_type",
                table: "price_history",
                column: "change_type");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_changed_at",
                table: "price_history",
                column: "changed_at");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_changed_by",
                table: "price_history",
                column: "changed_by");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_currency_id",
                table: "price_history",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_effective_from",
                table: "price_history",
                column: "effective_from");

            migrationBuilder.CreateIndex(
                name: "idx_price_history_leadsheet_currency",
                table: "price_history",
                columns: new[] { "leadsheet_id", "currency_id" });

            migrationBuilder.CreateIndex(
                name: "idx_price_history_leadsheet_id",
                table: "price_history",
                column: "leadsheet_id");

            migrationBuilder.CreateIndex(
                name: "IX_price_history_CurrencyId1",
                table: "price_history",
                column: "CurrencyId1");

            migrationBuilder.CreateIndex(
                name: "IX_price_history_LeadSheetId1",
                table: "price_history",
                column: "LeadSheetId1");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_campaign_name",
                table: "promotional_pricing",
                column: "campaign_name");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_created_at",
                table: "promotional_pricing",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_created_by",
                table: "promotional_pricing",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_currency_id",
                table: "promotional_pricing",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_end_date",
                table: "promotional_pricing",
                column: "end_date");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_is_active",
                table: "promotional_pricing",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_leadsheet_currency",
                table: "promotional_pricing",
                columns: new[] { "leadsheet_id", "currency_id" });

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_leadsheet_id",
                table: "promotional_pricing",
                column: "leadsheet_id");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_start_date",
                table: "promotional_pricing",
                column: "start_date");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_target_audience",
                table: "promotional_pricing",
                column: "target_audience");

            migrationBuilder.CreateIndex(
                name: "idx_promotional_pricing_validity_period",
                table: "promotional_pricing",
                columns: new[] { "start_date", "end_date" });

            migrationBuilder.CreateIndex(
                name: "IX_promotional_pricing_CurrencyId1",
                table: "promotional_pricing",
                column: "CurrencyId1");

            migrationBuilder.CreateIndex(
                name: "IX_promotional_pricing_LeadSheetId1",
                table: "promotional_pricing",
                column: "LeadSheetId1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bulk_pricing_tiers");

            migrationBuilder.DropTable(
                name: "price_history");

            migrationBuilder.DropTable(
                name: "promotional_pricing");
        }
    }
}
