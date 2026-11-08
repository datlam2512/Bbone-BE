using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bbone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccessAuditSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AfterJson",
                table: "AuditEvents",
                type: "character varying(30000)",
                maxLength: 30000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BeforeJson",
                table: "AuditEvents",
                type: "character varying(30000)",
                maxLength: 30000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AfterJson",
                table: "AuditEvents");

            migrationBuilder.DropColumn(
                name: "BeforeJson",
                table: "AuditEvents");
        }
    }
}
