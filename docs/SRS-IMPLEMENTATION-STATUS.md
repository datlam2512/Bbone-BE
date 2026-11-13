# BBONE backend — phạm vi triển khai ngày 08/11/2026

Đã triển khai thêm các module backend dưới đây. Đây là trạng thái mã nguồn và kiểm thử kỹ thuật, không phải biên bản UAT, phê duyệt y khoa hoặc chứng nhận sẵn sàng production. VietQR và vận chuyển dùng mô phỏng theo lựa chọn của chủ dự án.

## Module và hành vi mới

| Nhóm | Đã triển khai | Điểm đọc code |
|---|---|---|
| Trang chủ | Banner/FAQ/giới thiệu có thời hạn và thứ tự; /home tổng hợp bằng chính logic catalogue và bài viết, không viết lại quy tắc xuất bản | HomeOverviewQueries, DiscoveryService |
| Phòng khám | Tìm kết hợp tên/địa chỉ, khu vực, dịch vụ, đánh giá đã duyệt và khoảng cách Haversine; tọa độ dùng chung cho marker/danh sách; hồ sơ giới thiệu/ảnh/tiện ích/giờ/chính sách | DiscoveryService, ClinicProfileService |
| Vận hành cơ sở | Lịch lặp theo múi giờ; sinh slot lặp không trùng; đóng ca/ngày nghỉ xử lý hold và lịch ảnh hưởng; đặt tại quầy cho bệnh nhân hiện có; phân công bác sĩ; tổng quan và ghi chú nhân viên | SchedulingService, StaffWorkService |
| Kho | Nhập lô/hạn dùng, cách ly; FEFO giữ lô khi checkout; chặn báo giá/xuất lô hết hạn; giải phóng khi hủy; hoàn kho và giao lại; SellableQuantity cho frontend | StockBatchService, CommerceService, DeliveryService |
| Giá và chính sách | Đổi giá sản phẩm có ngày hiệu lực; thay đổi giá chen ngang vào NeedsReview; cấu hình TTL, cutoff và phí giao có version; giao dịch cũ giữ snapshot | ScheduledPriceService, BusinessPolicyService |
| Đổi trả | Yêu cầu từng dòng/số lượng; chống vượt số đã mua; duyệt/từ chối; biên bản nhận kho; nhập lại phần đạt; tạo yêu cầu hoàn tiền riêng; chứng từ hoàn COD bởi tài chính, khác người đề nghị | ReturnsService, ManualRefundService |
| Vận chuyển mô phỏng | Chuyển mốc qua API simulation có quyền Commerce, version, idempotency và thời gian sự kiện; cùng state machine và ledger kho với vận đơn thủ công | DeliverySimulationEndpoints |
| Sàng lọc | Nhánh phụ thuộc câu hỏi trước; bỏ đáp án ẩn khỏi đánh giá/snapshot; ẩn danh không lưu DB; claim có đồng ý, hết hạn và chống nhận chéo; gợi ý dịch vụ/bài theo rule đã duyệt | ScreeningEngine, AnonymousScreeningService, ScreeningRecommendationsService |
| Bài viết | Bản thay thế giữ slug và bài hiện hành tới khi được duyệt; tham khảo HTTPS; người soạn không tự duyệt; hẹn giờ xuất bản; xung đột bản gốc chuyển NeedsReview | PublishingService, MaintenanceWorker |
| Danh tính | Xác minh ID token Google/Apple theo issuer/audience/chữ ký/thời hạn/nonce; không gộp theo email; liên kết chủ động có reauthentication; hủy liên kết cần mật khẩu dùng được và thu hồi phiên | ExternalLoginService, ExternalIdentityVerifier |
| Nhân sự | Mời qua token email một lần; chưa nhận lời thì không kích hoạt; đặt mật khẩu khi nhận lời, không yêu cầu MFA; audit quyền trước/sau | StaffInvitationService, AdminService |
| Tài khoản và dữ liệu | Đổi liên hệ chờ xác minh; thu hồi phiên sau thay; tự khai sức khỏe riêng hồ sơ chuyên môn; xuất dữ liệu cá nhân có reauthentication; đóng tài khoản chặn nghĩa vụ mở, thu hồi phiên và tạo yêu cầu xóa | AccountSecurityService |
| Thông báo/mobile | Tùy chọn kênh/marketing riêng; token thiết bị mã hóa, gắn phiên; chỉ gửi tới phiên còn hiệu lực; email SMTP và cầu nối SMS/push có idempotency; nhắc lịch qua outbox, bỏ nhắc cũ sau đổi/hủy; bootstrap min/latest version | NotificationSettingsService, TransactionalMessageDispatcher, DiscoveryService |
| File riêng tư | Upload PDF/PNG/JPEG tối đa 5 MB, kiểm tra magic bytes và quét ClamAV trước khi chấp nhận; không public URL; tải lại kiểm quyền đối tượng và SHA256 | PrivateAttachmentService, ClamAvScanner |
| Kê đơn | Danh mục thuốc tách sản phẩm; snapshot liều/đường dùng/tần suất/số ngày; chỉ bác sĩ phụ trách hồ sơ đã chốt; ký RSA bằng chứng thư được ánh xạ; bản ký bất biến; công bố/thu hồi có audit | PrescriptionService, CertificatePrescriptionSigner |
| Báo cáo | Kỳ UTC, cơ sở/dịch vụ/bác sĩ; trạng thái lịch/thời gian chờ; tiền thu, hoàn, net và giá trị đơn hoàn tất tách biệt; CSV cần quyền Export | ReportingService |

## Cấu hình cần cung cấp trước khi dùng tích hợp

- Google/Apple: ExternalIdentity:GoogleClientIds hoặc AppleClientIds đúng ứng dụng đã đăng ký. API không nhận danh tính giả hoặc bỏ kiểm JWT khi chưa có cấu hình. Web/mobile chịu trách nhiệm UI đăng nhập và gửi ID token với nonce do backend cấp.
- Email: cấu hình SMTP và ClientBaseUrl HTTPS. SMS/push: NotificationBridge:Endpoint/APIKey là cầu nối của đơn vị được chọn; backend chưa có tài khoản FCM/SMS thật. Cầu nối phải thực thi Idempotency-Key; trả 404/410 với push token không còn hợp lệ.
- Quét file: ClamAv:Enabled/Host/Port và clamd đang hoạt động. Chưa có scanner thì upload trả 503; không tự đánh dấu file sạch.
- Kê đơn: Business:PrescriptionsEnabled mặc định false. Cần phê duyệt D07, danh mục thật và PrescriptionSigning:DoctorThumbprints ánh xạ UUID bác sĩ sang chứng thư RSA có private key trong CurrentUser/My của tài khoản chạy API. Chữ ký kỹ thuật này không tự xác nhận tích hợp với hệ thống đơn thuốc chuyên ngành.
- Sàng lọc: Business:ScreeningEnabled mặc định false. Cần bộ câu hỏi, rule/test case và nội dung được chuyên môn duyệt; không đưa rule giả hoặc tự tạo chẩn đoán vào dữ liệu thật.
- Vận chuyển: Delivery:Mode=Simulation chỉ Development/Testing; production chặn chế độ này. Không có vận đơn thật được gửi đi.
- VietQR: tiếp tục mô phỏng, không có tài khoản nhận tiền thật.

## Các giới hạn vẫn cần chốt hoặc nghiệm thu

1. D03/D07/D08: quy tắc y khoa, phạm vi kê đơn và thời hạn lưu dữ liệu cần chủ thể có trách nhiệm quyết định. Yêu cầu xóa hiện có quy trình xử lý; không có tác vụ tự xóa hồ sơ/đơn/tiền theo thời hạn chưa được duyệt.
2. D04: lịch mặc định trả tại cơ sở. Không bật thanh toán trước cho lịch khi chưa có chính sách và provider tương ứng.
3. OAuth, SMTP, SMS/push, ClamAV và chứng thư đã có mã tích hợp/cấu hình nhưng chưa có thông tin dịch vụ thật để xác nhận end-to-end với nhà cung cấp.
4. Retry qua bridge có khóa idempotency và trạng thái giao từng kênh. SMTP không bảo đảm exactly-once khi tiến trình dừng ngay sau khi server đã nhận thư; nhà cung cấp cần hỗ trợ dedup nếu yêu cầu tuyệt đối.
5. UAT từng FR, kiểm tải/SLA, giám sát/cảnh báo production, quản lý khóa, chính sách lưu trữ và khôi phục dữ liệu thật vẫn cần nghiệm thu. Không dùng số test pass thay thế các điều kiện này.
6. Bản đồ trực quan, quyền thiết bị, cache/offline và điều hướng deep link thuộc frontend; backend cung cấp dữ liệu/quyền, không thực hiện hành vi UI.

## Chạy và kiểm tra

Chạy .\dev.cmd trong thư mục gốc, mở http://localhost:5080/swagger. Database PostgreSQL local là bbone tại localhost:5432. dev.cmd gọi PowerShell trực tiếp, nên không mở Notepad; script áp dụng migration trước khi chạy API.

Nhóm Swagger mới gồm Staff / Scheduling, Staff / Work, Admin / Returns, Admin / Inventory, Identity / External, Account / Security, Clinical / Prescriptions, Private attachments và Reports. Với thao tác giao dịch, nhập Idempotency-Key; dùng version mới nhất sau mỗi lần sửa.

Dùng .\backup.cmd để tạo database.dump, bản sao keyring và file riêng tư dưới .data/backups. Giữ các phần cùng nhau trong kho sao lưu được bảo vệ. Bản sao local không tự thay thế chiến lược backup production.

Luồng file: POST /api/v1/attachments/Return/{returnId} với multipart/form-data, trường file; GET /api/v1/attachments/{id} cần token và quyền hiện hành. Upload Clinical chỉ vào bản nháp của bác sĩ phụ trách.

Tham khảo kỹ thuật: [Google ID tokens](https://developers.google.com/identity/sign-in/web/backend-auth), [Apple identity verification](https://developer.apple.com/documentation/signinwithapple/verifying-a-user), [ClamAV INSTREAM](https://docs.clamav.net/manual/Usage/ClamdProtocol.html).
