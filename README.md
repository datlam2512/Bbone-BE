# BBONE Backend

Backend C# cho SRS BBONE 2.0 v1.1, gồm API khách hàng, phòng khám và quản trị giao hàng. Đây là mã triển khai local có kiểm thử; không được hiểu là đã triển khai production hoặc đã hoàn thành mọi quyết định nghiệp vụ còn TBD trong SRS.

## Stack và cấu trúc

- .NET 10 và ASP.NET Core Minimal APIs; Swagger UI và OpenAPI JSON ở môi trường Development/Testing.
- Domain: thực thể, bất biến và state machine. Application: use case, hợp đồng, validation và giao dịch nghiệp vụ. Infrastructure: EF Core, PostgreSQL/SQLite, JWT, mật khẩu, TOTP, Data Protection, SMTP và background jobs. API: route, authentication, policy, rate limit, webhook HMAC và Problem Details.
- `IBboneDb` dùng EF Core để giữ LINQ, transaction và concurrency rõ ràng; không thêm generic repository hoặc microservice khi chưa có nhu cầu tách triển khai.
- Tiền là số nguyên VND. Thời điểm API gửi theo UTC với hậu tố Z. Entity có `version` UUID để kiểm soát ghi đồng thời.

## Chạy local trong VS Code

Yêu cầu SDK được ghim trong `global.json`, PostgreSQL đang chạy và quyền tải NuGet. Chạy `.\dev.cmd` trong terminal hoặc nhấp đúp `dev.cmd` ở thư mục gốc. File này gọi PowerShell trực tiếp, tránh mở `.ps1` bằng Notepad. Nếu cần tạo admin và dữ liệu demo lần đầu, dùng:

```powershell
.\dev.cmd -AdminEmail 'YOUR_EMAIL' -SeedDemo
```

Script hỏi mật khẩu quản trị ban đầu, tối thiểu 16 ký tự, không ghi mật khẩu vào file. Chỉ tạo tài khoản bootstrap khi database hoàn toàn chưa có user; không tạo mật khẩu mặc định. `-SeedDemo` tùy chọn tạo catalog, cơ sở, slot và các tài khoản `customer@bbone.example`, `doctor@bbone.example`, `receptionist@bbone.example`, `clinicmanager@bbone.example`, `commerce@bbone.example`, `finance@bbone.example`, `editor@bbone.example`, `reviewer@bbone.example`; tất cả dùng mật khẩu bạn nhập cho lần seed demo. Chỉ seed khi chưa có cơ sở, chỉ Development, không tạo dữ liệu y khoa hoặc chuyển tiền thật. Bỏ cờ này để database nghiệp vụ trống. Local dùng PostgreSQL và tắt yêu cầu MFA nội bộ để thiết lập lần đầu. Với database có user, dùng quản trị hiện có; không tự reset tài khoản.

- API: `http://localhost:5080/api/v1`.
- VietQR demo: checkout với `method: "VietQR"`, tạo payment, lấy `checkoutUrl` bằng bearer token để xem QR rồi POST `{"success":true}` hoặc `{"success":false}` đến `/simulation/payments/{paymentId}/settle`. Ví dụ đầy đủ ở `Bbone.http`.
- Health: `/health/live`, `/health/ready`.
- Swagger UI: `http://localhost:5080/swagger`. Asset được phục vụ từ package trong ứng dụng, không lấy Swagger UI từ CDN.
- OpenAPI JSON: `/openapi/v1.json`. Cả UI và JSON chỉ mở ở Development/Testing.
- Thử API có đăng nhập: gọi `/auth/login`, lấy `accessToken`, bấm Authorize và dán token (không thêm tiền tố Bearer). Trường `Idempotency-Key` hiện ở các thao tác cần chống lặp.
- Có thể dùng VS Code REST Client với `src/Bbone.Api/Bbone.http` hoặc import OpenAPI vào Postman.
- SQLite development dùng `EnsureCreated`; khi model thay đổi, giữ dữ liệu thật bằng migration có kế hoạch, không xóa database một cách tùy tiện.

## Người mới vào dự án

Đọc [hướng dẫn phát triển](docs/DEVELOPER-GUIDE.md) để hiểu luồng request, vai trò bốn tầng, cách tìm file theo nghiệp vụ và quy tắc thêm chức năng. `Program.cs` chỉ còn trình tự khởi động; `Hosting` giữ cấu hình, `Routing` chia API theo module, service/contract/query và cấu hình EF có file riêng.

## Quy tắc gọi API

1. Đăng nhập lấy access token và refresh token; gửi `Authorization: Bearer ...`.
2. Lấy bản hiện tại trước cập nhật; gửi `version` tương ứng. Xung đột trả 409, không tự ghi đè.
3. Tạo lịch, giữ chỗ, đơn, payment, refund, gộp giỏ và các thao tác giao hàng quan trọng yêu cầu `Idempotency-Key` duy nhất. Retry cùng thao tác dùng lại key và payload; key cũ với payload mới bị từ chối.
4. Trước xác nhận lịch gửi `acceptedPrice`; trước checkout gửi `acceptedTotal` từ báo giá. Server tính lại tất cả giá, không tin tổng client.
5. Enum gửi dạng chuỗi đúng tên (ví dụ `OutForDelivery`); ID dạng UUID; phân trang `page` và `size` (tối đa 100).
6. Lỗi dùng Problem Details với `code` và `correlationId`. Không đưa dữ liệu sức khỏe hoặc secret vào query/log.

## Nghiệp vụ đã triển khai

Tài khoản email, xác minh và reset qua token băm + outbox mã hóa, khóa thử sai, refresh rotation, thu hồi phiên, TOTP; hồ sơ, địa chỉ, đồng ý, yêu cầu dữ liệu, yêu thích, review kiểm duyệt, inbox; cơ sở, dịch vụ, slot, giữ chỗ và lịch khám; sản phẩm, tồn, coupon, giỏ/gộp giỏ, quote, đơn/COD, payment/refund state và callback; vận đơn, timeline, giao thất bại/giao lại/hoàn kho, kiểm hàng, callback và giải quyết sự kiện xung đột; bài viết có duyệt, bộ quy tắc sàng lọc có test case và duyệt độc lập; encounter và hồ sơ nháp/chốt/phụ lục; dashboard, audit, hàng đợi và retry vận hành.

Đọc `docs/SRS-COVERAGE.md` để biết từng yêu cầu đã làm đến đâu. Những phần chưa hoàn tất được ghi rõ, không được tính là đã nghiệm thu chỉ vì có endpoint.

## PostgreSQL và migration

`compose.yaml` khởi chạy database qua `docker compose up -d database`. Đặt bí mật riêng trong `.env` dựa trên `.env.example`; ví dụ không dùng cho production. Docker Desktop phải hoạt động. `docker compose --profile api up --build` là cấu hình demo Development có migration job và VietQR mô phỏng; không dùng compose demo làm production.

```powershell
dotnet tool restore
$env:ConnectionStrings__Database = 'Host=localhost;Port=5433;Database=bbone;Username=bbone;Password=YOUR_SECRET'
dotnet ef database update --project src/Bbone.Infrastructure --startup-project src/Bbone.Api
```

Migration PostgreSQL được quản lý trong source. API production không tự migrate hoặc seed dữ liệu. Chạy migration bằng job có quyền DDL; tài khoản API chỉ nên có quyền DML cần thiết. `DesignTimeFactory` luôn dùng PostgreSQL; SQLite chỉ dành local và test.

## Cấu hình tích hợp

- SMTP: `Smtp__Enabled=true`, `Smtp__Host`, `Smtp__Port=587`, `Smtp__Username`, `Smtp__Password`, `Smtp__From`, `Smtp__ClientBaseUrl=https://...`. Dùng STARTTLS; frontend xử lý các đường `/verify-email` và `/reset-password`. Chưa có credentials thì job chờ/retry, không tuyên bố đã gửi email. Inbox thông báo giao dịch hoạt động độc lập.
- VietQR mô phỏng đã được chọn: Development dùng `Payments:Mode=VietQrSimulation`. QR tạo offline chỉ chứa payload mô phỏng, không có tài khoản ngân hàng; `/api/v1/simulation/payments/{id}/settle` giả lập kết quả cho chính chủ đơn. QR không phải mã VietQR chuyển tiền thật. Production từ chối chế độ này. Thanh toán/hoàn tiền thật: adapter `IExternalPayments` mặc định đóng ở production. Cần chọn provider D05, triển khai create/query/refund với idempotency và đối soát. Không nhận tiền thật khi chưa có adapter được kiểm thử. COD được xử lý có chứng từ riêng.
- Webhook: bí mật riêng `Webhooks__Payments__Secret` và `Webhooks__Carrier__Secret` tối thiểu 32 byte. Đây là hợp đồng adapter nội bộ, không khẳng định tương thích trực tiếp VNPay/MoMo/GHN. Chữ ký hex HMAC-SHA256 trên `timestamp + "\n" + rawBody`; headers `X-Webhook-Timestamp` (Unix giây) và `X-Webhook-Signature`; cửa sổ 5 phút, `eventId` bất biến chống lặp. Cần adapter ánh xạ vendor đã duyệt trước kết nối thật.
- Sàng lọc và kê đơn mặc định tắt. Không có dữ liệu bệnh hoặc phác đồ demo giả làm chuyên môn. Chỉ bật sàng lọc sau phê duyệt nội dung/rule; kê đơn chưa đủ hợp đồng nghiệp vụ để bật production.

## Kiểm thử

```powershell
./scripts/check.ps1
./scripts/check.ps1 -PostgresConnection 'Host=localhost;Port=5433;Database=postgres;Username=bbone;Password=YOUR_SECRET'
```

Test PostgreSQL áp dụng migration thật, tạo và xóa database riêng tên `bbone_test_<uuid>`; user test cần quyền tạo database và chỉ dùng server test. Không trỏ suite vào server production. CI chạy cả SQLite và PostgreSQL. Các tình huống gồm tranh tồn/slot, idempotency, quyền sở hữu, thu hồi JWT, callback ký/trùng, tiền đến muộn, giới hạn hoàn, giao hàng/COD và version cũ. Không có test gửi email hoặc thu tiền thật.

## Trước production

Đọc `docs/OPERATIONS.md` và coverage. Chốt D01–D11, hoàn thiện các phần partial, kiểm security và tải, cấu hình backup/restore và đối soát thực tế. Chỉ số hiệu năng/SLA trong SRS là mục tiêu, chưa được chứng minh bằng build/test nghiệp vụ này.

Local PostgreSQL: xem docs/POSTGRESQL-LOCAL.md. scripts/dev.ps1 tự áp dụng migration trước khi chạy API.


## Mở rộng SRS

Phạm vi, cấu hình tích hợp và các điều kiện chưa nghiệm thu: [SRS-IMPLEMENTATION-STATUS](docs/SRS-IMPLEMENTATION-STATUS.md). Backup local bằng .\backup.cmd. Có 58 bảng và 6 migration; không tự tạo tài khoản/mật khẩu mặc định.

