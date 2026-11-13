# BBONE Backend

REST API cho nền tảng BBONE 2.0, xây dựng bằng ASP.NET Core Minimal APIs và .NET 10. Backend phục vụ website React, luồng khách hàng, phòng khám, workspace nhân viên và quản trị. Repository này thuộc dự án portfolio; các tích hợp thanh toán/giao hàng mô phỏng không chuyển tiền hoặc tạo vận đơn thật.

> Production readiness chưa được nghiệm thu. Xem [trạng thái triển khai SRS](docs/SRS-IMPLEMENTATION-STATUS.md) và [coverage](docs/SRS-COVERAGE.md) trước khi bật nghiệp vụ thật.

## Stack và cấu trúc

- .NET 10 và ASP.NET Core Minimal APIs; Swagger UI và OpenAPI JSON ở môi trường Development/Testing.
- Domain: thực thể, bất biến và state machine. Application: use case, hợp đồng, validation và giao dịch nghiệp vụ. Infrastructure: EF Core, PostgreSQL/SQLite, JWT, mật khẩu, TOTP, Data Protection, SMTP và background jobs. API: route, authentication, policy, rate limit, webhook HMAC và Problem Details.
- `IBboneDb` dùng EF Core để giữ LINQ, transaction và concurrency rõ ràng; không thêm generic repository hoặc microservice khi chưa có nhu cầu tách triển khai.
- Tiền là số nguyên VND. Thời điểm API gửi theo UTC với hậu tố Z. Entity có `version` UUID để kiểm soát ghi đồng thời.

## Chạy local trong VS Code

Trước lần chạy đầu, tạo `src/Bbone.Api/appsettings.Local.json` từ `src/Bbone.Api/appsettings.Local.example.json` và đặt connection string PostgreSQL local. File local được Git bỏ qua. Có thể chạy PostgreSQL đi kèm repository bằng cách copy `.env.example` thành `.env`, thay hai secret mẫu bằng secret ngẫu nhiên, rồi chạy `docker compose up -d database`. Compose mở database tại `localhost:5433`; cấu hình appsettings cần dùng đúng cổng này. Sau đó chạy `dev.cmd` ở thư mục gốc để áp dụng migration và khởi động API.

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

### Tài khoản phát triển

Trên database Development mới, chạy `.\dev.cmd -AdminEmail 'admin@bbone.local' -SeedDemo` và nhập mật khẩu tối thiểu 16 ký tự tại prompt. Admin dùng email đã truyền vào; các role demo `customer@bbone.example`, `doctor@bbone.example`, `receptionist@bbone.example`, `clinicmanager@bbone.example`, `commerce@bbone.example`, `finance@bbone.example`, `editor@bbone.example` và `reviewer@bbone.example` dùng cùng mật khẩu đã nhập. Không có mật khẩu cố định trong repository. Seed chỉ thêm tài khoản demo khi chưa có cơ sở; không dùng các account này ở production. Xem [hướng dẫn sử dụng frontend](../Bbone-FE/docs/USER-GUIDE.md) để biết từng role dùng vào luồng nào.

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

`compose.yaml` khởi chạy database qua `docker compose up -d database`. Đặt bí mật riêng trong `.env` dựa trên `.env.example`; đặt `CLIENT_ORIGIN` bằng đúng origin frontend (ví dụ `https://bbone.vercel.app`, không thêm path). Compose ánh xạ biến này thành `Cors__Origins__0`. Docker Desktop phải hoạt động. `docker compose --profile api up --build` là cấu hình demo Development có migration job và VietQR mô phỏng; không dùng compose demo làm production.

```powershell
dotnet tool restore
$env:ConnectionStrings__Database = 'Host=localhost;Port=5433;Database=bbone;Username=bbone;Password=YOUR_SECRET'
dotnet ef database update --project src/Bbone.Infrastructure --startup-project src/Bbone.Api
```

Migration PostgreSQL được quản lý trong source. API production không tự migrate hoặc seed dữ liệu. Chạy migration bằng job có quyền DDL; tài khoản API chỉ nên có quyền DML cần thiết. `DesignTimeFactory` luôn dùng PostgreSQL; SQLite chỉ dành local và test.

## Deploy backend portfolio lên Render

Backend chạy Dockerfile ở repo này; frontend có thể deploy riêng trên Vercel. Tạo PostgreSQL trên Render, sau đó tạo Web Service từ repo, chọn Docker và cùng region với database. Trong Render Environment đặt:

```text
ASPNETCORE_ENVIRONMENT=Production
Database__Provider=Postgres
ConnectionStrings__Database=Host=<internal-host>;Port=5432;Database=<db>;Username=<user>;Password=<secret>
Jwt__SigningKey=<random secret at least 48 bytes>
Cors__Origins__0=https://<your-frontend>.vercel.app
AllowedHosts=<your-api-host>.onrender.com
DataProtection__KeyPath=/app/.data/keys
PublicMedia__Root=/app/.data/public-media
SupabaseStorage__Url=https://<project-ref>.supabase.co
SupabaseStorage__Bucket=public-media
SupabaseStorage__SecretKey=<server-side secret key>
Payments__Mode=VietQrSimulation
Payments__AllowSimulationInProduction=true
```

Gắn Render persistent disk tại `/app/.data` để giữ Data Protection keys, ảnh catalog và file riêng tư sau khi restart/deploy. Migration không tự chạy khi API khởi động; nếu gói Render hỗ trợ Pre-Deploy Command, dùng `dotnet Bbone.Api.dll --Migrate=true`. Nếu không, chạy migration bằng một migration job có quyền DDL trước khi đưa API lên phục vụ. Database mới không tự seed dữ liệu. Tạo admin lần đầu bằng one-off job trên cùng image/API service sau migration: đặt `ASPNETCORE_ENVIRONMENT=Production`, `Bootstrap__Email`, `Bootstrap__Password` (16–128 ký tự) và chạy `dotnet Bbone.Api.dll --Bootstrap:CreateProductionAdmin=true`. Gắn cùng persistent disk `/app/.data` để job dùng chung Data Protection key ring. Job thoát sau khi tạo tài khoản, chỉ chạy nếu chưa có Admin nào, và từ chối sửa tài khoản hiện hữu. Admin đăng nhập bằng email và mật khẩu, không cần TOTP. Giữ password ngoài log và source control. Không bật biến bootstrap trên Web Service chạy lâu dài.

`Payments__AllowSimulationInProduction=true` chỉ dùng để nhà tuyển dụng chạy thử luồng checkout mô phỏng; UI phải ghi rõ không có tiền thật. Không dùng chế độ này cho hoạt động bán hàng thật. Xem [README frontend](../Bbone-FE/README.md) để cấu hình URL API và media trên Vercel.

## Cấu hình tích hợp

- Email đăng ký: API ghi email xác minh vào outbox; worker trong tiến trình API gửi lại theo lịch retry. Mặc định `Email__Provider=Smtp`, nhưng SMTP tắt (`Smtp__Enabled=false`) nên deploy không gửi thư nếu chưa cấu hình. Có thể dùng Resend với `Email__Provider=Resend`, `Resend__ApiKey`, `Resend__From` (sender/domain đã xác minh) và `Resend__ClientBaseUrl=https://<your-frontend>`. Hoặc SMTP với `Smtp__Enabled=true`, `Smtp__Host`, `Smtp__Port=587`, `Smtp__Username`, `Smtp__Password`, `Smtp__From` và `Smtp__ClientBaseUrl=https://<your-frontend>`. Sau khi cấu hình, đăng ký mới sẽ gửi thư; đăng ký trả về thành công không đồng nghĩa email đã được nhà cung cấp chấp nhận. Kiểm tra log theo mã lỗi outbox như `EMAIL_NOT_CONFIGURED` / `SMTP_NOT_CONFIGURED`, và gửi yêu cầu xác minh mới sau khi provider hoạt động. Frontend phải có route nhận liên kết xác minh.
- VietQR mô phỏng: Development dùng `Payments:Mode=VietQrSimulation`. QR tạo offline chỉ chứa payload mô phỏng, không có tài khoản ngân hàng; `/api/v1/simulation/payments/{id}/settle` giả lập kết quả cho chính chủ đơn. Để nhà tuyển dụng thử trọn luồng trên bản portfolio Production, có thể đặt `Payments__Mode=VietQrSimulation` và `Payments__AllowSimulationInProduction=true`. Giao diện phải giữ rõ nhãn “mô phỏng, không thu tiền thật”; không dùng cấu hình này cho website bán hàng thật. Production mặc định tắt mô phỏng. Thanh toán/hoàn tiền thật cần provider ngân hàng/cổng thanh toán và API create/query/refund được kiểm thử, cùng đối soát; dự án hiện chưa có tích hợp chuyển tiền thật. COD vẫn có luồng chứng từ riêng.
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

Local PostgreSQL: xem [POSTGRESQL-LOCAL](docs/POSTGRESQL-LOCAL.md). `scripts/dev.ps1` tự áp dụng migration trước khi chạy API.


## Mở rộng SRS

Phạm vi, cấu hình tích hợp và các điều kiện chưa nghiệm thu: [SRS-IMPLEMENTATION-STATUS](docs/SRS-IMPLEMENTATION-STATUS.md). Tạo backup local bằng `backup.cmd`; không tự tạo tài khoản hoặc mật khẩu mặc định.

