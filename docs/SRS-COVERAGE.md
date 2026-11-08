# Đối chiếu SRS 1.1 với mã nguồn

Trạng thái là tự đánh giá phạm vi mã nguồn, không thay phê duyệt UAT. Có API không đồng nghĩa đáp ứng toàn bộ FR. Chưa có môi trường/provider thật hoặc quyết định D01–D11 thì không tuyên bố production ready.

| Yêu cầu | Tên | Mức thực hiện | Mã và phạm vi |
|---|---|---|---|
| FR-AUT-01 | Đăng ký tài khoản | Đã có luồng backend; cần UAT | IdentityService, ExternalLoginService, StaffInvitationService: mật khẩu, phiên/MFA, ID token/nonce, liên kết chủ động, mời nhân sự; OAuth cần client IDs. |
| FR-AUT-02 | Đăng nhập và phiên làm việc | Đã có luồng backend; cần UAT | IdentityService, ExternalLoginService, StaffInvitationService: mật khẩu, phiên/MFA, ID token/nonce, liên kết chủ động, mời nhân sự; OAuth cần client IDs. |
| FR-AUT-03 | Khôi phục và đổi mật khẩu | Đã có luồng backend; cần UAT | IdentityService, ExternalLoginService, StaffInvitationService: mật khẩu, phiên/MFA, ID token/nonce, liên kết chủ động, mời nhân sự; OAuth cần client IDs. |
| FR-AUT-04 | Đăng xuất và quản lý thiết bị | Đã có luồng backend; cần UAT | IdentityService, ExternalLoginService, StaffInvitationService: mật khẩu, phiên/MFA, ID token/nonce, liên kết chủ động, mời nhân sự; OAuth cần client IDs. |
| FR-AUT-05 | Đăng nhập Apple và Google | Mã tích hợp đã có; cần cấu hình dịch vụ | IdentityService, ExternalLoginService, StaffInvitationService: mật khẩu, phiên/MFA, ID token/nonce, liên kết chủ động, mời nhân sự; OAuth cần client IDs. |
| FR-HOM-01 | Trang chủ theo ngữ cảnh | Đã có luồng backend; cần UAT | HomeOverviewQueries dùng lại CatalogService/CareService; DiscoveryService quản trị banner/FAQ/thời hạn. |
| FR-SCR-01 | Khởi tạo và đồng ý sàng lọc | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-02 | Chọn vùng cơ thể | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-03 | Bộ câu hỏi có điều kiện | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-04 | Chấm kết quả theo phiên bản | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-05 | Hiển thị kết quả và giới hạn | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-06 | Tư vấn và tìm phòng khám từ kết quả | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-SCR-07 | Lịch sử và lưu kết quả | Engine đã có; chờ phê duyệt dữ liệu y khoa | ScreeningEngine/AnonymousScreeningService: nhánh, bỏ đáp án ẩn, consent, snapshot, claim; rule và chuyên môn cần duyệt. |
| FR-CLI-01 | Tìm kiếm và lọc phòng khám | Đã có luồng backend; cần UAT | DiscoveryService/ClinicProfileService: bộ lọc giao nhau, tọa độ/Haversine, sao đã duyệt, hồ sơ/ảnh/giờ làm; UI bản đồ ở frontend. |
| FR-CLI-02 | Vị trí và bản đồ | Đã có luồng backend; cần UAT | DiscoveryService/ClinicProfileService: bộ lọc giao nhau, tọa độ/Haversine, sao đã duyệt, hồ sơ/ảnh/giờ làm; UI bản đồ ở frontend. |
| FR-CLI-03 | Chi tiết cơ sở | Đã có luồng backend; cần UAT | DiscoveryService/ClinicProfileService: bộ lọc giao nhau, tọa độ/Haversine, sao đã duyệt, hồ sơ/ảnh/giờ làm; UI bản đồ ở frontend. |
| FR-BKG-01 | Chọn cơ sở và dịch vụ | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-02 | Ngày giờ và giữ sức chứa | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-03 | Thông tin và xem lại | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-04 | Tạo và xác nhận lịch | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-05 | Biên nhận và thanh toán lịch | Trả tại cơ sở; chưa bật trả trước | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-06 | Danh sách và chi tiết lịch | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-07 | Đổi và hủy lịch | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-BKG-08 | Nhắc lịch và đặt lại | Đã có luồng backend; cần UAT | BookingService/SchedulingService: hold, concurrency, đổi/hủy, lịch lặp, đóng ca, đặt tại quầy và phân công; lịch mặc định trả tại cơ sở. |
| FR-CAT-01 | Danh sách và lọc sản phẩm | Đã có luồng backend; cần UAT | CatalogService/StockBatchService: catalogue/review, lô/hạn dùng/cách ly, FEFO và tồn bán hợp lệ; không gộp thuốc vào sản phẩm. |
| FR-CAT-02 | Chi tiết sản phẩm | Đã có luồng backend; cần UAT | CatalogService/StockBatchService: catalogue/review, lô/hạn dùng/cách ly, FEFO và tồn bán hợp lệ; không gộp thuốc vào sản phẩm. |
| FR-CAT-03 | Đánh giá sản phẩm và cơ sở | Đã có luồng backend; cần UAT | CatalogService/StockBatchService: catalogue/review, lô/hạn dùng/cách ly, FEFO và tồn bán hợp lệ; không gộp thuốc vào sản phẩm. |
| FR-CRT-01 | Thêm sửa xóa giỏ hàng | Đã có luồng backend; cần UAT | CommerceService: giỏ dùng chung, merge/idempotency, batch sản phẩm và kiểm lô còn hạn; giỏ khách ở frontend. |
| FR-CRT-02 | Đồng bộ và gộp giỏ | Đã có luồng backend; cần UAT | CommerceService: giỏ dùng chung, merge/idempotency, batch sản phẩm và kiểm lô còn hạn; giỏ khách ở frontend. |
| FR-ORD-01 | Thông tin giao nhận và báo giá | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-02 | Ưu đãi và số tiền | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-03 | Tạo đơn và giữ tồn | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-04 | Thanh toán và kiểm chứng kết quả | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-05 | Tra cứu và theo dõi đơn | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-06 | Hủy đơn và xử lý giao thất bại | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-07 | Đổi trả và hoàn tiền | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-ORD-08 | Đối soát và xử lý ngoại lệ | Đã có luồng backend; cần UAT | CommerceService/ReturnsService/ManualRefundService: COD và VietQR mô phỏng, đổi trả từng dòng, tồn/tiền tách biệt, chứng từ hoàn COD; không có ngân hàng thật. |
| FR-CMS-01 | Danh sách kiến thức | Đã có luồng backend; cần UAT | PublishingService/CareService: nháp/duyệt, bản thay thế giữ slug, tài liệu tham khảo, hẹn giờ và NeedsReview khi xung đột. |
| FR-CMS-02 | Bài viết chi tiết | Đã có luồng backend; cần UAT | PublishingService/CareService: nháp/duyệt, bản thay thế giữ slug, tài liệu tham khảo, hẹn giờ và NeedsReview khi xung đột. |
| FR-ACC-01 | Hồ sơ cá nhân và địa chỉ | Đã có luồng backend; cần UAT | AccountSecurityService: contact chờ xác minh, tự khai riêng, xuất dữ liệu có reauthentication, đóng tài khoản/thu hồi; xóa theo quy trình lưu trữ được duyệt. |
| FR-ACC-02 | Hồ sơ sức khỏe của tôi | Đã có luồng backend; cần UAT | AccountSecurityService: contact chờ xác minh, tự khai riêng, xuất dữ liệu có reauthentication, đóng tài khoản/thu hồi; xóa theo quy trình lưu trữ được duyệt. |
| FR-ACC-03 | Yêu thích | Đã có luồng backend; cần UAT | AccountSecurityService: contact chờ xác minh, tự khai riêng, xuất dữ liệu có reauthentication, đóng tài khoản/thu hồi; xóa theo quy trình lưu trữ được duyệt. |
| FR-ACC-04 | Quyền dữ liệu và hỗ trợ | Xuất/đóng và quy trình yêu cầu đã có; retention cần chốt | AccountSecurityService: contact chờ xác minh, tự khai riêng, xuất dữ liệu có reauthentication, đóng tài khoản/thu hồi; xóa theo quy trình lưu trữ được duyệt. |
| FR-STF-01 | Tổng quan công việc tại cơ sở | Đã có luồng backend; cần UAT | SchedulingService/StaffWorkService: tổng quan, lịch lặp/ngày nghỉ, tại quầy, phân công, tiếp đón, ghi chú sự kiện và thông báo. |
| FR-STF-02 | Lịch làm việc và điều phối | Đã có luồng backend; cần UAT | SchedulingService/StaffWorkService: tổng quan, lịch lặp/ngày nghỉ, tại quầy, phân công, tiếp đón, ghi chú sự kiện và thông báo. |
| FR-STF-03 | Tiếp đón và trạng thái khám | Đã có luồng backend; cần UAT | SchedulingService/StaffWorkService: tổng quan, lịch lặp/ngày nghỉ, tại quầy, phân công, tiếp đón, ghi chú sự kiện và thông báo. |
| FR-STF-04 | Ghi chú và thông báo thay đổi | Đã có luồng backend; cần UAT | SchedulingService/StaffWorkService: tổng quan, lịch lặp/ngày nghỉ, tại quầy, phân công, tiếp đón, ghi chú sự kiện và thông báo. |
| FR-MED-01 | Tìm và nhận diện bệnh nhân | Đã có luồng backend; cần UAT | CareService/PrescriptionService: hồ sơ nháp/chốt/phụ lục, danh mục thuốc, snapshot và ký chứng thư; kê đơn cần D07 và chứng thư, mặc định tắt. |
| FR-MED-02 | Tổng quan và lịch sử khám | Đã có luồng backend; cần UAT | CareService/PrescriptionService: hồ sơ nháp/chốt/phụ lục, danh mục thuốc, snapshot và ký chứng thư; kê đơn cần D07 và chứng thư, mặc định tắt. |
| FR-MED-03 | Chẩn đoán và ghi nhận lần khám | Đã có luồng backend; cần UAT | CareService/PrescriptionService: hồ sơ nháp/chốt/phụ lục, danh mục thuốc, snapshot và ký chứng thư; kê đơn cần D07 và chứng thư, mặc định tắt. |
| FR-MED-04 | Đơn thuốc và kết thúc hồ sơ | Mã đã có; mặc định tắt, chờ D07 và chứng thư | CareService/PrescriptionService: hồ sơ nháp/chốt/phụ lục, danh mục thuốc, snapshot và ký chứng thư; kê đơn cần D07 và chứng thư, mặc định tắt. |
| FR-ADM-01 | Người dùng vai trò và phạm vi | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-02 | Cơ sở dịch vụ và lịch khả dụng | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-03 | Sản phẩm giá tồn và ưu đãi | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-04 | Xử lý đơn và hoàn tiền | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-05 | Nội dung và cấu hình sàng lọc | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-06 | Cấu hình nghiệp vụ và tích hợp | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-07 | Nhật ký và công việc thất bại | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-08 | Danh sách và chi tiết giao hàng | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-09 | Tạo vận đơn và cập nhật trạng thái | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-10 | Giao lại hoàn hàng và hiệu chỉnh | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-ADM-11 | Đồng bộ hãng vận chuyển và thông báo | Đã có luồng backend; cần UAT | AdminService và các module mở rộng: mời/phân quyền/phạm vi, audit trước/sau, kho/lô, lịch/giá/cấu hình, giao hàng mô phỏng/thủ công. |
| FR-RPT-01 | Báo cáo cơ sở | Đã có luồng backend; cần UAT | ReportingService: kỳ/cơ sở/dịch vụ/bác sĩ, thời gian chờ, tiền thu/hoàn/net và CSV riêng quyền Export; định nghĩa tài chính cần nghiệm thu. |
| FR-RPT-02 | Dashboard hệ thống và chỉ số | Đã có luồng backend; cần UAT | ReportingService: kỳ/cơ sở/dịch vụ/bác sĩ, thời gian chờ, tiền thu/hoàn/net và CSV riêng quyền Export; định nghĩa tài chính cần nghiệm thu. |
| FR-NTF-01 | Thông báo giao dịch đa kênh | Mã tích hợp đã có; cần cấu hình dịch vụ | NotificationSettingsService/TransactionalMessageDispatcher: inbox, consent, thiết bị gắn phiên, outbox/kênh, SMTP/bridge; cần thông tin provider. |
| FR-NTF-02 | Trung tâm thông báo | Mã tích hợp đã có; cần cấu hình dịch vụ | NotificationSettingsService/TransactionalMessageDispatcher: inbox, consent, thiết bị gắn phiên, outbox/kênh, SMTP/bridge; cần thông tin provider. |
| FR-NTF-03 | Tùy chọn nhận tin | Mã tích hợp đã có; cần cấu hình dịch vụ | NotificationSettingsService/TransactionalMessageDispatcher: inbox, consent, thiết bị gắn phiên, outbox/kênh, SMTP/bridge; cần thông tin provider. |
| FR-MOB-01 | Splash onboarding và khởi tạo | Đã có luồng backend; cần UAT | DiscoveryService bootstrap min/latest version; session, idempotency, device tokens và object permissions; UI/offline/deep link thuộc frontend. |
| FR-MOB-02 | Deep link và quay lại thanh toán | Đã có luồng backend; cần UAT | DiscoveryService bootstrap min/latest version; session, idempotency, device tokens và object permissions; UI/offline/deep link thuộc frontend. |
| FR-MOB-03 | Mạng yếu và đồng bộ | Đã có luồng backend; cần UAT | DiscoveryService bootstrap min/latest version; session, idempotency, device tokens và object permissions; UI/offline/deep link thuộc frontend. |
| FR-MOB-04 | Quyền thiết bị và cập nhật | Đã có luồng backend; cần UAT | DiscoveryService bootstrap min/latest version; session, idempotency, device tokens và object permissions; UI/offline/deep link thuộc frontend. |


## Trạng thái hiện tại

Đọc [phạm vi triển khai và điều kiện còn lại](SRS-IMPLEMENTATION-STATUS.md) cùng SRS gốc. Mã có sẵn không đồng nghĩa đã cấu hình nhà cung cấp, có dữ liệu y khoa được duyệt hoặc đã nghiệm thu production. VietQR và vận chuyển chỉ mô phỏng theo yêu cầu. Chính sách retention/xóa hồ sơ và trả trước cho lịch chưa được chốt.

