using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bbone.Infrastructure.Persistence.Migrations;

[DbContext(typeof(BboneDbContext))]
[Migration("20261111152000_OptionalClinicCoordinates")]
public sealed class OptionalClinicCoordinates : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Longitude", table: "Clinics", type: "double precision",
            nullable: true, oldClrType: typeof(double), oldType: "double precision");
        migrationBuilder.AlterColumn<double>(
            name: "Latitude", table: "Clinics", type: "double precision",
            nullable: true, oldClrType: typeof(double), oldType: "double precision");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<double>(
            name: "Longitude", table: "Clinics", type: "double precision",
            nullable: false, defaultValue: 0d, oldClrType: typeof(double?), oldType: "double precision", oldNullable: true);
        migrationBuilder.AlterColumn<double>(
            name: "Latitude", table: "Clinics", type: "double precision",
            nullable: false, defaultValue: 0d, oldClrType: typeof(double?), oldType: "double precision", oldNullable: true);
    }
}
