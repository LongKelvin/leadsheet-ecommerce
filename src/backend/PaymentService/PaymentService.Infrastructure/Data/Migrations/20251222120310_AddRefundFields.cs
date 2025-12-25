using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentService.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RefundedAt",
                table: "payments",
                newName: "refunded_at");

            migrationBuilder.RenameColumn(
                name: "RefundReason",
                table: "payments",
                newName: "refund_reason");

            migrationBuilder.RenameColumn(
                name: "ProviderRefundId",
                table: "payments",
                newName: "provider_refund_id");

            migrationBuilder.AlterColumn<string>(
                name: "refund_reason",
                table: "payments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "provider_refund_id",
                table: "payments",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_provider_refund_id",
                table: "payments",
                column: "provider_refund_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_provider_refund_id",
                table: "payments");

            migrationBuilder.RenameColumn(
                name: "refunded_at",
                table: "payments",
                newName: "RefundedAt");

            migrationBuilder.RenameColumn(
                name: "refund_reason",
                table: "payments",
                newName: "RefundReason");

            migrationBuilder.RenameColumn(
                name: "provider_refund_id",
                table: "payments",
                newName: "ProviderRefundId");

            migrationBuilder.AlterColumn<string>(
                name: "RefundReason",
                table: "payments",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderRefundId",
                table: "payments",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldNullable: true);
        }
    }
}
