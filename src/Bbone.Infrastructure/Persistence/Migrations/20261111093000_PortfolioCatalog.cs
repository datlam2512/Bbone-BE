using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bbone.Infrastructure.Persistence.Migrations;

[DbContext(typeof(BboneDbContext))]
[Migration("20261111093000_PortfolioCatalog")]
public sealed class PortfolioCatalog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>("ManagedProductId", "DirectoryProductSizes", nullable: true);
        migrationBuilder.AddColumn<Guid>("ManagedClinicId", "DirectoryClinics", nullable: true);

        migrationBuilder.Sql("""
            INSERT INTO "DirectoryProductSizes" ("ProductSlug", "Size", "Sku", "SourceUrl", "DisplayOrder")
            SELECT p."Slug", CASE WHEN p."Slug" = 'futuro-76577enr' THEN 'S' ELSE '' END,
                   upper(split_part(p."Slug", '-', 2)), p."SourceUrl", 1
            FROM "DirectoryProducts" p
            WHERE p."Slug" IN ('futuro-09039enr', 'futuro-46378enr', 'futuro-46820enr', 'futuro-76577enr')
                AND NOT EXISTS (SELECT 1 FROM "DirectoryProductSizes" s WHERE s."ProductSlug" = p."Slug");

            INSERT INTO "Products" ("Id","Sku","Name","Category","Brand","Description","ImageUrl","Price","OnHand","Reserved","Published","Active","Version","CreatedAt","UpdatedAt")
            SELECT gen_random_uuid(), 'CV-' || s."Sku",
                   p."Name" || CASE WHEN p."Slug" IN ('futuro-comfort-knee','futuro-comfort-ankle')
                                    THEN ' · Size ' || s."Size" ELSE '' END,
                   p."BodyArea", p."Brand", 'Sản phẩm và giá mô phỏng cho portfolio BBONE.',
                   '', CASE p."BodyArea" WHEN 'Lưng' THEN 690000 WHEN 'Đầu gối' THEN 390000 ELSE 290000 END,
                   30, 0, true, true, gen_random_uuid(), now(), now()
            FROM "DirectoryProductSizes" s JOIN "DirectoryProducts" p ON p."Slug" = s."ProductSlug"
            WHERE p."Slug" IN ('futuro-09039enr','futuro-46378enr','futuro-46820enr','futuro-76577enr','futuro-comfort-knee','futuro-comfort-ankle')
            ON CONFLICT ("Sku") DO NOTHING;

            UPDATE "DirectoryProductSizes" s SET "ManagedProductId" = p."Id"
            FROM "Products" p WHERE p."Sku" = 'CV-' || s."Sku";

            UPDATE "DirectoryClinics" SET "ManagedClinicId" = gen_random_uuid()
            WHERE "Slug" IN ('tam-anh-tphcm','vinmec-central-park','dai-hoc-y-duoc-tphcm','vinmec-grand-park',
                'vinmec-times-city','vinmec-smart-city','vinmec-ha-long','vinmec-hai-phong','vinmec-nha-trang','vinmec-da-nang');

            INSERT INTO "Clinics" ("Id","Name","Address","Phone","TimeZone","Latitude","Longitude","Active","Version","CreatedAt","UpdatedAt")
            SELECT "ManagedClinicId", "Name" || ' (Lịch mô phỏng)', "Address", '', 'Asia/Ho_Chi_Minh',
                   0, 0, true, gen_random_uuid(), now(), now()
            FROM "DirectoryClinics" WHERE "ManagedClinicId" IS NOT NULL;

            INSERT INTO "ClinicProfiles" ("Id","ClinicId","Introduction","ImagesJson","AmenitiesJson","BookingPolicy","WorkingHours","Version","CreatedAt","UpdatedAt")
            SELECT gen_random_uuid(), "ManagedClinicId", 'Cơ sở được giới thiệu trong bản portfolio BBONE.',
                   '[]','[]','Lịch mô phỏng. Lịch hẹn không được gửi đến bệnh viện.',
                   'Xem khung giờ mô phỏng khi đặt lịch.',gen_random_uuid(),now(),now()
            FROM "DirectoryClinics" WHERE "ManagedClinicId" IS NOT NULL;

            INSERT INTO "ClinicServices" ("Id","ClinicId","Name","Price","DurationMinutes","Active","Version","CreatedAt","UpdatedAt")
            SELECT gen_random_uuid(), "ManagedClinicId", 'Khám cơ xương khớp mô phỏng', 250000,
                   30, true, gen_random_uuid(), now(), now()
            FROM "DirectoryClinics" WHERE "ManagedClinicId" IS NOT NULL;

            INSERT INTO "Users" ("Id","Email","Name","Phone","PasswordHash","Role","Verified","Active","MfaEnabled","MfaSecret","FailedLogins","Version","CreatedAt","UpdatedAt","CanExport","PhoneVerified")
            SELECT gen_random_uuid(), 'portfolio-' || "Slug" || '@bbone.example', 'Bác sĩ mô phỏng', '', '', 'Doctor',
                   false, true, false, '', 0, gen_random_uuid(), now(), now(), false, false
            FROM "DirectoryClinics" WHERE "ManagedClinicId" IS NOT NULL
            ON CONFLICT ("Email") DO NOTHING;

            INSERT INTO "ClinicGrants" ("Id","ClinicId","UserId","Version","CreatedAt","UpdatedAt")
            SELECT gen_random_uuid(), d."ManagedClinicId", u."Id", gen_random_uuid(), now(), now()
            FROM "DirectoryClinics" d JOIN "Users" u ON u."Email" = 'portfolio-' || d."Slug" || '@bbone.example'
            WHERE d."ManagedClinicId" IS NOT NULL;

            INSERT INTO "Slots" ("Id","ClinicId","ServiceId","DoctorId","StartsAt","EndsAt","Capacity","Reserved","Active","Version","CreatedAt","UpdatedAt")
            SELECT gen_random_uuid(), d."ManagedClinicId", s."Id", g."UserId", slot.start_at,
                   slot.start_at + interval '30 minutes', 3, 0, true, gen_random_uuid(), now(), now()
            FROM "DirectoryClinics" d
            JOIN "ClinicServices" s ON s."ClinicId" = d."ManagedClinicId"
            JOIN "ClinicGrants" g ON g."ClinicId" = d."ManagedClinicId"
            CROSS JOIN generate_series(0, 27) AS days(day_number)
            CROSS JOIN (VALUES (8), (9), (10), (14), (15), (16)) AS hours(hour_number)
            CROSS JOIN LATERAL (
                SELECT ((now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date + days.day_number
                    + make_interval(hours => hours.hour_number)) AT TIME ZONE 'Asia/Ho_Chi_Minh' AS start_at
            ) slot
            WHERE slot.start_at > now();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "Products" SET "Published" = false
            WHERE "Id" IN (SELECT "ManagedProductId" FROM "DirectoryProductSizes");
            UPDATE "Clinics" SET "Active" = false
            WHERE "Id" IN (SELECT "ManagedClinicId" FROM "DirectoryClinics");
            """);
        migrationBuilder.DropColumn("ManagedProductId", "DirectoryProductSizes");
        migrationBuilder.DropColumn("ManagedClinicId", "DirectoryClinics");
    }
}
