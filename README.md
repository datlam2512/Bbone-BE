# BBONE Backend

REST API cho BBONE 2.0, xây dựng bằng ASP.NET Core Minimal API và .NET 10. Backend quản lý tài khoản, đặt lịch, phòng khám, sản phẩm, đơn hàng, nội dung và các chức năng quản trị. Frontend React được triển khai riêng.

> Đây là dự án portfolio. VietQR và vận chuyển có chế độ mô phỏng; không chuyển tiền hoặc tạo vận đơn thật. Xem [trạng thái SRS](docs/SRS-IMPLEMENTATION-STATUS.md), [coverage](docs/SRS-COVERAGE.md) và [vận hành](docs/OPERATIONS.md) trước khi dùng cho nghiệp vụ thật.

## Công nghệ

- .NET 10, ASP.NET Core Minimal API, Entity Framework Core.
- PostgreSQL cho môi trường deploy; SQLite chỉ dùng trong một số kịch bản Development/test.
- JWT, ASP.NET Data Protection, chính sách quyền theo vai trò, rate limit, Problem Details.
- Supabase Storage cho ảnh công khai của sản phẩm, phòng khám và bài viết; metadata ảnh nằm trong bảng PostgreSQL `PublicImages`.
- Email xác minh và đặt lại mật khẩu được gửi qua outbox bằng Resend hoặc SMTP.

## Chạy local

Cần cài .NET SDK theo `global.json`, Docker Desktop và Node.js nếu chạy frontend cùng lúc.

1. Tại thư mục backend, tạo file `.env` từ `.env.example`; thay mật khẩu PostgreSQL và JWT mẫu bằng giá trị riêng.
2. Khởi động PostgreSQL:

   ```powershell
   docker compose up -d database
   ```

   Database local được mở ở `localhost:5433`.

3. Tạo `src/Bbone.Api/appsettings.Local.json` từ `src/Bbone.Api/appsettings.Local.example.json`, đặt password local và đổi `Port=5432` thành `Port=5433` nếu kết nối với PostgreSQL Docker ở bước trên. File này không được commit.
4. Chạy API bằng PowerShell:

   ```powershell
   .\dev.cmd
   ```

   Script restore, build, áp dụng migration và chạy API tại `http://localhost:5080`.

Swagger: `http://localhost:5080/swagger` · Health: `/health/live`, `/health/ready` · OpenAPI: `/openapi/v1.json`.

### Tạo tài khoản Development

Trên database Development mới, tạo admin bằng lệnh sau; script sẽ hỏi mật khẩu, không có mật khẩu mặc định:

```powershell
.\dev.cmd -AdminEmail 'admin@bbone.local'
```

Tạo thêm dữ liệu demo để thử các vai trò:

```powershell
.\dev.cmd -AdminEmail 'admin@bbone.local' -SeedDemo
```

`-SeedDemo` chỉ dùng Development, yêu cầu database chưa có cơ sở và dùng cùng mật khẩu vừa nhập cho các tài khoản demo. Không dùng tài khoản hoặc dữ liệu demo trong production. Xem [hướng dẫn sử dụng](../Bbone-FE/docs/USER-GUIDE.md).

## Database và migration

Migration PostgreSQL nằm trong `src/Bbone.Infrastructure/Persistence/Migrations`. Khi đổi model, tạo migration trước rồi áp dụng; không xóa database để xử lý lỗi schema.

```powershell
dotnet tool restore
dotnet ef migrations add <TenMigration> --project .\src\Bbone.Infrastructure\Bbone.Infrastructure.csproj --startup-project .\src\Bbone.Api\Bbone.Api.csproj
dotnet ef database update --project .\src\Bbone.Infrastructure\Bbone.Infrastructure.csproj --startup-project .\src\Bbone.Api\Bbone.Api.csproj
```

Để cập nhật database deploy từ máy local, đặt `ConnectionStrings__Database` trong cùng cửa sổ terminal thành connection string PostgreSQL **đúng database production**, chạy `database update`, rồi xóa biến khỏi session. Supabase: lấy chuỗi Session pooler ở **Connect**; dùng mật khẩu database, không phải Supabase Storage API key. Không đưa connection string vào chat, README, Git hoặc log. Sao lưu database trước khi thay đổi schema production.

API không tự migrate khi khởi động bình thường. Với Render, có thể dùng Pre-Deploy Command `dotnet Bbone.Api.dll --Migrate=true` trên dịch vụ hỗ trợ tính năng này. Render Free không có shell/pre-deploy; chạy migration từ máy local với connection string external/session-pooler. Lệnh `--Migrate=true` chỉ chạy migration rồi thoát, không chạy web server.

## Deploy backend lên Render

Tạo Web Service từ repo backend, chọn Dockerfile ở thư mục gốc và đặt các biến trong **Render → service → Environment**. Dùng PostgreSQL connection string của database mà API thực sự sẽ truy cập (Render PostgreSQL hoặc Supabase PostgreSQL).

```text
ASPNETCORE_ENVIRONMENT=Production
Database__Provider=Postgres
ConnectionStrings__Database=<PostgreSQL connection string>
Jwt__SigningKey=<secret ngẫu nhiên tối thiểu 48 byte>
Cors__Origins__0=https://<frontend-domain>
AllowedHosts=<api-domain>.onrender.com
DataProtection__KeyPath=/app/.data/keys
SupabaseStorage__Url=https://<project-ref>.supabase.co
SupabaseStorage__Bucket=public-media
SupabaseStorage__SecretKey=<sb_secret key, chỉ lưu trên backend>
```

Trong Supabase Storage, tạo bucket `public-media` và bật **Public bucket** để trình duyệt tải ảnh catalogue. Upload vẫn đi qua API và được backend phân quyền. Secret key chỉ ở Render, tuyệt đối không đặt trong Vite/frontend. Áp dụng migration PostgreSQL trước khi upload; nếu API trả `DATABASE_WRITE_FAILED`, kiểm tra Render logs theo `traceId` và xác nhận bảng `PublicImages` đã được tạo.

Ảnh cũ lưu trên ổ đĩa cần persistent disk hoặc quy trình chuyển riêng. Ảnh mới được gửi vào Supabase Storage và metadata được ghi vào `PublicImages`; khi lưu biểu mẫu, URL cũng được lưu trong sản phẩm/bài viết/hồ sơ phòng khám. Chi tiết ở [hướng dẫn upload ảnh](docs/PUBLIC-IMAGE-UPLOAD.md).

## Email đăng ký và khôi phục mật khẩu

Mặc định SMTP tắt. Để gửi email trên deploy, cấu hình một provider trong Render Environment. Ví dụ Resend:

```text
Email__Provider=Resend
Resend__ApiKey=<Resend API key>
Resend__From=<sender đã xác minh>
Resend__ClientBaseUrl=https://<frontend-domain>
```

Hoặc cấu hình SMTP với `Smtp__Enabled=true`, `Smtp__Host`, `Smtp__Port`, `Smtp__Username`, `Smtp__Password`, `Smtp__From` và `Smtp__ClientBaseUrl`. Kiểm tra logs/outbox nếu thư không đến; API đăng ký thành công chưa đảm bảo nhà cung cấp email đã nhận thư.

## Tạo admin production lần đầu

Sau khi database đã có schema, tạo một one-off job dùng cùng image và environment của API. Đặt tạm `Bootstrap__Email` và `Bootstrap__Password` (16–128 ký tự), chạy:

```text
dotnet Bbone.Api.dll --Bootstrap:CreateProductionAdmin=true
```

Job chỉ tạo admin nếu chưa có admin, sau đó thoát. Không bật `Bootstrap__CreateProductionAdmin` trên Web Service chạy lâu dài; xóa password khỏi job/environment sau khi hoàn tất. Đăng nhập nội bộ dùng email và mật khẩu, không yêu cầu MFA.

## Cấu hình frontend và API

Frontend thường chạy tại `http://localhost:5173`; Vite proxy `/api` và `/media` tới API `http://localhost:5080`. Khi deploy frontend ở domain khác, thêm chính xác origin đó vào `Cors__Origins__0` rồi redeploy API. API lỗi dùng Problem Details với `code` và `correlationId`; dùng correlation/trace ID để tìm log, không đưa dữ liệu sức khỏe hoặc secret vào log.

## Lệnh kiểm tra

```powershell
./scripts/check.ps1
```

Các bài kiểm tra PostgreSQL có thể tạo/xóa database test riêng; không trỏ script kiểm tra vào database production. Xem [hướng dẫn phát triển](docs/DEVELOPER-GUIDE.md) để tìm mã theo module và quy ước nghiệp vụ.