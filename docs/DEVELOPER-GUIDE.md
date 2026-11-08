# Hướng dẫn đọc và phát triển BBONE Backend

Tài liệu dành cho người mới vào dự án. Đọc cùng SRS và coverage để biết quy tắc nào đã có mã triển khai và phần nào còn chờ quyết định. Các ví dụ chuyển khoản là mô phỏng; việc dọn cấu trúc không thay đổi phạm vi sản phẩm đã bàn giao.

## Bắt đầu trong 10 phút

1. Mở solution `Bbone.sln`. Chạy `scripts/dev.ps1 -AdminEmail 'admin@bbone.example' -SeedDemo` trong terminal PowerShell và nhập mật khẩu tối thiểu 16 ký tự.
2. Mở `http://localhost:5080/swagger`. Các nhóm API được tách theo nghiệp vụ, gồm nhóm Admin / Delivery dành cho vận đơn.
3. Gọi `POST /api/v1/auth/login`. Trong local demo, truyền email quản trị hoặc tài khoản demo và mật khẩu đã nhập lúc seed; có thể để `totpCode` và `roleContext` null.
4. Sao chép `accessToken`, bấm Authorize ở đầu Swagger và dán nguyên token, không gõ thêm `Bearer`.
5. Gọi một API GET trước khi sửa dữ liệu. Với thao tác yêu cầu `version`, dùng UUID của bản hiện tại. Với thao tác giao dịch, nhập `Idempotency-Key` vào trường header mà Swagger hiển thị.
6. Chạy `scripts/check.ps1`. Test sử dụng dữ liệu riêng, không dùng tài khoản hoặc giao dịch thật.

Bootstrap chỉ tạo admin khi chưa có user; không reset tài khoản đã tồn tại. Demo chỉ seed khi chưa có cơ sở. Khi không dùng seed, cơ sở/sản phẩm sẽ trống cho đến khi được tạo qua API quản trị.

## Nên đọc file theo thứ tự nào

| Câu hỏi | Nơi đọc |
|---|---|
| Ứng dụng khởi động ra sao | `src/Bbone.Api/Program.cs` |
| Những service nào được đăng ký | `src/Bbone.Api/Hosting/ServiceRegistration.cs` |
| JWT, role và quyền Export được xử lý ở đâu | `Hosting/IdentityRegistration.cs`, `Security/SessionJwtBearerEvents.cs`, `Security/ApiPolicies.cs` |
| Request qua middleware theo thứ tự nào | `Hosting/PipelineConfiguration.cs` |
| Swagger và header thử API được cấu hình ở đâu | `Documentation/OpenApiConfiguration.cs` |
| Tìm API của một nghiệp vụ | `src/Bbone.Api/Routing/*Endpoints.cs` |
| DTO nhận từ HTTP | `src/Bbone.Api/Requests` |
| Quy tắc của use case nằm ở đâu | `src/Bbone.Application/<Module>/*Service.cs` |
| Danh sách và truy vấn chỉ đọc | Các lớp `*Queries.cs` trong Application |
| Kiểu dữ liệu của từng use case | `*Contracts.cs` cạnh service cùng module |
| Dữ liệu và chuyển trạng thái hợp lệ | `src/Bbone.Domain/<Module>` và `src/Bbone.Domain/Rules.cs` |
| Constraint, index và quan hệ database | `src/Bbone.Infrastructure/Persistence/Configuration` |
| Kết nối provider thật hay mô phỏng | `src/Bbone.Infrastructure/Integrations` |
| Ví dụ hành vi được kiểm chứng | `tests/Bbone.Tests` |

## Trách nhiệm của bốn tầng

**Domain** định nghĩa thực thể và bất biến, không gọi HTTP hoặc database. Ví dụ `DeliveryRules.Move` quyết định một vận đơn có được đi từ trạng thái hiện tại sang trạng thái mới hay không.

**Application** điều phối một nhu cầu nghiệp vụ: tải dữ liệu cần thiết, kiểm quyền trên đối tượng, kiểm version, gọi quy tắc Domain, cập nhật dữ liệu và ghi các tác động phụ. Ví dụ `DeliveryService.ChangeAsync` thực hiện cập nhật vận đơn. Các lớp Queries tách phần đọc khỏi phần ghi; chúng không có quyền tự bỏ qua phạm vi dữ liệu.

**Infrastructure** triển khai lưu trữ, token, mã hóa, SMTP và provider. `BboneDbContext` giữ lifecycle của transaction và SaveChanges. Các file Configuration chia schema theo nghiệp vụ để tìm index/foreign key mà không đọc một file quá lớn. Không sửa migration cũ để dọn style.

**API** xử lý giao thức: route, request DTO, policy, status code, Swagger và định dạng xuất file. Các file Routing gọi use case/queries. `ReportEndpoints` còn là adapter xuất CSV có giới hạn; phần escape CSV bảo vệ file khi mở bằng công cụ bảng tính.

Các thư mục module là cách tổ chức code. Namespace hiện vẫn giữ `Bbone.Application` hoặc `Bbone.Domain` cho các kiểu đã có, để không đổi tên kiểu chỉ vì chuyển file. Không cần thêm một project/interface/factory mới cho mỗi API đơn giản.

## Ví dụ đọc luồng cập nhật giao hàng

1. Tìm `POST /api/v1/admin/shipments/{id}/status` trong `Routing/AdminDeliveryEndpoints.cs`.
2. Route yêu cầu `ApiPolicies.Commerce`; Swagger lấy bearer requirement từ chính metadata phân quyền này. Đổi tag hoặc summary của Swagger không cấp thêm quyền.
3. `DeliveryChange` mô tả trạng thái, version, thời điểm, lý do và chứng từ. Dữ liệu không hợp lệ bị chặn trước hoặc trong use case.
4. `DeliveryService.ChangeAsync` thực hiện thao tác qua `ApplicationOperations.ExecuteOnceAsync`, tải shipment và kiểm version.
5. `DeliveryRules.Move` kiểm tra chuyển tiếp, lý do thất bại, chứng từ và số lần giao.
6. Service cập nhật đơn/tồn theo nghiệp vụ, thêm ShipmentEvent, audit và thông báo trong cùng transaction.
7. `BboneDbContext.SaveChangesAsync` đổi version khi ghi. Nếu có xung đột, API trả 409 để client tải lại hoặc retry cùng key.
8. Đọc `Delivery_lifecycle_preserves_cod_and_stock_invariants` trong integration tests để thấy một hành trình đầy đủ và xác nhận đã giao không tự biến COD thành đã thu.

## Bốn khái niệm cần hiểu trước khi sửa code

### Role và phạm vi dữ liệu

`Roles` là vai trò tài khoản; `ApiPolicies` là tên chính sách dùng ở route. Một phiên chỉ hoạt động trong role context đã chọn. JWT được kiểm thêm bằng database để việc khóa tài khoản/đăng xuất/thu hồi quyền có hiệu lực ngay. Quyền xem hồ sơ y tế không tự có chỉ vì là Admin.

Policy chỉ kiểm loại tác nhân. Với dữ liệu thuộc khách/cơ sở, Application vẫn phải kiểm chủ sở hữu hoặc gọi `IActor.RequireClinicAsync`. Không thay kiểm quyền phía server bằng việc ẩn nút ở frontend.

### Version

`Entity.Version` là UUID chống ghi đè. Client đọc bản hiện tại rồi gửi version khi sửa. Nếu nhận `VERSION_CONFLICT`/409, tải lại và xử lý thay đổi; không tự gán version mới hoặc bỏ điều kiện để request đi qua.

### Idempotency

`Idempotency-Key` đại diện cho một thao tác, không phải cho một lần gọi HTTP. Khi timeout hoặc mất mạng, retry cùng key và payload. Đổi payload phải dùng key mới. `ExecuteOnceAsync` giữ dữ liệu nghiệp vụ và bản response replay trong một transaction Serializable.

Hai lần SaveChanges trong helper là có chủ đích: lần đầu lấy version mới, sau đó lưu response chứa đúng version ấy; commit vẫn chỉ một lần. Một số payload giữ tên `r = request` để tương thích hash đã lưu trước khi đổi tên biến. Không đổi các khóa hash hoặc chuỗi scope theo ý thích; cần migration/chiến lược tương thích nếu thật sự phải đổi.

`RequiresIdempotencyKey` là metadata giúp Swagger hiện trường header, không thay kiểm tra nghiệp vụ ở Application.

### Outbox và trạng thái thật

Ghi outbox cùng giao dịch giúp không mất sự kiện sau commit. Worker xử lý có retry; lỗi gửi email không rollback đơn hàng. Provider ngoài vẫn phải chống lặp bằng mã nghiệp vụ. Tạo QR, gửi request hoàn hoặc nhận redirect không tự chứng minh tiền đã vào/đã hoàn.

## Cách thêm hoặc sửa một chức năng

1. Xác định FR/BR trong SRS và các ca lỗi cần giữ. Kiểm tra coverage để không nhầm mô phỏng với tích hợp thật.
2. Thêm/sửa contract trong đúng module. Giữ tên JSON hiện có trừ khi đã chấp thuận thay đổi API.
3. Sửa quy tắc Domain nếu đây là bất biến; sửa service nếu là điều phối; sửa Queries nếu chỉ là đọc dữ liệu.
4. Kiểm quyền, validation, version và transaction trước khi sửa dữ liệu. Thêm audit khi có ý nghĩa nghiệp vụ. Không đặt secret, đáp án sức khỏe hoặc chẩn đoán vào URL/log.
5. Map route trong module tương ứng; dùng `ApiPolicies`, thêm summary ngắn và metadata idempotency nếu thao tác dùng helper chống lặp.
6. Nếu thay schema, cập nhật Configuration rồi tạo migration mới. Nếu chỉ refactor, test `HasPendingModelChanges` phải vẫn false.
7. Thêm test có giá trị: quyền sở hữu, xung đột, callback trùng, lỗi provider hoặc snapshot. Chạy nhóm test liên quan, rồi bộ integration trước khi bàn giao.
8. Cập nhật SRS coverage, README hoặc runbook khi phạm vi/hành vi thay đổi.

## Quy ước để code dễ đọc

- Dùng `request`, `cancellationToken`, `database`, `order`, `payment`, `shipment` thay cho các tên một chữ khi biến có vai trò nghiệp vụ. `x` trong một lambda LINQ ngắn vẫn chấp nhận được.
- DTO, query, service và cấu hình database có file riêng. Không dồn cấu hình vào Program hoặc nhét truy vấn nghiệp vụ dài vào lambda route.
- Viết một trách nhiệm cho mỗi method. Không thêm abstraction chỉ để có thêm tầng; ưu tiên helper có mục đích và tên rõ.
- Dùng braces cho nhánh điều kiện và vòng lặp. Xuống dòng khi predicate, danh sách tham số hoặc object initializer quá dài.
- Comment giải thích lý do/điều kiện bất thường, không mô tả lại dòng gán hiển nhiên. Ví dụ quan trọng là vì sao JWT vẫn cần kiểm phiên và vì sao idempotency cần hai checkpoint.
- Giữ cancellation token xuyên suốt các lời gọi I/O. Không chạy hai query EF đồng thời trên cùng DbContext.
- Tiền dùng số nguyên VND; thời điểm request là UTC. Chuyển múi giờ ở ranh giới hiển thị phù hợp ngữ cảnh.
- Không trộn việc dọn style với đổi schema hoặc thay chính sách. Khi thay đổi hành vi, phải nêu rõ và có test.

## Tối ưu đã có bằng chứng và giới hạn của nó

Phiên có vai trò chính dùng một query join user/session khi xác thực, thay cho hai query riêng. Nếu cần kiểm role phụ, vẫn có query membership bổ sung. Query xác thực chỉ chọn role/MFA/export/context; không tải hash mật khẩu hoặc secret MFA. GET hồ sơ chọn đúng các trường trả về.

Giỏ hàng tải các sản phẩm trong một batch, giữ tracking để checkout vẫn cập nhật tồn và concurrency version đúng. Không còn một query tìm sản phẩm cho từng dòng giỏ. Test báo giá ba sản phẩm hiện đo năm query tổng cộng: xác thực, giỏ, batch sản phẩm, tồn lô và policy; số lượt đọc không tăng theo số SKU.

Phân trang đếm tổng trước; nếu rỗng thì không chạy tiếp câu truy vấn lấy page. Test QueryEfficiency dùng DbCommandInterceptor để đo số query thực tế, không suy ra hiệu năng chỉ từ số dòng code.

Đây là giảm round trip/dữ liệu đọc, không phải kết quả benchmark throughput/SLA. Không cache quyền phiên để đổi lấy tốc độ khi yêu cầu thu hồi phải có hiệu lực ngay. Kiểm tra tải và profiling production vẫn là công việc riêng.

## Chạy kiểm tra và debug

`scripts/check.ps1` chạy SQLite; truyền `-PostgresConnection` để chạy PostgreSQL trên server test riêng. Suite PostgreSQL tạo/xóa database test có tên riêng và chạy migration thật, không trỏ vào production.

Các test mới cho việc dọn code kiểm tra: UI và asset Swagger, metadata Bearer/idempotency, docs đóng ở Production, 118 route/method giữ nguyên, mô hình không cần migration, replay bản idempotency cũ và số query của các đường đọc chính.

Khi gặp lỗi, lấy `correlationId` trong Problem Details và tìm log tương ứng. 401 là phiên/xác thực; 403 là quyền; 409 là xung đột hoặc trạng thái nghiệp vụ. Không bỏ kiểm tra bảo mật để “sửa nhanh” test. Với lỗi tích hợp, kiểm tra hàng đợi và runbook `OPERATIONS.md`.

## Các module mở rộng SRS

Xem SRS-IMPLEMENTATION-STATUS.md và SRS-COVERAGE.md để tìm endpoint/service, điều kiện cấu hình và giới hạn nghiệm thu. Các file aggregate cũ ở gốc Domain/Application được loại khỏi Compile; sửa các file trong thư mục module. TestIntegrationAdapters chỉ nằm trong project test, không được đăng ký qua cấu hình ứng dụng.

Quote hiện dùng năm lượt đọc cố định cho giỏ không có coupon: xác thực, cart, batch products, tồn lô và policy. Số query không tăng theo số SKU.

Kết quả lịch sử 43/53 test ở các tài liệu cũ là các đợt trước. Kết quả hiện tại xem SRS-VERIFICATION.md; kiểm thử mới không thay thế UAT hay chứng nhận y khoa.

