using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bbone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PrivateEvidenceAndFinancialDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SucceededAt",
                table: "Refunds",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAt",
                table: "Payments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            // Existing rows predate dedicated event timestamps; preserve their last known event time.
            migrationBuilder.Sql("UPDATE \"Payments\" SET \"PaidAt\" = \"UpdatedAt\" WHERE \"Status\" IN (2,5,6) AND \"PaidAt\" IS NULL;");
            migrationBuilder.Sql("UPDATE \"Refunds\" SET \"SucceededAt\" = \"UpdatedAt\" WHERE \"Status\" = 3 AND \"SucceededAt\" IS NULL;");
            migrationBuilder.Sql("UPDATE \"Orders\" SET \"CompletedAt\" = \"UpdatedAt\" WHERE \"Status\" = 5 AND \"CompletedAt\" IS NULL;");
            migrationBuilder.CreateTable(
                name: "PrivateAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetKind = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Length = table.Column<int>(type: "integer", nullable: false),
                    ScannedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivateAttachments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrivateAttachments_StorageKey",
                table: "PrivateAttachments",
                column: "StorageKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrivateAttachments");

            migrationBuilder.DropColumn(
                name: "SucceededAt",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "PaidAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Orders");
        }
    }
}

