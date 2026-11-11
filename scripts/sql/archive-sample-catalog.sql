-- Local fixture cleanup. Keep IDs and transaction snapshots for existing records.
BEGIN;
DO $cleanup$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key" = 'LocalUiDemoSeed:2026-11:v1') THEN
        RAISE EXCEPTION 'Local fixture marker required';
    END IF;
    IF EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key" = 'LocalSampleCatalogArchived:v1') THEN
        RETURN;
    END IF;

    UPDATE "Products"
    SET "Published" = false, "Name" = regexp_replace("Name", '^DEMO • ', ''),
        "Description" = 'Sản phẩm lưu trữ nội bộ.', "Version" = gen_random_uuid(), "UpdatedAt" = now()
    WHERE "Sku" IN ('DEMO-JOINT-PLUS', 'DEMO-CALCIUM-D3', 'DEMO-COLLAGEN-II', 'DEMO-VITAMIN-D',
        'DEMO-OMEGA', 'DEMO-SUPPORT-KNEE', 'DEMO-SUPPORT-WRIST', 'DEMO-EXERCISE-BAND',
        'DEMO-PILLOW', 'DEMO-OUT-OF-STOCK', 'DEMO-DRAFT', 'DEMO-INACTIVE');

    UPDATE "ClinicServices" s
    SET "Name" = regexp_replace(s."Name", ' DEMO$', ''), "Version" = gen_random_uuid(), "UpdatedAt" = now()
    FROM "Clinics" c
    WHERE c."Id" = s."ClinicId"
        AND c."Name" IN ('BBONE DEMO — Quận 1', 'BBONE— Phú Nhuận', 'BBONE DEMO — Thủ Đức')
        AND s."Name" ~ ' DEMO$';

    UPDATE "Clinics"
    SET "Active" = false,
        "Name" = replace("Name", 'BBONE DEMO — ', 'BBONE — '),
        "Version" = gen_random_uuid(), "UpdatedAt" = now()
    WHERE "Name" IN ('BBONE DEMO — Quận 1', 'BBONE— Phú Nhuận', 'BBONE DEMO — Thủ Đức');

    UPDATE "Users"
    SET "Name" = replace("Name", ' Demo', ''), "Version" = gen_random_uuid(), "UpdatedAt" = now()
    WHERE "Email" LIKE '%@bbone.example' AND "Name" LIKE '% Demo%';

    INSERT INTO "BusinessSettings" ("Id","Version","CreatedAt","UpdatedAt","Key","Value","Reason")
    VALUES (gen_random_uuid(),gen_random_uuid(),now(),now(),'LocalSampleCatalogArchived:v1','true','Archive sample catalogue');
END $cleanup$;
COMMIT;
