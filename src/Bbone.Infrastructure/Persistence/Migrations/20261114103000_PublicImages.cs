using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bbone.Infrastructure.Persistence.Migrations;

[DbContext(typeof(BboneDbContext))]
[Migration("20261114103000_PublicImages")]
public sealed class PublicImages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PublicImages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Bucket = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                ObjectPath = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                Url = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Width = table.Column<int>(type: "integer", nullable: false),
                Height = table.Column<int>(type: "integer", nullable: false),
                Size = table.Column<long>(type: "bigint", nullable: false),
                UploadedBy = table.Column<Guid>(type: "uuid", nullable: false),
                Archived = table.Column<bool>(type: "boolean", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_PublicImages", x => x.Id));

        migrationBuilder.CreateIndex(name: "IX_PublicImages_Archived_CreatedAt", table: "PublicImages", columns: new[] { "Archived", "CreatedAt" });
        migrationBuilder.CreateIndex(name: "IX_PublicImages_Bucket_ObjectPath", table: "PublicImages", columns: new[] { "Bucket", "ObjectPath" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "PublicImages");
}