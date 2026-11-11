-- Local PostgreSQL fixture. Rerun to extend the next 28 days without changing existing slots.
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '5s';

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key" = 'LocalUiDemoSeed:2026-11:v1') THEN
        RAISE EXCEPTION 'Local demo fixture marker required';
    END IF;
END $$;

LOCK TABLE "ClinicClosures", "Slots" IN SHARE ROW EXCLUSIVE MODE;

WITH demo_doctors(clinic_name, email) AS (
    VALUES ('BBONE DEMO — Quận 1', 'doctor@bbone.example'),
           ('BBONE— Phú Nhuận', 'doctor2@bbone.example'),
           ('BBONE DEMO — Thủ Đức', 'doctor3@bbone.example')
), services AS (
    SELECT c."Id" AS clinic_id, s."Id" AS service_id, u."Id" AS doctor_id,
           row_number() OVER (PARTITION BY c."Id" ORDER BY s."Name", s."Id") - 1 AS service_index,
           count(*) OVER (PARTITION BY c."Id") AS service_count
    FROM demo_doctors d
    JOIN "Clinics" c ON c."Name" = d.clinic_name AND c."Active"
    JOIN "Users" u ON u."Email" = d.email AND u."Role" = 'Doctor' AND u."Active"
    JOIN "ClinicGrants" g ON g."ClinicId" = c."Id" AND g."UserId" = u."Id"
    JOIN "ClinicServices" s ON s."ClinicId" = c."Id" AND s."Active"
        AND s."Name" IN ('Khám tổng quát DEMO', 'Tư vấn phục hồi DEMO', 'Tái khám DEMO')
        AND s."DurationMinutes" = 30
), candidates AS (
    SELECT clinic_id, service_id, doctor_id,
           ((now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date + day_number
              + make_interval(mins => minute_of_day)) AT TIME ZONE 'Asia/Ho_Chi_Minh' AS starts_at,
           1 + ((slot_number / service_count + day_number) % 3)::int AS capacity
    FROM services
    CROSS JOIN generate_series(0, 27) AS days(day_number)
    CROSS JOIN (
        SELECT minute_of_day, (row_number() OVER (ORDER BY minute_of_day) - 1)::int AS slot_number
        FROM unnest(ARRAY[480,510,540,570,600,630,660,690,780,810,840,870,900,930,960,990]) AS hours(minute_of_day)
    ) AS times
    WHERE (slot_number + day_number) % service_count = service_index
), windows AS (
    SELECT *, starts_at + interval '30 minutes' AS ends_at FROM candidates WHERE starts_at > now()
)
INSERT INTO "Slots" ("Id", "ClinicId", "ServiceId", "DoctorId", "StartsAt", "EndsAt", "Capacity", "Reserved", "Active", "Version", "CreatedAt", "UpdatedAt")
SELECT gen_random_uuid(), clinic_id, service_id, doctor_id, starts_at, ends_at, capacity, 0, true, gen_random_uuid(), now(), now()
FROM windows w
WHERE NOT EXISTS (
    SELECT 1 FROM "Slots" s
    WHERE s."DoctorId" = w.doctor_id AND s."StartsAt" < w.ends_at AND s."EndsAt" > w.starts_at
) AND NOT EXISTS (
    SELECT 1 FROM "ClinicClosures" c
    WHERE c."ClinicId" = w.clinic_id AND c."StartsAt" < w.ends_at AND c."EndsAt" > w.starts_at
);
COMMIT;
