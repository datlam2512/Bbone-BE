using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bbone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OperationalMetadataAndRefundEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PhoneVerified",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastReminderStartsAt",
                table: "Appointments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Introduction = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    ImagesJson = table.Column<string>(type: "character varying(15000)", maxLength: 15000, nullable: false),
                    AmenitiesJson = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    BookingPolicy = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    WorkingHours = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicProfiles_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_ProviderReference",
                table: "Refunds",
                column: "ProviderReference",
                unique: true,
                filter: "\"ProviderReference\" <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicProfiles_ClinicId",
                table: "ClinicProfiles",
                column: "ClinicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_ProviderReference",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "PhoneVerified",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastReminderStartsAt",
                table: "Appointments");
        }
    }
}
