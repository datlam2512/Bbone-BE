using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bbone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ManualBankReceiptAndRefundDestination : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Legacy Confirmed meant payment/COD accepted, not explicit seller acceptance.
            // Preserve any order with shipment history or a recorded seller confirmation.
            migrationBuilder.Sql("""
                UPDATE "Orders" o SET "Status" = 7, "Version" = gen_random_uuid(), "UpdatedAt" = now()
                WHERE o."Status" = 1
                  AND NOT EXISTS (SELECT 1 FROM "Shipments" s WHERE s."OrderId" = o."Id")
                  AND NOT EXISTS (SELECT 1 FROM "AuditEvents" a WHERE a."EntityId" = o."Id" AND a."Action" = 'SellerConfirmedOrder');
                """);

            migrationBuilder.AddColumn<string>(
                name: "DestinationEncrypted",
                table: "Refunds",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "DestinationSubmittedAt",
                table: "Refunds",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BankConfirmedBy",
                table: "Payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankEvidenceReference",
                table: "Payments",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_BankEvidenceReference",
                table: "Payments",
                column: "BankEvidenceReference",
                unique: true,
                filter: "\"BankEvidenceReference\" <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"Orders\" SET \"Status\" = 1 WHERE \"Status\" = 7;");

            migrationBuilder.DropIndex(
                name: "IX_Payments_BankEvidenceReference",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "DestinationEncrypted",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "DestinationSubmittedAt",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "BankConfirmedBy",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "BankEvidenceReference",
                table: "Payments");
        }
    }
}
