# Vận hành và giới hạn triển khai

## Bí mật và tài khoản

JWT SigningKey tối thiểu 48 byte qua secret store; không commit. Production yêu cầu KeyPath Data Protection bền vững, quyền tệp tối thiểu và mã hóa key ring bằng KMS/certificate/OS phù hợp hạ tầng. KeyPath chỉ là nơi lưu, bản hiện tại chưa tự tích hợp KMS; volume `/keys` trong compose phải được cấp quyền cho user container và bảo vệ trước triển khai. Xoay JWT key hiện làm mất hiệu lực token đang hoạt động; kế hoạch nhiều key/kid là hạng mục triển khai tiếp.

MFA TOTP bắt buộc cho tài khoản nội bộ nếu `Business:RequireMfaForPrivilegedUsers=true` (mặc định production). Dùng local bootstrap để thiết lập ban đầu, enroll và confirm MFA rồi cấp quyền; không để cờ local tắt MFA trong production. Tài khoản mới đăng ký là Customer; admin chỉ đổi vai trò tài khoản khác. Admin không được mặc định đọc hồ sơ chuyên môn hoặc duyệt tiền; Finance riêng. Mỗi tài khoản có vai trò chính, các vai trò bổ sung và nhiều cơ sở; phiên chỉ hoạt động trong một role context. Chuyển context tạo phiên mới và thu hồi phiên cũ. Quyền Export được cấp riêng, không có chỉ vì là Admin.

Hồ sơ đã ký không được sửa đè tại persistence. Audit không có API sửa/xóa; trước production cần bổ sung kho log chống can thiệp/WORM và chính sách lưu trữ ngoài quyền database API. Mã hóa volume/database và bảo vệ backup là trách nhiệm hạ tầng, không được xem như đã có chỉ nhờ repository này.

## Giao dịch và lỗi

Giữ lịch và checkout dùng transaction Serializable, concurrency token và constraint database. Deadlock/serialization/unique conflict trả 409; client retry với cùng Idempotency-Key sau backoff. HTTP lỗi hoặc timeout không có nghĩa giao dịch chưa commit: truy vấn lại hoặc retry cùng key. Idempotency hiện giữ bền trong database; cần chốt retention/cleanup theo tuổi giao dịch trước vận hành lâu dài.

Giữ slot hết 5 phút, chờ thanh toán 15 phút theo cấu hình mặc định đề xuất. Worker 15 giây giải phóng tài nguyên hết hạn và tạo nhắc lịch inbox trong 24 giờ trước hẹn. Worker outbox có retry/backoff và đưa NeedsReview sau 5 lần lỗi; Notification hiện InboxOnly, chưa gửi push/email giao dịch. Payment/refund job yêu cầu adapter ngoài chống lặp bằng ID nghiệp vụ. SMTP không bảo đảm exactly once nếu server nhận mail rồi tiến trình chết trước lưu trạng thái; thư có token một lần, thời hạn hữu hạn.

Tiền đến sau hết hạn: giữ đơn đã hủy, ghi PAID và tạo Reconciliation NeedsReview. Người phụ trách đối chiếu provider và quyết định hoàn/xác nhận lại theo quy trình; bản hiện tại không có API tự ý đổi tiền sang thành công. Không được retry máy móc job Reconciliation/DeliveryConflict.

Giao hàng: NotReady → Ready → HandedOver → InTransit → OutForDelivery → Delivered. DeliveryFailed có thể phát lại hoặc chuyển Returning → Returned. Trước bàn giao được Cancelled; sau bàn giao phải theo hoàn. Bàn giao xuất tồn một lần; hoàn về chỉ ghi nhận nhận hàng, kiểm hàng mới được nhập bán hoặc cách ly. Giao lại sau hoàn cần chỉ rõ vận đơn gốc và tái giữ tồn. Cờ đã giao không xác nhận thu COD. Sự kiện xung đột được giữ để xác minh; bản hiện tại chỉ cho áp sự kiện theo chuyển tiếp hợp lệ, không cho ghi đè mốc cuối có ảnh hưởng vật lý.

## Triển khai

Container chạy non-root. TLS termination cần reverse proxy có cấu hình trusted proxies/hops cụ thể; ứng dụng hiện không tin X-Forwarded-For tùy ý. Khi dùng TLS termination phải bổ sung `ForwardedHeadersOptions` KnownProxies/KnownIPNetworks chính xác để UseHttpsRedirection thấy scheme đúng, tránh vòng lặp redirect. Ứng dụng hỗ trợ `Forwarding:KnownProxies` dạng danh sách IP tin cậy, ForwardLimit=1; chỉ bật forwarded headers khi danh sách được cấu hình. Compose API là demo Development có mô phỏng và migration job, không dùng làm production.

Health live không chạm DB; readiness kiểm DB. Log JSON có correlation ID, không bật EF sensitive data logging. Cần giám sát readiness, tỷ lệ lỗi/409/429, tuổi job chờ, số ngoại lệ tiền/giao hàng, tồn/sức chứa bất thường và dung lượng DB. Endpoint metrics/OTel, dashboard hạ tầng, paging trực và alert routing chưa cấu hình với dịch vụ thật.

Backup phải có thử restore và đối soát giao dịch sau khôi phục. Chưa chứng minh RPO/RTO hoặc khả năng chịu tải 200 người đồng thời bằng suite hiện tại. Chính sách dữ liệu D08, thời hạn lưu và legal review phải hoàn tất trước nhập dữ liệu sức khỏe thật. Nhánh production không tự seed admin hay tự chạy migration.
