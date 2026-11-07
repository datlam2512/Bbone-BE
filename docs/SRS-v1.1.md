# BBONE 2.0 Đặc tả yêu cầu phần mềm

BBONE 2.0

Đặc tả yêu cầu phần mềm

Website khách hàng cổng nhân viên quản trị và ứng dụng di động

Phiên bản 1.1   |   Ngày 08 tháng 11 năm 2026

Trạng thái Đề xuất nghiệp vụ để rà soát và phê duyệt

Tài liệu xác định hành vi cần có của nền tảng BBONE trước khi thiết kế chi tiết và phát triển. Phạm vi gồm sàng lọc sức khỏe cơ xương khớp, tìm phòng khám, đặt lịch, mua sản phẩm, kiến thức sức khỏe, hồ sơ cá nhân và vận hành phòng khám. Nhóm sản phẩm dùng tài liệu để chốt phạm vi; thiết kế, phát triển và kiểm thử dùng mã yêu cầu để truy vết và nghiệm thu.

Các màn hình trong ảnh là nguồn xác định ý định sản phẩm. Các quy tắc vận hành, thuật toán chuyên môn, tích hợp và chỉ tiêu chất lượng dưới đây là đề xuất cần được chủ sản phẩm cùng các bên có trách nhiệm xác nhận trước khi trở thành baseline triển khai.

| Thuộc tính | Giá trị |
|---|---|
| Mã tài liệu | BBONE SRS 1.1 |
| Chủ sở hữu đề xuất | Product Owner BBONE |
| Người rà soát | BA, UX, trưởng phòng khám, chuyên môn y khoa, kỹ thuật, QA, vận hành và phụ trách dữ liệu |
| Kết quả cần đạt | Phê duyệt phạm vi, quy tắc, tiêu chí nghiệm thu và các quyết định chặn triển khai |
| Nguồn tham chiếu | Ảnh tổng quan BBONE 2.0 do người yêu cầu cung cấp trong chat |
| Phạm vi xác minh | Phân tích ảnh tham chiếu; chưa kiểm chứng cấu trúc các trang trong file Figma |

### Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi |
|---|---|---|
| 1.0 | 07/11/2026 | Thiết lập SRS đầy đủ từ ảnh giao diện và các nghiệp vụ bổ sung cần thiết |
| 1.1 | 08/11/2026 | Bổ sung quản trị tình trạng giao hàng theo yêu cầu người dùng: màn hình, quyền, chuyển trạng thái, dữ liệu, đồng bộ và UAT |

## Mục lục

1 Mục tiêu và quy ước

2 Phạm vi và nguồn yêu cầu

3 Vai trò và phân quyền

4 Danh mục màn hình

5 Luồng nghiệp vụ và trạng thái

6 Yêu cầu chức năng

7 Quy tắc nghiệp vụ

8 Mô hình dữ liệu và kiểm tra đầu vào

9 Giao diện ngoài và tích hợp

10 Yêu cầu phi chức năng

11 Truy vết và nghiệm thu

12 Kế hoạch phát hành và điều kiện sẵn sàng

13 Giả định rủi ro và quyết định cần chốt

Tra cứu bằng mã SCR cho màn hình, FR cho chức năng, BR cho quy tắc, NFR cho chất lượng và UAT cho kịch bản nghiệm thu. Các tiêu đề được đặt theo cấu trúc Heading để có thể điều hướng trong Word.

## 1 Mục tiêu và quy ước

### 1 1 Mục tiêu sản phẩm

• Giúp người dùng tiếp cận thông tin sức khỏe cơ xương khớp, thực hiện sàng lọc tham khảo và tìm cơ sở phù hợp.

• Giảm thao tác đặt lịch và mua hàng qua các kênh rời rạc; cung cấp lịch sử thống nhất giữa website và app.

• Hỗ trợ nhân viên quản lý lịch, tiếp đón và hồ sơ theo phạm vi phòng khám; cung cấp quản trị danh mục, nội dung và báo cáo.

### 1 2 Quy ước yêu cầu

| Ký hiệu | Ý nghĩa |
|---|---|
| Quan sát | Có màn hình, thành phần hoặc mục sitemap thể hiện trực tiếp trong ảnh. |
| Suy ra | Chức năng cần để hoàn tất hành trình trong ảnh nhưng chưa có mô tả hành vi. |
| Đề xuất | Bổ sung nghiệp vụ, chất lượng hoặc vận hành để sản phẩm triển khai được; chưa phải cam kết đã được duyệt. |
| P0 | Bắt buộc cho bản phát hành cơ sở được đề xuất. |
| P1 | Cần cho bản đầy đủ; có thể tách sau P0 nếu chủ sản phẩm chấp thuận. |
| P2 | Mở rộng tương lai, không đưa vào nghiệm thu bản cơ sở. |
| Hệ thống phải | Yêu cầu có thể kiểm chứng; trở thành bắt buộc sau phê duyệt baseline. |
| TBD | Chưa chốt; không tự xem là đã có chính sách, nhà cung cấp hoặc thuật toán. |

### 1 3 Thuật ngữ

| Thuật ngữ | Định nghĩa |
|---|---|
| Sàng lọc | Bộ câu hỏi và kết quả tham khảo theo quy tắc được chuyên môn phê duyệt; không phải chẩn đoán. |
| Slot | Khoảng thời gian có sức chứa xác định của một dịch vụ tại một cơ sở và tài nguyên được phân công. |
| Giữ chỗ | Khóa tạm sức chứa lịch hoặc tồn kho trong thời hạn hữu hạn trước khi xác nhận. |
| Hồ sơ sức khỏe | Thông tin người bệnh, lần khám, chẩn đoán và đơn thuốc do nhân sự có thẩm quyền tạo; tách với kết quả tự sàng lọc. |
| Snapshot | Bản chụp dữ liệu tại thời điểm giao dịch để lịch sử không đổi khi danh mục được cập nhật. |
| Idempotency | Nhiều lần gửi cùng một yêu cầu giao dịch chỉ tạo một kết quả nghiệp vụ. |
| Tenant và cơ sở | Đơn vị sở hữu dữ liệu và chi nhánh vận hành. Đề xuất một đơn vị BBONE có nhiều cơ sở; mô hình đa đơn vị độc lập là TBD. |

## 2 Phạm vi và nguồn yêu cầu

### 2 1 Phạm vi chức năng

| Nhóm | Bao gồm | Ranh giới |
|---|---|---|
| Khách hàng web và app | Trang chủ, sàng lọc, kết quả, phòng khám, lịch khám, sản phẩm, giỏ hàng, thanh toán, kiến thức, tài khoản | Dùng chung tài khoản và quy tắc nghiệp vụ; app có onboarding và thông báo push. |
| Nhân viên | Tổng quan, lịch, tiếp đón, bệnh nhân, hồ sơ, báo cáo theo quyền | Nhân viên tiếp đón không được tự kê đơn hoặc duyệt chẩn đoán. |
| Chuyên môn | Xem lần khám được phân công, cập nhật chẩn đoán, đơn thuốc và hoàn tất hồ sơ | Vai trò bác sĩ được suy ra từ tab chẩn đoán và đơn thuốc; cần chốt phạm vi pháp lý và tích hợp. |
| Quản trị | Người dùng, phòng khám, dịch vụ, sản phẩm, đơn hàng, nội dung, báo cáo, cấu hình | Quyền quản trị hệ thống không mặc nhiên cấp quyền đọc toàn bộ dữ liệu y tế. |
| Vận hành chung | Phân quyền, nhật ký, thông báo, xử lý sự cố và đối soát | Cần giao diện cho trường hợp tích hợp lỗi và tác vụ thất bại. |

### 2 2 Ngoài phạm vi cơ sở

• Khám từ xa trực tiếp bằng video, chat bác sĩ theo thời gian thực, cấp cứu và tự động chẩn đoán bằng AI.

• Đọc ảnh X quang, PACS, kết nối thiết bị IoT, dữ liệu bảo hiểm, thanh toán bảo hiểm và liên thông bệnh viện.

• Marketplace nhiều người bán, đấu nối kho ERP đầy đủ, tích điểm, hội viên và subscription định kỳ.

• Quản lý người phụ thuộc và đặt thay cho người khác: P2 cho đến khi chốt cơ chế đại diện và đồng ý xử lý dữ liệu.

• Tự động xuất hóa đơn điện tử, chữ ký số đơn thuốc và vận chuyển nhiều kiện: chỉ triển khai khi có yêu cầu và nhà cung cấp được duyệt.

### 2 3 Bản chất tài liệu

Ảnh thể hiện bố cục và định hướng thương hiệu, không xác định được công thức chấm điểm, giá thực tế, số lượng tồn, điều kiện đổi trả, chính sách hủy lịch hoặc SLA. Các số tiền, đánh giá, tên bệnh và thống kê trong ảnh là dữ liệu minh họa, không được dùng làm dữ liệu vận hành. Không có kết luận về tuân thủ pháp luật hoặc hiệu quả y khoa trong tài liệu này; yêu cầu tuân thủ sẽ được xác lập bởi bên phụ trách trước khi phát hành.

## 3 Vai trò và phân quyền

| Vai trò | Phạm vi dữ liệu | Quyền chính |
|---|---|---|
| Khách vãng lai | Nội dung công khai và giỏ hàng tạm | Xem, tìm kiếm, sàng lọc ẩn danh; phải đăng nhập trước khi xác nhận lịch hoặc đơn. |
| Khách hàng | Tài khoản và giao dịch của chính mình | Quản lý hồ sơ, lịch, đơn, yêu thích, đồng ý dữ liệu; chỉ xem hồ sơ chuyên môn đã được cho phép công bố. |
| Lễ tân | Cơ sở được phân công | Quản lý lịch, check in, thông tin liên hệ cần thiết; không xem chi tiết chẩn đoán nếu không có quyền riêng. |
| Bác sĩ hoặc chuyên môn | Lần khám được phân công tại cơ sở được cấp quyền | Xem dữ liệu phục vụ khám; lập và ký xác nhận hồ sơ theo chính sách được duyệt. |
| Quản lý cơ sở | Cơ sở được quản lý | Lịch, phân công, danh mục dịch vụ và báo cáo; quyền dữ liệu y tế cấp riêng. |
| Vận hành thương mại | Đơn hàng và kho được giao | Xử lý đơn, giao hàng, đề nghị hoàn; không truy cập hồ sơ y tế. |
| Biên tập và người duyệt | Nội dung được giao | Soạn và duyệt xuất bản theo phân tách trách nhiệm. |
| Quản trị hệ thống | Cấu hình và quyền hệ thống | Tạo tài khoản nội bộ, phân quyền, danh mục và tích hợp; không mặc định xem hồ sơ chuyên môn. |
| Tài chính hoặc quyền đối soát | Thanh toán và hoàn tiền | Đối soát, duyệt hoàn theo hạn mức; không sửa kết quả thanh toán thành công thủ công. |

### 3 1 Ma trận quyền tối thiểu

| Tài nguyên hoặc hành động | Khách hàng | Lễ tân | Bác sĩ | Vận hành | Admin |
|---|---|---|---|---|---|
| Hồ sơ cá nhân | Của mình | Liên hệ tại cơ sở | Liên quan lần khám | Giao nhận đơn | Theo quyền hỗ trợ |
| Kết quả tự sàng lọc | Của mình | Không mặc định | Khi có quyền và đồng ý | Không | Không mặc định |
| Lịch khám | Của mình | Cơ sở | Được phân công | Không | Theo cơ sở |
| Chẩn đoán và đơn thuốc | Bản đã công bố | Không sửa | Tạo và chốt theo quyền | Không | Không mặc định |
| Đơn hàng | Của mình | Không | Không | Được giao | Theo quyền |
| Giao hàng và vận đơn | Chỉ xem đơn của mình | Không mặc định | Không | Xem/cập nhật theo phạm vi | Quyền giao hàng riêng |
| Hiệu chỉnh giao hàng | Không | Không | Không | Chỉ người có quyền ngoại lệ | Chỉ khi được cấp quyền |
| Hoàn tiền | Gửi yêu cầu | Đề nghị lịch | Không | Đề nghị đơn | Duyệt khi có quyền |
| Vai trò và cấu hình | Không | Không | Không | Không | Quản trị được cấp |
| Xuất dữ liệu | Của mình theo quy trình | Báo cáo giới hạn | Theo quy trình | Báo cáo đơn | Quyền xuất riêng |

Mọi truy cập được kiểm tra ở máy chủ theo danh tính, vai trò, cơ sở và quyền trên đối tượng. Ẩn nút ở giao diện không thay thế kiểm soát quyền. Đổi ID của lịch, đơn hoặc hồ sơ không được truy cập được dữ liệu người khác. Người dùng có nhiều vai trò phải chọn ngữ cảnh làm việc; chuyển cơ sở phải tải lại dữ liệu và quyền.

## 4 Danh mục màn hình

Mã màn hình chuẩn được gán lại vì ảnh có nhãn số bị trùng hoặc không theo thứ tự. “Bổ sung” là màn hình cần có để hoàn tất sitemap hoặc xử lý giao dịch, chưa được thể hiện đầy đủ trong ảnh.

| Mã | Kênh | Màn hình | Căn cứ | Chức năng |
|---|---|---|---|---|
| SCR-W01 | Web | Trang chủ | Ảnh 01 | FR-HOM-01 |
| SCR-W02 | Web | Chọn vùng cơ thể và câu hỏi | Ảnh 02 | FR-SCR-01 đến 04 |
| SCR-W03 | Web | Kết quả và tư vấn tham khảo | Ảnh kết quả | FR-SCR-05 đến 07 |
| SCR-W04 | Web | Tìm phòng khám và bản đồ | Ảnh tìm phòng khám | FR-CLI-01 đến 02 |
| SCR-W05 | Web | Chi tiết phòng khám | Sitemap bổ sung | FR-CLI-03 |
| SCR-W06 | Web | Đặt lịch năm bước | Ảnh 05 | FR-BKG-01 đến 04 |
| SCR-W07 | Web | Xác nhận và chi tiết lịch | Bổ sung | FR-BKG-05 đến 08 |
| SCR-W08 | Web | Danh sách sản phẩm | Ảnh 06 | FR-CAT-01 |
| SCR-W09 | Web | Chi tiết sản phẩm | Ảnh 07 | FR-CAT-02 đến 03 |
| SCR-W10 | Web | Giỏ hàng | Ảnh 08 | FR-CRT-01 đến 02 |
| SCR-W11 | Web | Thanh toán và kết quả | Ảnh 09 và bổ sung | FR-ORD-01 đến 04 |
| SCR-W12 | Web | Đơn hàng và theo dõi | Sitemap bổ sung | FR-ORD-05 đến 08 |
| SCR-W13 | Web | Kiến thức và bài viết | Ảnh 10 và sitemap | FR-CMS-01 đến 02 |
| SCR-W14 | Web | Đăng nhập đăng ký khôi phục | Bổ sung | FR-AUT-01 đến 05 |
| SCR-W15 | Web | Tài khoản hồ sơ yêu thích | Sitemap bổ sung | FR-ACC-01 đến 04 |
| SCR-S01 | Nội bộ | Tổng quan cơ sở | Menu ảnh | FR-STF-01 |
| SCR-S02 | Nội bộ | Lịch khám và tiếp đón | Ảnh 11 | FR-STF-02 đến 04 |
| SCR-S03 | Nội bộ | Danh sách và hồ sơ bệnh nhân | Ảnh 12 | FR-MED-01 đến 04 |
| SCR-S04 | Nội bộ | Báo cáo cơ sở | Menu ảnh | FR-RPT-01 |
| SCR-A01 | Admin | Dashboard tổng quan | Ảnh 13 | FR-RPT-02 |
| SCR-A02 | Admin | Người dùng và phân quyền | Menu ảnh | FR-ADM-01 |
| SCR-A03 | Admin | Phòng khám dịch vụ lịch | Menu ảnh | FR-ADM-02 |
| SCR-A04 | Admin | Sản phẩm tồn kho | Menu ảnh | FR-ADM-03 |
| SCR-A05 | Admin | Đơn hàng thanh toán hoàn | Menu ảnh | FR-ADM-04 |
| SCR-A06 | Admin | Nội dung và quy tắc sàng lọc | Bổ sung | FR-ADM-05 |
| SCR-A08 | Admin | Quản lý giao hàng và chi tiết vận đơn | Yêu cầu bổ sung ngày 08/11/2026 | FR-ADM-08 đến 11 |
| SCR-A07 | Admin | Cấu hình nhật ký tích hợp | Menu ảnh và bổ sung | FR-ADM-06 đến 07 |
| SCR-M01 | App | Splash | Ảnh 14 | FR-MOB-01 |
| SCR-M02 | App | Onboarding | Ảnh 15 | FR-MOB-01 |
| SCR-M03 | App | Đăng nhập và đăng ký | Ảnh 16 | FR-AUT-01 đến 05 |
| SCR-M04 | App | Trang chủ | Ảnh 17 | FR-HOM-01 |
| SCR-M05 | App | Sàng lọc và chọn cơ thể | Ảnh 18 | FR-SCR-01 đến 04 |
| SCR-M06 | App | Kết quả sàng lọc | Ảnh 19 | FR-SCR-05 đến 07 |
| SCR-M07 | App | Đặt lịch và chọn giờ | Ảnh 20 | FR-BKG-01 đến 05 |
| SCR-M08 | App | Lịch hẹn sắp tới và đã khám | Ảnh 21 | FR-BKG-06 đến 08 |
| SCR-M09 | App | Đơn hàng của tôi | Ảnh 22 | FR-ORD-05 |
| SCR-M10 | App | Cá nhân | Ảnh 23 | FR-ACC-01 đến 04 |
| SCR-M11 | App | Phòng khám và chi tiết | Bổ sung | FR-CLI-01 đến 03 |
| SCR-M12 | App | Sản phẩm giỏ hàng checkout | Bổ sung | FR-CAT và FR-CRT và FR-ORD |
| SCR-M13 | App | Bài viết và yêu thích | Bổ sung | FR-CMS và FR-ACC-03 |
| SCR-M14 | App | Thông báo và cài đặt | Bổ sung | FR-NTF-01 đến 03 và FR-MOB-02 đến 04 |

### 4 1 Hợp đồng trải nghiệm chung

• Website khách hàng có điều hướng Trang chủ, Dịch vụ, Phòng khám, Sản phẩm, Kiến thức, giỏ hàng và tài khoản. App có các tab chính Trang chủ, Khám phá, Lịch hẹn, Cá nhân; mục Khám phá chứa sản phẩm, phòng khám và kiến thức. Cấu trúc tab cuối cùng cần UX xác nhận.

• Mỗi danh sách có trạng thái đang tải, có dữ liệu, không có dữ liệu, lỗi và thử lại; tìm kiếm không có kết quả phải cho phép xóa bộ lọc.

• Mọi form hiển thị lỗi sát trường và giữ giá trị hợp lệ khi gửi thất bại; thao tác tạo giao dịch có trạng thái đang xử lý và chống bấm lặp.

• Hủy lịch, hủy đơn, xóa địa chỉ và đổi thông tin liên hệ cần xác nhận kèm hậu quả; không mất dữ liệu form khi quay lại bước trước.

• Dữ liệu y tế, giá và hướng dẫn trong giao diện phải đến từ nội dung đã duyệt; không dùng dữ liệu minh họa trong ảnh cho production.

## 5 Luồng nghiệp vụ và trạng thái

### 5 1 Sàng lọc và chuyển sang đặt lịch

Người dùng mở kiểm tra sức khỏe → đọc mục đích và đồng ý xử lý dữ liệu → chọn vùng cơ thể hoặc lựa chọn khác → trả lời bộ câu hỏi tương ứng → kiểm tra câu bắt buộc → hệ thống đánh giá bằng bộ quy tắc đã duyệt → hiển thị mức độ tham khảo, lý do và hướng hành động → người dùng xem chi tiết hoặc tìm phòng khám. Nếu đăng nhập, chỉ lưu kết quả khi có đồng ý phù hợp; kết quả ẩn danh không được tự gắn vào tài khoản khi chưa xác nhận.

Nhánh ngoại lệ: bộ quy tắc không sẵn có hoặc không đủ dữ liệu thì không đoán kết quả; hiển thị chưa thể đánh giá và lựa chọn tìm cơ sở. Nếu có câu trả lời khớp cảnh báo chuyên môn, ưu tiên hướng dẫn đã duyệt và không cho diễn giải thành chẩn đoán chắc chắn. Nội dung cảnh báo, ngưỡng và lời khuyên là quyết định chuyên môn D03.

### 5 2 Đặt lịch năm bước

Chọn phòng khám → chọn dịch vụ → chọn ngày giờ → nhập hoặc xác nhận thông tin → xem lại và xác nhận. Nếu yêu cầu thanh toán trước được bật, bước cuối chuyển sang thanh toán và chỉ báo xác nhận khi thỏa chính sách. Người dùng có thể quay lại; đổi cơ sở hoặc dịch vụ phải vô hiệu hóa slot không còn phù hợp. Hệ thống kiểm tra lại sức chứa ở máy chủ trước khi tạo lịch.

| Trạng thái lịch | Chuyển tiếp hợp lệ | Điều kiện và tác nhân |
|---|---|---|
| HOLD giữ chỗ tạm | PENDING hoặc CONFIRMED hoặc EXPIRED | Máy chủ giữ sức chứa; hết TTL phải giải phóng. HOLD là tài nguyên tạm, chưa phải lịch được xác nhận. |
| PENDING chờ xác nhận | CONFIRMED hoặc CANCELLED hoặc EXPIRED | Áp dụng khi cần cơ sở duyệt hoặc chờ thanh toán; có thời hạn quyết định. |
| CONFIRMED đã xác nhận | CHECKED_IN hoặc CANCELLED hoặc NO_SHOW | Lễ tân tiếp đón; khách hủy trong hạn; đánh dấu vắng theo chính sách. |
| CHECKED_IN đã tiếp đón | IN_PROGRESS hoặc CANCELLED | Bắt đầu khám hoặc hủy bởi nhân viên được quyền kèm lý do. |
| IN_PROGRESS đang khám | COMPLETED | Bác sĩ hoàn tất theo điều kiện hồ sơ; không cho khách tự hủy. |
| COMPLETED đã khám | Không quay về trạng thái cũ | Bổ sung hồ sơ bằng phiên bản mới, không ghi đè lịch sử. |
| CANCELLED hoặc EXPIRED hoặc NO_SHOW | Không khôi phục trực tiếp | Tạo lịch mới khi đặt lại; giữ liên kết lịch gốc nếu có. |

Đổi lịch tạo lần giữ slot mới, kiểm tra và chuyển slot trong cùng một giao dịch; slot cũ chỉ được nhả khi chuyển thành công. Lịch giữ nguyên mã và có lịch sử đổi. Hai yêu cầu đổi/hủy đồng thời phải kiểm tra phiên bản và trả lỗi xung đột khi dữ liệu đã đổi.

### 5 3 Mua sản phẩm và thanh toán

Xem sản phẩm → chọn SKU và số lượng → giỏ hàng → nhập địa chỉ → kiểm tra khả năng giao → tính lại tiền và mã ưu đãi → chọn phương thức thanh toán → tạo đơn có mã duy nhất → nhận kết quả từ máy chủ hoặc cổng thanh toán → xác nhận đơn → xử lý và giao → hoàn tất. Trạng thái đơn, giao hàng và tiền được quản lý tách biệt.

| Đối tượng | Trạng thái | Nguyên tắc |
|---|---|---|
| Đơn hàng | PENDING_PAYMENT, CONFIRMED, PROCESSING, SHIPPED, DELIVERED, COMPLETED, CANCELLED | COD có thể vào CONFIRMED với tiền chưa thu. Đơn đã giao cho vận chuyển không chuyển trực tiếp sang CANCELLED. |
| Thanh toán | UNPAID, PENDING, PAID, FAILED, EXPIRED, PARTIALLY_REFUNDED, REFUNDED | Chỉ kết quả đã kiểm chứng từ cổng hoặc đối soát được phép cập nhật; màn hình quay về từ cổng không đủ chứng minh đã trả. |
| Giao hàng | NOT_READY, READY, HANDED_OVER, IN_TRANSIT, OUT_FOR_DELIVERY, DELIVERED, DELIVERY_FAILED, RETURNING, RETURNED, CANCELLED | Giao thất bại không tự động đồng nghĩa đã hoàn tiền; xử lý giao lại hoặc hoàn hàng. |
| Yêu cầu hoàn | REQUESTED, APPROVED, REJECTED, PROCESSING, SUCCEEDED, FAILED | Chỉ SUCCEEDED mới làm giảm số dư thanh toán; lỗi có thể thử lại với cùng mã chống lặp. |

Nếu khách đóng app hoặc mất mạng sau trả tiền, hệ thống vẫn nhận callback; khi mở lại phải truy vấn giao dịch hiện có. Thanh toán thành công sau khi đơn hoặc lịch đã hết hạn phải vào hàng đợi ngoại lệ để đối soát và hoàn hoặc xác nhận lại theo chính sách, không tự cấp thêm tồn hoặc sức chứa.

### 5 3 1 Quản trị tình trạng giao hàng

Admin hoặc nhân viên vận hành có quyền mở Đơn hàng → Giao hàng, lọc danh sách → mở vận đơn → tạo hoặc gán đơn vị vận chuyển, mã vận đơn và ngày giao dự kiến → xác nhận sẵn sàng → ghi nhận bàn giao → theo dõi vận chuyển và phát hàng → ghi nhận giao thành công hoặc giao thất bại → xử lý giao lại hoặc hoàn hàng. Thay đổi hợp lệ đồng bộ sang chi tiết đơn của khách trên web/app và phát sự kiện thông báo tương ứng.

Đề xuất baseline: một đơn hàng có tối đa một vận đơn hoạt động tại một thời điểm. Có thể tạo vận đơn thay thế khi vận đơn cũ đã hủy hoặc hoàn về, lưu liên kết thay thế và giữ toàn bộ lịch sử. Giao nhiều kiện hoặc giao từng phần vẫn ngoài phạm vi cơ sở và phải có yêu cầu thay đổi riêng. Tạo vận đơn thay thế không tự xuất kho hoặc giữ tồn lần nữa; vận hành kiểm tra hàng thực tế và ghi movement có tham chiếu theo BR-07.

| Mã trạng thái | Nhãn hiển thị | Chuyển tiếp hợp lệ và điều kiện |
|---|---|---|
| NOT_READY | Chưa chuẩn bị | READY sau khi đơn đủ điều kiện xử lý và hàng đã được chuẩn bị; CANCELLED khi hủy hợp lệ trước bàn giao. |
| READY | Chờ bàn giao | HANDED_OVER khi có xác nhận bàn giao; CANCELLED trước bàn giao; quay NOT_READY chỉ khi chưa bàn giao, có lý do và quyền. |
| HANDED_OVER | Đã bàn giao vận chuyển | IN_TRANSIT; DELIVERY_FAILED nếu hãng xác nhận sự cố; RETURNING nếu có quyết định hoàn. Từ đây không hủy vận đơn bằng thao tác hủy trước giao. |
| IN_TRANSIT | Đang vận chuyển | OUT_FOR_DELIVERY, DELIVERY_FAILED hoặc RETURNING theo sự kiện hợp lệ. |
| OUT_FOR_DELIVERY | Đang giao cho khách | DELIVERED khi có bằng chứng giao; DELIVERY_FAILED khi không phát được; RETURNING khi có xác nhận chuyển hoàn. |
| DELIVERY_FAILED | Giao thất bại | OUT_FOR_DELIVERY nếu phát lại từ bưu cục phát, IN_TRANSIT nếu cần luân chuyển tiếp, hoặc RETURNING khi quyết định hoàn. Mỗi lần thất bại ghi nguyên nhân và số lần giao. |
| RETURNING | Đang hoàn về | RETURNED khi kho xác nhận nhận lại và kiểm tra hàng. Không nhập tồn khả dụng chỉ vì hãng báo đang hoàn. |
| RETURNED | Đã hoàn về | Kết thúc vận đơn. Nếu giao lại thì tạo vận đơn thay thế sau khi xử lý hàng, chi phí và liên hệ khách. |
| DELIVERED | Đã giao thành công | Kết thúc vận đơn. Khách yêu cầu trả hàng đi qua FR-ORD-07; không sửa ngược thành đang giao để xử lý trả hàng. |
| CANCELLED | Đã hủy vận đơn | Kết thúc vận đơn; chỉ áp dụng trước bàn giao. Hủy vận đơn không mặc nhiên hủy đơn hàng hoặc hoàn tiền. |

Một số hãng không gửi đủ các mốc trung gian. Bảng ánh xạ riêng cho từng hãng được phép bỏ qua mốc nếu chứng cứ giao nhận hợp lệ; phải lưu trạng thái thô và quy tắc ánh xạ. Mốc đã giao đến muộn không được làm lùi trạng thái hiện tại. Hai sự kiện mâu thuẫn, như đã giao sau khi đã hoàn về, phải vào hàng đợi xác minh thay vì ghi đè. Admin chỉ sửa sai bằng sự kiện hiệu chỉnh có lý do và quyền đặc biệt; không xóa lịch sử.

Đơn hàng chuyển SHIPPED khi vận đơn đã HANDED_OVER; chuyển DELIVERED khi vận đơn DELIVERED. Đơn giao thất bại hoặc đang hoàn vẫn giữ trạng thái đơn thích hợp kèm nhãn giao hàng riêng; chỉ đóng hoặc hủy đơn sau khi áp dụng chính sách đã duyệt. DELIVERED không tự đổi tiền COD thành PAID; tiền COD chỉ được xác nhận theo chứng từ thu hoặc đối soát có quyền. Điều kiện COMPLETED theo chính sách hoàn tất đơn tại D06.

### 5 4 Tiếp đón và khám

Lễ tân lọc lịch theo ngày và cơ sở → mở chi tiết → kiểm tra danh tính theo quy trình vận hành → check in → gán người khám có lịch làm việc → bác sĩ mở hồ sơ được phân công → nhập ghi nhận, chẩn đoán và đơn thuốc nếu thuộc phạm vi → xác nhận hoàn tất → công bố bản được phép cho khách. Bản nháp không được hiển thị cho khách. Sửa sau hoàn tất tạo phụ lục hoặc phiên bản có người sửa, lý do và thời điểm.

### 5 5 Phát hành nội dung và quy tắc

Biên tập tạo nháp → gửi duyệt → người duyệt kiểm tra → xuất bản theo lịch → lưu phiên bản. Nội dung chuyên môn và quy tắc sàng lọc chỉ được phát hành khi có người duyệt chuyên môn được chỉ định. Thay đổi quy tắc không làm tính lại kết quả lịch sử trừ khi có một tác vụ được duyệt riêng.

## 6 Yêu cầu chức năng

Mỗi mục có mã, độ ưu tiên, căn cứ, hành vi và tiêu chí kiểm chứng. Các mã liên quan trong tiêu đề màn hình được hiểu là toàn bộ nhóm yêu cầu nếu dùng tiền tố. Người chịu trách nhiệm phê duyệt chuyên môn và vận hành phải chốt các quyết định tương ứng ở mục 13 trước khi xây dựng chức năng phụ thuộc.

### 6 1 Tài khoản và danh tính

#### FR-AUT-01 Đăng ký tài khoản

Ưu tiên P0. Căn cứ Suy ra từ đăng nhập. Tác nhân Khách vãng lai.

Yêu cầu: Cho phép đăng ký bằng email hoặc số điện thoại theo kênh được chọn; xác minh quyền sở hữu trước khi kích hoạt và lưu phiên bản điều khoản cùng lựa chọn đồng ý dữ liệu. Không tự gộp tài khoản chỉ vì tên giống nhau.

Nghiệm thu: Thông tin hợp lệ và mã xác minh đúng tạo đúng một tài khoản; định danh đã tồn tại dẫn sang đăng nhập hoặc khôi phục. Hai yêu cầu đăng ký cùng định danh không tạo bản ghi trùng.

#### FR-AUT-02 Đăng nhập và phiên làm việc

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Mọi người dùng.

Yêu cầu: Hỗ trợ đăng nhập bằng định danh và mật khẩu; phân biệt cổng khách hàng và cổng nội bộ; giới hạn thử sai, thông báo lỗi không tiết lộ tài khoản tồn tại. Tài khoản bị khóa không tạo phiên mới.

Nghiệm thu: Đúng thông tin vào đúng khu vực theo quyền; sai thông tin nhận lỗi chung; phiên hết hạn yêu cầu xác thực lại và bảo toàn giỏ hàng hoặc nháp không nhạy cảm.

#### FR-AUT-03 Khôi phục và đổi mật khẩu

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Chủ tài khoản.

Yêu cầu: Khôi phục bằng liên kết hoặc OTP một lần, có hết hạn và giới hạn gửi lại. Đổi mật khẩu yêu cầu mật khẩu hiện tại hoặc xác minh tương đương; thu hồi các phiên theo chính sách bảo mật.

Nghiệm thu: Token đã dùng hoặc hết hạn bị từ chối; phản hồi gửi khôi phục không tiết lộ định danh có tồn tại; mật khẩu mới không xuất hiện trong log hoặc thông báo.

#### FR-AUT-04 Đăng xuất và quản lý thiết bị

Ưu tiên P0. Căn cứ Quan sát và đề xuất. Tác nhân Người đăng nhập.

Yêu cầu: Đăng xuất phải thu hồi refresh token hiện tại và xóa dữ liệu nhạy cảm lưu cục bộ; cho phép đăng xuất mọi thiết bị. Quyền mới bị thu hồi phải có hiệu lực ở lần gọi API tiếp theo.

Nghiệm thu: Sau đăng xuất không thể dùng refresh token cũ; thiết bị khác bị thu hồi phải yêu cầu đăng nhập; nút Back không hiển thị lại hồ sơ y tế đã cache.

#### FR-AUT-05 Đăng nhập Apple và Google

Ưu tiên P1. Căn cứ Quan sát trên app. Tác nhân Khách hàng.

Yêu cầu: Chỉ bật khi được duyệt nhà cung cấp; xác thực token ở máy chủ; liên kết với tài khoản sẵn có phải có xác minh và xác nhận rõ, không gộp ngầm.

Nghiệm thu: Người dùng từ chối hoặc provider lỗi vẫn dùng phương án đăng nhập khác; token sai audience hoặc hết hạn bị từ chối; hủy liên kết không làm mất phương thức truy cập cuối cùng.

### 6 2 Trang chủ và khám phá

#### FR-HOM-01 Trang chủ theo ngữ cảnh

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách vãng lai và khách hàng.

Yêu cầu: Hiển thị thương hiệu, giới thiệu, CTA kiểm tra và đặt lịch, lối tắt sản phẩm/phòng khám/kiến thức; khi đăng nhập hiển thị tên và lịch sắp tới nếu có. Nội dung có thể cấu hình và chỉ lấy bản đã xuất bản.

Nghiệm thu: Mỗi CTA đi đúng màn hình; người chưa có lịch không thấy thẻ lịch rỗng; dữ liệu cá nhân không được chia sẻ qua cache công khai; không tải được đề xuất vẫn dùng được điều hướng chính.

### 6 3 Kiểm tra sức khỏe tham khảo

#### FR-SCR-01 Khởi tạo và đồng ý sàng lọc

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Khách và khách hàng.

Yêu cầu: Trình bày mục đích, giới hạn sử dụng, dữ liệu thu thập và lựa chọn lưu; ghi nhận đồng ý trước khi xử lý dữ liệu sức khỏe. Không yêu cầu đồng ý marketing để sử dụng sàng lọc.

Nghiệm thu: Không đồng ý thì không gửi câu trả lời sức khỏe; đồng ý được ghi theo phiên bản; khách có thể thoát và chuyển sang tìm cơ sở.

#### FR-SCR-02 Chọn vùng cơ thể

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Người sàng lọc.

Yêu cầu: Có các lựa chọn cổ vai, cột sống, khuỷu tay, bàn tay, đầu gối, cổ chân và khác; vùng trên mô hình và danh sách đồng bộ. Phạm vi một hay nhiều vùng do D03 chốt; đề xuất một vùng mỗi lượt để tránh nhập nhằng kết quả.

Nghiệm thu: Chọn đầu gối làm nổi bật đúng vùng và tải bộ câu hỏi đúng phiên bản; tùy chọn khác có thể tiếp tục hoặc nhận hướng dẫn phù hợp, không rơi vào màn hình trống.

#### FR-SCR-03 Bộ câu hỏi có điều kiện

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Người sàng lọc.

Yêu cầu: Thu thập câu trả lời theo cấu hình được duyệt, gồm thời gian xuất hiện, ảnh hưởng vận động và các câu sàng lọc cần thiết; loại, đơn vị, lựa chọn và điều kiện hiển thị do chuyên môn sở hữu. Đổi câu trả lời phải xóa đáp án ở nhánh không còn áp dụng.

Nghiệm thu: Không gửi được khi thiếu câu bắt buộc đang hiển thị; câu ẩn không được tính điểm; quay lại giữ câu trả lời; lỗi mạng giữ nháp trong phiên theo chính sách dữ liệu.

#### FR-SCR-04 Chấm kết quả theo phiên bản

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Hệ thống.

Yêu cầu: Chỉ dùng bộ quy tắc đã duyệt và còn hiệu lực; lưu phiên bản câu hỏi, quy tắc và snapshot đáp án. Không tự sáng tạo ngưỡng từ ảnh hoặc dùng tên bệnh như kết luận xác định.

Nghiệm thu: Bộ dữ liệu kiểm thử do chuyên môn duyệt cho kết quả kỳ vọng; không có quy tắc hợp lệ trả trạng thái chưa thể đánh giá; cùng đầu vào và cùng phiên bản cho cùng kết quả.

#### FR-SCR-05 Hiển thị kết quả và giới hạn

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Người sàng lọc.

Yêu cầu: Hiển thị mức độ tham khảo, các yếu tố được ghi nhận, giới hạn đánh giá, nội dung hành động đã duyệt và CTA xem tư vấn hoặc đặt lịch. Dùng nhãn không khẳng định đã mắc bệnh.

Nghiệm thu: Kết quả không được xuất bản khi thiếu nội dung chuyên môn; cảnh báo ưu tiên luôn hiện trước CTA thương mại khi bộ quy tắc yêu cầu; đọc được nội dung bằng trình đọc màn hình.

#### FR-SCR-06 Tư vấn và tìm phòng khám từ kết quả

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Người sàng lọc.

Yêu cầu: Mở nội dung phù hợp phiên bản kết quả; gợi ý chuyên khoa/dịch vụ theo bảng ánh xạ được duyệt. Không tự đặt lịch hoặc thêm sản phẩm vào giỏ.

Nghiệm thu: Chuyển sang danh sách cơ sở giữ bộ lọc liên quan và cho phép bỏ lọc; không có cơ sở phù hợp hiển thị thông báo thay vì gợi ý sai.

#### FR-SCR-07 Lịch sử và lưu kết quả

Ưu tiên P1. Căn cứ Suy ra. Tác nhân Khách hàng.

Yêu cầu: Lưu kết quả có đồng ý dưới tài khoản; cho xem thời điểm và phiên bản, mở lại nội dung snapshot; lựa chọn xóa hoặc yêu cầu xóa thực hiện theo chính sách lưu trữ. Kết quả không tự trở thành chẩn đoán trong hồ sơ khám.

Nghiệm thu: Khách A không truy cập được kết quả khách B bằng ID; kết quả lịch sử không đổi khi công thức mới được xuất bản; kết quả ẩn danh chỉ gắn vào tài khoản sau xác nhận.

### 6 4 Phòng khám và bản đồ

#### FR-CLI-01 Tìm kiếm và lọc phòng khám

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Tìm theo tên hoặc địa chỉ, lọc khu vực, dịch vụ, khoảng cách và đánh giá nếu có nguồn hợp lệ; sắp xếp rõ tiêu chí; phân trang và giữ bộ lọc khi quay lại.

Nghiệm thu: Kết hợp bộ lọc cho tập kết quả giao nhau; không có kết quả cho phép bỏ lọc; cơ sở ngừng nhận khách không có CTA đặt lịch đang hoạt động.

#### FR-CLI-02 Vị trí và bản đồ

Ưu tiên P1. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Xin quyền vị trí đúng ngữ cảnh; nếu bị từ chối vẫn tìm bằng địa chỉ. Bản đồ và danh sách dùng cùng tập kết quả; khoảng cách chỉ là ước tính theo phương pháp được công bố.

Nghiệm thu: Từ chối vị trí không chặn danh sách; chọn marker làm nổi bật đúng cơ sở; lỗi bản đồ có thể xem địa chỉ và đặt lịch từ danh sách.

#### FR-CLI-03 Chi tiết cơ sở

Ưu tiên P0. Căn cứ Sitemap. Tác nhân Khách và khách hàng.

Yêu cầu: Hiển thị thông tin đã duyệt: địa chỉ, giờ làm việc, liên hệ, dịch vụ và giá, hình ảnh, tiện ích, người khám nếu có, chính sách và nút đặt lịch. Chỉ công bố đánh giá có nguồn và điều kiện xác thực.

Nghiệm thu: Giá dịch vụ hiển thị nhất quán với bước đặt lịch; cơ sở tạm đóng không nhận lịch mới; thay đổi giá không làm đổi snapshot lịch cũ.

### 6 5 Đặt và quản lý lịch khám

#### FR-BKG-01 Chọn cơ sở và dịch vụ

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Xác thực người dùng trước xác nhận cuối; chọn dịch vụ đang mở tại đúng cơ sở; hiển thị thời lượng, giá tham khảo/chính thức và điều kiện. Đổi cơ sở xóa dịch vụ hoặc giờ không còn hợp lệ.

Nghiệm thu: Không thể đặt dịch vụ của cơ sở khác bằng sửa payload; dịch vụ bị khóa giữa luồng được báo và yêu cầu chọn lại; không tạo lịch ở bước chọn.

#### FR-BKG-02 Ngày giờ và giữ sức chứa

Ưu tiên P0. Căn cứ Quan sát và suy ra. Tác nhân Khách hàng và hệ thống.

Yêu cầu: Tính slot từ giờ mở cửa, ca làm, tài nguyên, thời lượng dịch vụ, ngày nghỉ và sức chứa; giữ slot ở máy chủ với TTL cấu hình. Đề xuất TTL 5 phút, cần D04 duyệt. Chặn giờ quá khứ và lịch trùng theo quy tắc.

Nghiệm thu: Hai khách tranh slot cuối chỉ một người giữ/xác nhận thành công; hết TTL giải phóng sức chứa; đồng hồ thiết bị sai không làm đặt được giờ đã qua.

#### FR-BKG-03 Thông tin và xem lại

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Thu thập người khám là chủ tài khoản trong phạm vi cơ sở: tên, số liên hệ, thông tin bắt buộc phục vụ khám và ghi chú tùy chọn; cho xem cơ sở, dịch vụ, thời gian, chi phí và chính sách trước gửi.

Nghiệm thu: Thiếu trường bắt buộc không qua bước; tên có dấu và số điện thoại hợp lệ được lưu; quay lại không mất dữ liệu; thông tin nhạy cảm không đưa vào URL.

#### FR-BKG-04 Tạo và xác nhận lịch

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng và cơ sở.

Yêu cầu: Gửi xác nhận với idempotency key; kiểm tra lại slot, giá, quyền và phiên bản chính sách; tạo mã lịch duy nhất. Đề xuất mặc định xác nhận ngay và trả tại cơ sở; cấu hình chờ cơ sở duyệt hoặc trả trước là biến thể cần D04 và D05 duyệt.

Nghiệm thu: Bấm xác nhận lặp hoặc retry sau timeout chỉ có một lịch; báo chính xác đã xác nhận hay đang chờ; giá thay đổi phải được khách chấp nhận trước tạo.

#### FR-BKG-05 Biên nhận và thanh toán lịch

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Khách hàng.

Yêu cầu: Hiển thị mã, trạng thái, giờ, địa chỉ, dịch vụ, chi phí, hướng dẫn đến khám và kênh hỗ trợ. Nếu trả trước được bật thì dùng cùng cơ chế thanh toán kiểm chứng với đơn hàng nhưng đối tượng và chính sách hoàn riêng.

Nghiệm thu: Không hiển thị thành công chỉ dựa vào redirect; mở lại trang/app lấy trạng thái hiện tại; mất kết nối không tạo lịch mới để tra cứu.

#### FR-BKG-06 Danh sách và chi tiết lịch

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Có tab sắp tới và lịch sử; hiển thị cả đã hủy, hết hạn và vắng theo bộ lọc; chi tiết cung cấp lịch sử thay đổi và hành động hợp lệ theo trạng thái.

Nghiệm thu: Lịch hoàn tất không hiện là sắp tới; sự thay đổi từ lễ tân hiện trên web/app sau làm mới; không lộ ghi chú nội bộ.

#### FR-BKG-07 Đổi và hủy lịch

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Khách hàng và lễ tân.

Yêu cầu: Áp dụng thời hạn và phí theo phiên bản chính sách được chốt; hiển thị hậu quả trước xác nhận; đổi slot nguyên tử; hủy lưu người thao tác, lý do và điều kiện hoàn tiền.

Nghiệm thu: Đổi lịch thất bại giữ slot cũ; thao tác ngoài hạn bị từ chối hoặc chuyển yêu cầu hỗ trợ; hủy lịch đã trả tiền tạo yêu cầu hoàn đúng đối tượng, không tự báo đã hoàn.

#### FR-BKG-08 Nhắc lịch và đặt lại

Ưu tiên P1. Căn cứ Quan sát và suy ra. Tác nhân Khách hàng.

Yêu cầu: Cho đặt lại từ lịch sử bằng việc kiểm tra giá và khả dụng mới; nhắc lịch theo giờ cấu hình, kiểm tra lại trạng thái trước gửi; hủy hoặc đổi phải vô hiệu hóa nhắc cũ.

Nghiệm thu: Lịch đã hủy không nhận nhắc; đặt lại không sao chép mã lịch hoặc giá cũ; cùng sự kiện không tạo thông báo trùng trên cùng kênh.

### 6 6 Sản phẩm và giỏ hàng

#### FR-CAT-01 Danh sách và lọc sản phẩm

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Lọc theo danh mục, thương hiệu, khoảng giá; sắp xếp theo tiêu chí được công bố; tìm theo tên hoặc mã; phân trang. Chỉ hiển thị sản phẩm được phép xuất bản và bán.

Nghiệm thu: Giá lọc là giá bán hiệu lực; sắp xếp giữ khi chuyển trang; sản phẩm hết hàng hiển thị trạng thái và không cho mua vượt tồn.

#### FR-CAT-02 Chi tiết sản phẩm

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Hiển thị tên, ảnh, SKU/quy cách, thông tin nguồn gốc, nội dung công dụng đã duyệt, giá gốc nếu có, giá bán, tồn khả dụng, giao hàng, đổi trả và CTA. Nhãn công dụng không được lấy từ kết quả tự sàng lọc để cam kết điều trị.

Nghiệm thu: Đổi SKU cập nhật ảnh/giá/tồn đúng; SKU bị dừng bán không thêm giỏ được; sản phẩm thiếu dữ liệu bắt buộc không được xuất bản.

#### FR-CAT-03 Đánh giá sản phẩm và cơ sở

Ưu tiên P1. Căn cứ Quan sát số sao và đề xuất. Tác nhân Khách hàng và kiểm duyệt.

Yêu cầu: Đề xuất chỉ người có đơn hoàn tất hoặc lịch hoàn tất được đánh giá; một đánh giá trên mỗi đối tượng đủ điều kiện, cho sửa có lịch sử; nội dung qua kiểm duyệt. Phương pháp tính điểm và số lượt cần D09 chốt.

Nghiệm thu: Không thể đánh giá đối tượng không sử dụng; chỉ đánh giá được công bố vào điểm tổng; ẩn đánh giá cập nhật số liệu; không hiển thị số sao giả cho mục chưa có đánh giá.

#### FR-CRT-01 Thêm sửa xóa giỏ hàng

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Giỏ lưu theo SKU, số lượng nguyên dương; thêm lại gộp dòng; kiểm tra giới hạn số lượng và tính sẵn có. Không giữ tồn chỉ vì thêm vào giỏ.

Nghiệm thu: Số lượng 0 dẫn tới lựa chọn xóa; âm, phân số hoặc vượt ngưỡng bị từ chối; tổng tiền được máy chủ tính lại khi mở checkout.

#### FR-CRT-02 Đồng bộ và gộp giỏ

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Khách hàng.

Yêu cầu: Giỏ đăng nhập dùng chung web/app; khi đăng nhập từ giỏ khách, gộp theo SKU và giới hạn tồn, báo các điều chỉnh. Dùng phiên bản để tránh ghi đè toàn bộ thay đổi đồng thời.

Nghiệm thu: Hai thiết bị cập nhật cùng dòng không âm thầm mất thay đổi; hàng ngừng bán được đánh dấu; retry gộp giỏ không cộng số lượng lần nữa.

### 6 7 Đơn hàng và thanh toán

#### FR-ORD-01 Thông tin giao nhận và báo giá

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Nhập người nhận, số liên hệ, địa chỉ có cấu trúc và ghi chú; xác minh vùng giao; hiển thị các dòng tiền, phí vận chuyển, giảm giá, thuế nếu áp dụng và tổng phải trả. Địa chỉ cũ trong đơn giữ snapshot.

Nghiệm thu: Địa chỉ ngoài vùng được báo trước đặt; đổi địa chỉ làm tính lại phí; không chấp nhận tổng tiền hoặc giảm giá do client tự truyền.

#### FR-ORD-02 Ưu đãi và số tiền

Ưu tiên P0. Căn cứ Quan sát dòng giảm giá và suy ra. Tác nhân Khách hàng.

Yêu cầu: Chỉ áp dụng ưu đãi còn hiệu lực, đúng điều kiện, hạn mức và đối tượng; quy tắc cộng dồn và thứ tự tính được cấu hình. Giá trị làm tròn theo quy tắc tiền ở BR-08.

Nghiệm thu: Mã hết hạn hoặc hết lượt bị từ chối; hai giao dịch tranh lượt cuối chỉ một được áp; giảm không làm số tiền âm; báo giá hết hạn phải xác nhận lại.

#### FR-ORD-03 Tạo đơn và giữ tồn

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng và hệ thống.

Yêu cầu: Tạo đơn bằng idempotency key với snapshot SKU, giá, địa chỉ và chính sách; trừ khả dụng bằng giữ tồn ở transaction; đơn online có hạn thanh toán, COD có điều kiện riêng. Đề xuất thời hạn online 15 phút, TBD theo D05.

Nghiệm thu: Hai đơn tranh tồn cuối không cùng thành công; retry trả cùng đơn; lỗi tạo đơn rollback lượt ưu đãi và tồn; hết hạn giải phóng đúng một lần.

#### FR-ORD-04 Thanh toán và kiểm chứng kết quả

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng và cổng thanh toán.

Yêu cầu: Hỗ trợ các phương thức được cấu hình: COD, thanh toán online và chuyển khoản nếu có quy trình đối soát. Kiểm chứng chữ ký callback, số tiền, tiền tệ, đối tượng và trạng thái; xử lý trùng, sai thứ tự và callback đến muộn.

Nghiệm thu: Callback lặp không thu/xuất đơn lặp; callback giả hoặc sai tiền không đánh dấu PAID; redirect báo thành công khi máy chủ chưa xác nhận vẫn hiển thị đang xác minh; timeout có nút kiểm tra lại cùng đơn.

#### FR-ORD-05 Tra cứu và theo dõi đơn

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Hiển thị danh sách theo trạng thái, chi tiết dòng hàng, tiến trình giao, số tiền và phương thức, lịch sử, mã vận chuyển nếu có; không đồng nhất giao xong với đã thu tiền.

Nghiệm thu: Khách chỉ thấy đơn của mình; trạng thái thiếu từ hãng vận chuyển hiển thị cập nhật gần nhất; bản snapshot không đổi khi sửa sản phẩm hoặc địa chỉ trong tài khoản.

#### FR-ORD-06 Hủy đơn và xử lý giao thất bại

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Khách hàng và vận hành.

Yêu cầu: Cho hủy theo điều kiện trước giao; sau giao chuyển yêu cầu trả hàng theo chính sách. Giao thất bại phải chọn giao lại hoặc hoàn hàng; tồn chỉ nhập lại khi kiểm tra được trạng thái hàng.

Nghiệm thu: Hủy song song với giao chỉ một chuyển tiếp thắng; trả trước tạo yêu cầu hoàn sau duyệt; đơn COD chưa thu không tạo hoàn tiền giả; không tự nhập lại hàng đang ở vận chuyển.

#### FR-ORD-07 Đổi trả và hoàn tiền

Ưu tiên P1. Căn cứ Suy ra. Tác nhân Khách hàng vận hành tài chính.

Yêu cầu: Gửi lý do và bằng chứng theo chính sách; tách duyệt trả hàng và duyệt tiền; hỗ trợ hoàn một phần theo dòng đủ điều kiện; lưu giá trị tối đa còn hoàn, người duyệt và giao dịch gốc. P0 phải có quy trình hỗ trợ có ghi nhận nếu chưa có self service.

Nghiệm thu: Tổng hoàn thành công không vượt số đã thu trừ đã hoàn; callback hoàn thất bại giữ trạng thái chưa hoàn; yêu cầu lặp không hoàn hai lần; chi phí vận chuyển hoàn theo chính sách đã duyệt.

#### FR-ORD-08 Đối soát và xử lý ngoại lệ

Ưu tiên P0. Căn cứ Đề xuất. Tác nhân Tài chính và vận hành.

Yêu cầu: Có hàng đợi tiền thành công nhưng đơn/lịch không xác nhận, lệch tiền, giao dịch treo và hoàn lỗi; truy vấn provider và ghi quyết định có quyền. Thực hiện đối soát tự động định kỳ và cho chạy lại có kiểm soát.

Nghiệm thu: Ngoại lệ không biến mất khi retry; người không có quyền không thể đánh dấu đã đối soát; mỗi quyết định có log và tham chiếu giao dịch; báo cáo đối chiếu phân biệt tiền thực thu với doanh thu đơn.

### 6 8 Kiến thức và tài khoản khách hàng

#### FR-CMS-01 Danh sách kiến thức

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách và khách hàng.

Yêu cầu: Có bài nổi bật, chuyên mục, tìm kiếm, phân trang; bài chưa xuất bản không được truy cập công khai bằng URL hoặc API.

Nghiệm thu: Bộ lọc và tìm kiếm cho kết quả nhất quán; gỡ bài phải xóa khỏi tìm kiếm/cache công khai trong thời hạn được đặt; lỗi tải có thử lại.

#### FR-CMS-02 Bài viết chi tiết

Ưu tiên P0. Căn cứ Sitemap. Tác nhân Khách và khách hàng.

Yêu cầu: Hiển thị tiêu đề, tác giả, người duyệt chuyên môn nếu áp dụng, ngày cập nhật, nội dung, tài liệu tham khảo do biên tập cung cấp, nội dung liên quan và giới hạn sử dụng; lọc HTML nguy hiểm.

Nghiệm thu: Bài cần chuyên môn không xuất bản khi thiếu duyệt; nội dung script bị loại bỏ; link bài đã ngừng công bố trả trạng thái phù hợp và hướng điều hướng thay thế.

#### FR-ACC-01 Hồ sơ cá nhân và địa chỉ

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Khách hàng.

Yêu cầu: Xem/sửa dữ liệu cơ bản, quản lý nhiều địa chỉ và địa chỉ mặc định. Thay email/số điện thoại yêu cầu xác minh mới; không thay ngay định danh khi chưa xác nhận.

Nghiệm thu: Sửa địa chỉ không làm đổi đơn cũ; xóa mặc định yêu cầu chọn lại hoặc dùng trạng thái chưa có mặc định; thay định danh bị trùng phải từ chối.

#### FR-ACC-02 Hồ sơ sức khỏe của tôi

Ưu tiên P1. Căn cứ Sitemap và suy ra. Tác nhân Khách hàng.

Yêu cầu: Phân tách thông tin tự khai, kết quả tự sàng lọc và hồ sơ khám đã công bố; hiển thị nguồn, thời gian và cơ sở. Chỉ cho chỉnh thông tin tự khai; yêu cầu sửa hồ sơ chuyên môn qua quy trình hỗ trợ.

Nghiệm thu: Khách không sửa được chẩn đoán/đơn đã xác nhận; bản nháp bác sĩ không hiện; file tải xuống cần kiểm tra quyền tại thời điểm tải và không có URL công khai lâu dài.

#### FR-ACC-03 Yêu thích

Ưu tiên P1. Căn cứ Sitemap và menu app. Tác nhân Khách hàng.

Yêu cầu: Lưu/bỏ lưu phòng khám, sản phẩm hoặc bài viết theo loại được duyệt; đồng bộ giữa các kênh; mục ngừng công bố không làm hỏng danh sách.

Nghiệm thu: Lưu lặp không tạo hai mục; xóa đồng bộ sau làm mới; mục đã ẩn chỉ thông báo không còn khả dụng, không lộ nội dung bị gỡ.

#### FR-ACC-04 Quyền dữ liệu và hỗ trợ

Ưu tiên P0. Căn cứ Đề xuất. Tác nhân Khách hàng và bộ phận xử lý.

Yêu cầu: Xem lựa chọn đồng ý, rút đồng ý không thiết yếu, yêu cầu cung cấp/sửa/xóa dữ liệu và đóng tài khoản; xác minh danh tính và theo dõi yêu cầu. Không hứa xóa ngay dữ liệu có nghĩa vụ lưu trữ chưa chốt.

Nghiệm thu: Rút marketing ngừng gửi mới; đóng tài khoản thu hồi phiên; giao dịch mở có quy trình giải quyết; yêu cầu được cấp mã và trạng thái, lý do giữ dữ liệu được ghi nhận khi có căn cứ đã duyệt.

### 6 9 Vận hành cơ sở và chuyên môn

#### FR-STF-01 Tổng quan công việc tại cơ sở

Ưu tiên P0. Căn cứ Menu ảnh. Tác nhân Nhân viên và quản lý.

Yêu cầu: Thống kê lịch theo ngày, chờ xác nhận, chờ khám, đang khám, vắng và hoàn tất trong phạm vi quyền; liên kết số liệu sang danh sách đã lọc.

Nghiệm thu: Đổi cơ sở làm đổi toàn bộ số liệu; số trên dashboard khớp danh sách cùng múi giờ và bộ lọc; người không có quyền không thấy dữ liệu cơ sở khác.

#### FR-STF-02 Lịch làm việc và điều phối

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Lễ tân và quản lý cơ sở.

Yêu cầu: Xem ngày/tuần, lọc bác sĩ/dịch vụ/trạng thái, mở chi tiết và phân công theo ca cùng năng lực; hỗ trợ tạo lịch hộ tại quầy sau xác minh người bệnh theo quy trình D07.

Nghiệm thu: Phân công ngoài ca hoặc trùng tài nguyên bị chặn; nhân viên không sửa giá tùy ý; lịch tạo tại quầy ghi nguồn và người tạo, vẫn kiểm tra sức chứa như khách đặt online.

#### FR-STF-03 Tiếp đón và trạng thái khám

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Lễ tân và chuyên môn.

Yêu cầu: Check in, chuyển trạng thái và ghi vắng theo quyền; lưu thời điểm thực tế riêng với giờ hẹn. Chỉ đánh dấu vắng sau ngưỡng được cấu hình và có quy trình ngoại lệ.

Nghiệm thu: Không check in lịch đã hủy; hai người check in không tạo hai lần khám; chỉ người được quyền đưa vào đang khám/hoàn tất; lý do hủy hoặc vắng có log.

#### FR-STF-04 Ghi chú và thông báo thay đổi

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Lễ tân.

Yêu cầu: Ghi chú nội bộ tách với hướng dẫn khách; thay đổi thời gian/cơ sở/dịch vụ cần thông báo và quy trình xác nhận phù hợp. Lịch ảnh hưởng khi bác sĩ nghỉ hoặc cơ sở đóng đi vào danh sách xử lý.

Nghiệm thu: Ghi chú nội bộ không gửi qua email/push cho khách; khóa ca không âm thầm xóa lịch đã xác nhận; danh sách ảnh hưởng có người phụ trách và trạng thái giải quyết.

#### FR-MED-01 Tìm và nhận diện bệnh nhân

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Lễ tân và chuyên môn.

Yêu cầu: Tìm theo mã, tên hoặc định danh phù hợp phạm vi quyền; hiển thị dấu hiệu phân biệt hạn chế lộ dữ liệu; tạo hồ sơ theo quy trình xác minh. Không tự gộp chỉ bằng tên hoặc số điện thoại gia đình.

Nghiệm thu: Hai người trùng tên vẫn có mã riêng; dữ liệu ngoài cơ sở không trả về nếu không có quyền; gộp hồ sơ nếu được phép cần phê duyệt, nhật ký và cơ chế truy vết.

#### FR-MED-02 Tổng quan và lịch sử khám

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Chuyên môn được phân công.

Yêu cầu: Xem thông tin liên quan, lịch sử tại phạm vi được cấp, ghi chú, dữ liệu tự khai và kết quả sàng lọc được đồng ý chia sẻ; gắn rõ nguồn. Lễ tân chỉ xem tập thông tin tối thiểu.

Nghiệm thu: Chưa có lịch sử hiển thị rỗng; dữ liệu tự khai không hiển thị như xác nhận chuyên môn; mọi lần đọc dữ liệu y tế nhạy cảm được ghi audit theo chính sách.

#### FR-MED-03 Chẩn đoán và ghi nhận lần khám

Ưu tiên P1. Căn cứ Quan sát tab. Tác nhân Bác sĩ có quyền.

Yêu cầu: Tạo nháp, lưu, xác nhận và lập phụ lục cho lần khám; ghi người thực hiện, thời điểm, triệu chứng, đánh giá và kế hoạch. Từ điển chẩn đoán và yêu cầu ký xác nhận là D07. Không dùng màn hình này như hồ sơ bệnh án đạt chuẩn khi chưa có thẩm định.

Nghiệm thu: Nháp chỉ người được phép thấy; xác nhận khóa nội dung gốc; sửa sau xác nhận tạo phiên bản hoặc phụ lục có lý do; người không được phân công không thể ghi bằng API.

#### FR-MED-04 Đơn thuốc và kết thúc hồ sơ

Ưu tiên P1. Căn cứ Quan sát tab. Tác nhân Bác sĩ có quyền.

Yêu cầu: Chỉ bật khi phạm vi chuyên môn và quy định áp dụng được duyệt; nhập thuốc, dạng/hàm lượng, liều, đường dùng, tần suất, thời gian và hướng dẫn theo cấu hình chuyên môn; tách danh mục thuốc khỏi sản phẩm thương mại. P0 có thể lưu kết quả khám tóm tắt nếu không triển khai kê đơn.

Nghiệm thu: Trường bắt buộc thiếu không được chốt; không cho hệ thống tự chọn thuốc từ kết quả sàng lọc; bản đã chốt không sửa đè; chỉ công bố bản được cho phép cho khách.

### 6 10 Quản trị

#### FR-ADM-01 Người dùng vai trò và phạm vi

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Quản trị được ủy quyền.

Yêu cầu: Tạo/mời tài khoản nội bộ, khóa, gán vai trò và cơ sở; quyền xem y tế, duyệt hoàn và xuất dữ liệu tách riêng. Người cấp quyền không được cấp vượt quyền của mình; bảo vệ tài khoản quản trị cuối cùng.

Nghiệm thu: Khóa tài khoản thu hồi phiên; thay quyền có audit trước/sau; không thể tự nâng quyền qua endpoint khách hàng; bảo vệ thao tác bỏ quyền quản trị cuối.

#### FR-ADM-02 Cơ sở dịch vụ và lịch khả dụng

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Quản trị và quản lý cơ sở.

Yêu cầu: CRUD có trạng thái nháp/hoạt động/ngừng, liên hệ, vị trí, ảnh, dịch vụ, giá, thời lượng, tài nguyên, sức chứa, giờ làm và ngày nghỉ; lưu ngày hiệu lực. Xóa mềm danh mục đã có giao dịch.

Nghiệm thu: Không giảm sức chứa xuống dưới số đã xác nhận mà không có quy trình xử lý; ngừng cơ sở chặn lịch mới và báo lịch ảnh hưởng; lịch cũ giữ thông tin snapshot.

#### FR-ADM-03 Sản phẩm giá tồn và ưu đãi

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Vận hành thương mại và quản trị.

Yêu cầu: Quản lý danh mục, thương hiệu, SKU, ảnh, nội dung, giá hiệu lực, tồn khả dụng/giữ chỗ, nhập xuất điều chỉnh và ưu đãi; mỗi điều chỉnh tồn có lý do và người thao tác. Phạm vi lô/hạn dùng được chốt ở D06.

Nghiệm thu: Không chỉnh tồn âm hoặc nhỏ hơn phần đã giữ mà không xử lý ngoại lệ; đơn đã tạo không đổi giá; hàng bị thu hồi hoặc dừng bán phải chặn giao dịch mới theo trạng thái.

#### FR-ADM-04 Xử lý đơn và hoàn tiền

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Vận hành và tài chính.

Yêu cầu: Lọc đơn, xem lịch sử, xác nhận xử lý, gán vận chuyển, cập nhật thu tiền COD theo bằng chứng, duyệt hoàn theo quyền/hạn mức; không cho gõ tùy ý trạng thái tiền.

Nghiệm thu: Chuyển trạng thái sai bị từ chối; người đề nghị không tự duyệt hoàn nếu chính sách yêu cầu tách nhiệm vụ; thay đổi có lý do và log; hoàn lỗi vẫn hiện trong hàng đợi.

#### FR-ADM-05 Nội dung và cấu hình sàng lọc

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Biên tập người duyệt và chuyên môn.

Yêu cầu: Quản lý chuyên mục, bài, banner, FAQ; bộ câu hỏi và quy tắc có version, test case và quy trình duyệt riêng. Chỉ xuất bản phiên bản đã duyệt; rollback tạo lịch sử phát hành.

Nghiệm thu: Người soạn không thể bỏ qua bước duyệt chuyên môn; phiên bản được xuất bản không sửa trực tiếp; preview không công khai; test case không đạt chặn phát hành quy tắc.

#### FR-ADM-06 Cấu hình nghiệp vụ và tích hợp

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Quản trị được quyền.

Yêu cầu: Quản lý TTL, chính sách hủy, vùng giao, mẫu thông báo, nguồn tích hợp và cờ bật chức năng theo quyền; secret không hiển thị lại dạng rõ và không ghi log. Cấu hình có phiên bản, hiệu lực, kiểm tra hợp lệ và lịch sử.

Nghiệm thu: Đổi cấu hình không hồi tố giao dịch cũ; thông tin bí mật được che; thiếu provider hoặc nội dung chưa duyệt phải tắt chức năng phụ thuộc thay vì giả thành công.

#### FR-ADM-07 Nhật ký và công việc thất bại

Ưu tiên P0. Căn cứ Đề xuất. Tác nhân Quản trị hỗ trợ được quyền.

Yêu cầu: Tra cứu audit theo tác nhân, đối tượng, hành động, thời gian và correlation ID; xem hàng đợi gửi lỗi, webhook lỗi và job đối soát; retry có kiểm soát chống lặp. Audit không chứa mật khẩu/OTP hoặc nội dung y tế không cần thiết.

Nghiệm thu: Không sửa/xóa audit bằng quyền quản trị thông thường; retry thông báo không tạo đơn/lịch mới; xuất log được ghi nhận và kiểm tra quyền.

#### FR-ADM-08 Danh sách và chi tiết giao hàng

Ưu tiên P0. Căn cứ Yêu cầu người dùng ngày 08/11/2026. Tác nhân Admin và vận hành có quyền giao hàng.

Yêu cầu: Bổ sung mục Giao hàng trong quản trị Đơn hàng. Danh sách hiển thị mã đơn, mã vận đơn, đơn vị vận chuyển, người nhận và liên hệ theo quyền, trạng thái giao hàng, ngày bàn giao, ngày giao dự kiến, số lần giao, lần cập nhật cuối và cờ quá hạn. Tìm theo mã đơn/mã vận đơn; tìm theo liên hệ chỉ khi có quyền dữ liệu cá nhân. Lọc theo trạng thái, hãng, kho/phạm vi được giao, khoảng ngày và quá hạn. Chi tiết có địa chỉ snapshot, dòng hàng, phí, timeline, lịch sử xử lý và liên kết đơn/tiền/hoàn tương ứng; tiền COD dự kiến và tiền đã đối soát hiển thị riêng.

Nghiệm thu: Mỗi hàng mở đúng đơn và vận đơn; kết hợp bộ lọc lấy giao của điều kiện; phân trang giữ bộ lọc. Khách hàng hoặc nhân viên thiếu quyền không truy cập được trang/API. Quá hạn chỉ gắn cờ khi đã qua mốc dự kiến, vận đơn chưa kết thúc và có ETA; ETA chưa có hiển thị chưa xác định, không tự coi quá hạn. Dashboard và export áp dụng cùng bộ lọc và phạm vi.

#### FR-ADM-09 Tạo vận đơn và cập nhật trạng thái

Ưu tiên P0. Căn cứ Yêu cầu người dùng ngày 08/11/2026. Tác nhân Vận hành có quyền cập nhật giao hàng.

Yêu cầu: Cho chọn hãng, nhập hoặc nhận mã vận đơn từ tích hợp, ngày bàn giao và ETA; quản lý trạng thái theo mục 5 3 1. Thao tác tạo dùng idempotency key, kiểm tra mã vận đơn trùng trong cùng hãng và một vận đơn hoạt động mỗi đơn. Với hãng tích hợp, ưu tiên cập nhật tự động; chỉnh tay cần quyền ngoại lệ và lý do. Với giao thủ công, người được cấp quyền nhập sự kiện cùng thời điểm thực tế và nguồn/bằng chứng. Giao thất bại bắt buộc mã lý do, ghi chú xử lý và lựa chọn giao lại/hoàn; đã giao cần bằng chứng hoặc tham chiếu chứng từ phù hợp quy trình. Không đổi trạng thái tiền từ nút cập nhật giao hàng.

Nghiệm thu: Chặn chuyển sai trạng thái, hủy sau bàn giao và cập nhật ngoài phạm vi. Gửi lặp không sinh hai vận đơn/sự kiện. Hai người cập nhật đồng thời gặp kiểm tra version; không mất thay đổi âm thầm. Lỗi gọi hãng không báo tạo vận đơn thành công; retry dùng cùng mã yêu cầu và tra cứu trước tạo mới. Sự kiện thay đổi lưu người thao tác, nguồn, thời điểm, trạng thái trước/sau và lý do.

#### FR-ADM-10 Giao lại hoàn hàng và hiệu chỉnh

Ưu tiên P0. Căn cứ Hoàn thiện yêu cầu quản trị giao hàng. Tác nhân Vận hành quản lý kho và người duyệt ngoại lệ.

Yêu cầu: Có hàng đợi giao thất bại/quá hạn/đang hoàn và người phụ trách. Ghi từng lần liên hệ, phương án giao lại, ETA mới cùng chi phí phát sinh cần chấp nhận. Hoàn về chỉ được kết thúc khi kho xác nhận nhận thực tế và tình trạng hàng; phân loại hàng được nhập bán lại hoặc cách ly. Gắn đề nghị hoàn tiền sang FR-ORD-07/08 khi đủ điều kiện. Hiệu chỉnh mốc sai cần quyền riêng, lý do, chứng cứ và liên kết sự kiện bị hiệu chỉnh; không sửa/xóa lịch sử gốc.

Nghiệm thu: Giao lại giữ lịch sử lần thất bại và tăng bộ đếm theo lần phát thực tế, không theo số webhook. Hãng báo hoàn về chưa làm tăng tồn bán khi kho chưa xác nhận. Xác nhận nhận hàng lặp không nhập kho hai lần. Giao thất bại không tự hoàn tiền; hoàn tiền lỗi vẫn theo dõi độc lập. Hiệu chỉnh được audit và đồng bộ nhãn khách hàng sau kiểm tra; bằng chứng giao/hoàn chỉ người có quyền mới tải được.

#### FR-ADM-11 Đồng bộ hãng vận chuyển và thông báo

Ưu tiên P0 cho nhập thủ công và đồng bộ trạng thái web/app; tích hợp hãng chỉ bật khi D06 xác nhận nhà cung cấp. Căn cứ Hoàn thiện yêu cầu quản trị giao hàng. Tác nhân Hệ thống vận hành và khách hàng.

Yêu cầu: Xác minh callback hãng, chuẩn hóa trạng thái theo bảng ánh xạ có version, chống sự kiện trùng và xử lý sai thứ tự. Lưu cả trạng thái gốc, thời điểm phát sinh, thời điểm nhận và ID sự kiện. Tác vụ tra cứu bù xử lý callback bị mất; có hàng đợi sự kiện không ánh xạ hoặc mâu thuẫn. Trạng thái khách hàng lấy từ nguồn nghiệp vụ thống nhất; phát thông báo khi bàn giao, đang giao, giao thành công, giao thất bại và hoàn theo cấu hình. Hiển thị lần cập nhật gần nhất nếu hãng lỗi.

Nghiệm thu: Callback giả bị từ chối; callback trùng không gửi tin hoặc cập nhật hai lần; mốc trung gian đến sau DELIVERED không làm lùi trạng thái. Mâu thuẫn cuối trạng thái được đưa vào xác minh có người xử lý. Provider ngừng hoạt động không làm mất đơn hoặc giả báo giao thành công. Sau cập nhật hợp lệ, web/app thấy cùng trạng thái khi tải lại; gửi thông báo lỗi không rollback vận đơn. Báo cáo tách số đã bàn giao, đang giao, giao thất bại, đang hoàn và đã giao; mọi tỷ lệ có mẫu số và kỳ thời gian rõ ràng.

### 6 11 Báo cáo thông báo và app

#### FR-RPT-01 Báo cáo cơ sở

Ưu tiên P0. Căn cứ Quan sát menu. Tác nhân Quản lý cơ sở.

Yêu cầu: Lọc kỳ, cơ sở, dịch vụ và người khám; thống kê lịch, hoàn tất, hủy, vắng, thời gian chờ và thu tiền nếu có quyền. Xuất file có giới hạn và che dữ liệu cá nhân mặc định.

Nghiệm thu: Báo cáo khớp dữ liệu cùng bộ lọc; xuất vượt phạm vi bị từ chối; dữ liệu cập nhật chậm có nhãn thời điểm; không dùng lịch đã hủy vào số hoàn tất.

#### FR-RPT-02 Dashboard hệ thống và chỉ số

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Quản trị theo quyền.

Yêu cầu: Hiển thị người dùng, lịch, đơn, hoạt động theo định nghĩa; biểu đồ lượt đặt theo kỳ. Mỗi chỉ số có công thức, thời gian chốt và liên kết truy vết. Doanh thu, tiền thu, hoàn và GMV tách biệt.

Nghiệm thu: Lọc một cơ sở không còn số liệu cơ sở khác; không cộng lượt lịch đổi như lịch mới; độ trễ hiển thị; công thức ở mục 7 được PO duyệt và đối chiếu dữ liệu mẫu.

#### FR-NTF-01 Thông báo giao dịch đa kênh

Ưu tiên P0. Căn cứ Quan sát và suy ra. Tác nhân Hệ thống và khách hàng.

Yêu cầu: Gửi sự kiện xác nhận/đổi/hủy/nhắc lịch, đặt/đổi trạng thái đơn, thanh toán/hoàn và thay đổi bảo mật qua kênh đã cấu hình; dùng event ID và outbox hoặc cơ chế tương đương để tránh bỏ sót và trùng.

Nghiệm thu: Lưu giao dịch thành công dù provider gửi tin lỗi; retry không gửi lặp cùng sự kiện/kênh; không chứa chẩn đoán, đơn thuốc hoặc toàn bộ định danh trong push/SMS.

#### FR-NTF-02 Trung tâm thông báo

Ưu tiên P1. Căn cứ Suy ra. Tác nhân Khách hàng.

Yêu cầu: Hiển thị thông báo được phép, chưa đọc/đã đọc; mở thông báo phải xác thực và kiểm tra quyền trước khi tải đối tượng. Thông báo có dữ liệu ngừng khả dụng vẫn mở được thông điệp giải thích.

Nghiệm thu: Thông báo lịch đã hủy mở chi tiết trạng thái mới; deep link không làm lộ đối tượng của tài khoản cũ; đánh dấu đọc đồng bộ giữa web/app.

#### FR-NTF-03 Tùy chọn nhận tin

Ưu tiên P0. Căn cứ Đề xuất. Tác nhân Khách hàng.

Yêu cầu: Quản lý marketing riêng với giao dịch và bảo mật; xin quyền push ở app đúng ngữ cảnh; từ chối push không chặn sử dụng. Kênh giao dịch thay thế phụ thuộc cấu hình và định danh đã xác minh.

Nghiệm thu: Tắt marketing ngăn gửi chiến dịch mới; quyền hệ điều hành tắt hiển thị hướng dẫn, không tự bật; token thiết bị hỏng được vô hiệu hóa.

#### FR-MOB-01 Splash onboarding và khởi tạo

Ưu tiên P0. Căn cứ Quan sát. Tác nhân Người dùng app.

Yêu cầu: Splash khởi tạo cấu hình và phiên có timeout; onboarding lần đầu có tiếp tục/bỏ qua; điều hướng theo đăng nhập. Không giữ splash vô hạn khi offline.

Nghiệm thu: Cài mới thấy onboarding; lần sau vào trạng thái phù hợp; mạng lỗi có retry hoặc tiếp tục phần công khai được hỗ trợ; không hiển thị dữ liệu tài khoản trước khi xác thực.

#### FR-MOB-02 Deep link và quay lại thanh toán

Ưu tiên P0. Căn cứ Suy ra. Tác nhân Người dùng app.

Yêu cầu: Hỗ trợ liên kết lịch, đơn, bài và callback thanh toán; chỉ chấp nhận miền/scheme tin cậy; sau đăng nhập quay lại đúng đích trong quyền. Mở lại app truy vấn máy chủ, không tin tham số amount/status.

Nghiệm thu: Link đơn khác tài khoản bị từ chối; callback lặp không tạo giao dịch mới; app bị đóng giữa thanh toán vẫn khôi phục được trạng thái hiện có.

#### FR-MOB-03 Mạng yếu và đồng bộ

Ưu tiên P0. Căn cứ Đề xuất. Tác nhân Người dùng app.

Yêu cầu: Cho đọc nội dung công khai cache khi có; mọi đặt lịch, đặt đơn, thanh toán và ghi hồ sơ yêu cầu máy chủ xác nhận. Chỉ retry giao dịch với cùng idempotency key; không âm thầm đặt offline.

Nghiệm thu: Mất mạng hiển thị rõ chưa xác nhận; retry không trùng đơn/lịch; dữ liệu cũ có nhãn; đăng xuất xóa cache nhạy cảm và ngắt thông báo tài khoản cũ.

#### FR-MOB-04 Quyền thiết bị và cập nhật

Ưu tiên P1. Căn cứ Suy ra. Tác nhân Người dùng app.

Yêu cầu: Quyền vị trí, thông báo và ảnh nếu có chỉ xin khi cần; có lựa chọn thay thế; quản lý phiên bản tối thiểu có lý do và lối cập nhật phù hợp. Không yêu cầu danh bạ hoặc quyền không phục vụ tính năng.

Nghiệm thu: Từ chối vị trí vẫn tìm địa chỉ; thu hồi quyền không làm crash; phiên bản hết hỗ trợ có thông điệp rõ và không cho tạo giao dịch không tương thích.

## 7 Quy tắc nghiệp vụ

| Mã | Chủ đề | Quy tắc |
|---|---|---|
| BR-01 | Danh tính và sở hữu | Một tài khoản có mã bất biến; định danh đăng nhập chuẩn hóa và duy nhất. Lịch/đơn/kết quả luôn gắn chủ thể, không dùng số điện thoại làm khóa dữ liệu. |
| BR-02 | Sàng lọc và chuyên môn | Chỉ quy tắc đã duyệt được tính; kết quả mang tính tham khảo, có phiên bản và nguồn. Không suy ra chẩn đoán hay đơn thuốc từ hình minh họa. |
| BR-03 | Đồng ý và mục đích | Đồng ý xử lý dữ liệu sức khỏe tách khỏi marketing. Lưu mục đích, phiên bản, thời điểm và trạng thái rút; việc rút không tự xóa nghĩa vụ lưu trữ đã được xác định. |
| BR-04 | Khả dụng lịch | Sức chứa khả dụng bằng sức chứa được cấu hình trừ giữ chỗ còn hạn và lịch chiếm chỗ; tài nguyên và thời lượng phải phù hợp. Không overbook mặc định. |
| BR-05 | Hủy và đổi lịch | Dùng chính sách snapshot tại thời điểm xác nhận, thời gian máy chủ và múi giờ cơ sở. Hạn, phí, hoàn và trường hợp ngoại lệ là D04. |
| BR-06 | Bất biến giao dịch | Sau xác nhận, giá, dịch vụ/SKU, địa chỉ và chính sách giữ snapshot. Thay đổi tạo lịch sử và không chỉnh đè giao dịch đã chốt. |
| BR-07 | Tồn kho | Tồn khả dụng bằng tồn được phép bán trừ phần giữ còn hiệu lực; không âm. Tồn giữ được giải phóng đúng một lần khi hủy/hết hạn; nhận lại hàng phải qua xác minh. |
| BR-08 | Công thức số tiền | Tiền dùng số nguyên đơn vị VND; không dùng số thực cho tính tiền. Thành tiền dòng = đơn giá hiệu lực × số lượng − giảm dòng. Tổng phải trả = tổng dòng − giảm đơn + phí giao + thuế phát sinh chưa gồm trong giá nếu có. Quy tắc giảm/thuế tránh tính hai lần và do D06 chốt. |
| BR-09 | Ưu đãi | Không vượt giá trị đủ điều kiện; không âm; kiểm tra điều kiện và lượt trong cùng giao dịch. Hủy/hoàn có khôi phục lượt hay không phải chốt D06. |
| BR-10 | Xác nhận tiền | Mỗi giao dịch provider có mã duy nhất và tham chiếu một đối tượng; chỉ bằng chứng đã kiểm chứng cập nhật tiền. Không tin redirect hoặc ảnh chuyển khoản là bằng chứng tự động. |
| BR-11 | Hoàn tiền | Tổng đã hoàn thành công cộng khoản đang xử lý không vượt số được hoàn còn lại. Hoàn một phần phân bổ giảm giá/thuế/phí theo chính sách, không hoàn theo giá danh mục hiện tại. |
| BR-12 | Chuyển trạng thái | Chỉ cho chuyển theo bảng mục 5 và quyền. Mỗi chuyển có phiên bản kiểm tra đồng thời, tác nhân, lý do khi cần và sự kiện hậu xử lý. |
| BR-13 | Hồ sơ chuyên môn | Nháp không công bố; bản chốt không sửa đè; phụ lục có lý do và người chịu trách nhiệm. Quyền xem không tự tạo quyền sửa/kê đơn. |
| BR-14 | Đánh giá | Chỉ đánh giá đủ điều kiện và đã công bố vào điểm. Điểm trung bình = tổng điểm hợp lệ / số đánh giá hợp lệ; đề xuất hiển thị một chữ số thập phân; cách làm tròn cần D09. |
| BR-15 | Múi giờ và ngày | Lưu thời điểm hệ thống ở UTC, hiển thị theo múi giờ cơ sở hoặc ngữ cảnh; đề xuất cơ sở Việt Nam dùng Asia/Ho_Chi_Minh. Ngày sinh lưu dạng ngày không gắn múi giờ. Ngày nghỉ không phụ thuộc múi giờ thiết bị. |
| BR-16 | Ngừng và xóa | Danh mục có giao dịch chỉ ngừng hoặc xóa mềm; không cascade xóa lịch sử. Xóa/anonymize dữ liệu cá nhân theo chính sách được phê duyệt riêng. |
| BR-17 | Thông báo và nhật ký | Giao dịch thành công không rollback vì gửi tin lỗi. Audit tách khỏi log kỹ thuật và có quyền xem, thời hạn giữ cùng cơ chế bảo vệ riêng. |
| BR-18 | Số liệu dashboard | Người dùng = tài khoản khách hàng hoạt động theo định nghĩa đã chọn. Lịch mới đếm theo mã tạo trong kỳ, hoàn tất theo completed_at; đơn mới đếm theo created_at. Mỗi chỉ số phải ghi căn cứ thời gian để tránh so sánh sai. |
| BR-19 | Doanh thu và thu tiền | GMV đề xuất là tổng đơn được xác nhận trước hoàn; tiền thu là giao dịch thu thành công trừ hoàn thành công; doanh thu ghi nhận cần tài chính duyệt thời điểm và khoản loại trừ. Không đặt nhãn doanh thu cho tổng mọi đơn. |
| BR-21 | Tình trạng giao hàng | Nguồn trạng thái là sự kiện đã kiểm chứng hoặc thao tác có quyền. Giao hàng, đơn và tiền có trạng thái độc lập nhưng ánh xạ theo mục 5 3 1; không làm lùi mốc bằng callback cũ. Mỗi lần giao, hoàn hoặc hiệu chỉnh có lịch sử; không tự nhập tồn hay xác nhận thu COD từ nhãn đã giao. |
| BR-20 | Nguyên tắc phạm vi | Mọi API, export, URL file và tìm kiếm đều áp dụng cùng kiểm soát chủ sở hữu/cơ sở. Hỗ trợ đặc biệt cần quyền có thời hạn, mục đích và log; không có cửa hậu truy cập mặc định. |

## 8 Mô hình dữ liệu và kiểm tra đầu vào

### 8 1 Thực thể và quan hệ

User 1–N Appointment, Order, Address, Consent và ScreeningSession. Clinic 1–N ClinicService, StaffAssignment, AvailabilityRule và Appointment. Appointment 0–1 Encounter; Encounter 1–N ClinicalRecordVersion và Prescription. Product 1–N SKU; SKU 1–N InventoryMovement và OrderItem. Order 1–N OrderItem và PaymentAttempt; Appointment có thể có PaymentAttempt riêng. PaymentAttempt 1–N RefundAttempt. Article, Review, Favorite, Notification, AuditEvent và DataRequest là các thực thể độc lập có quan hệ quyền tương ứng.

| Thực thể | Trường chủ chốt | Ràng buộc |
|---|---|---|
| User và Profile | id, login_id, verified_at, status, name, dob, contact, version | login_id duy nhất sau chuẩn hóa; không dùng thông tin liên hệ làm khóa ngoại. |
| Role và Assignment | user_id, role_id, clinic_id, permission, effective_at, expires_at | Quyền nhạy cảm cấp riêng; phạm vi cơ sở bắt buộc khi áp dụng. |
| Consent | subject_id hoặc anonymous_id, purpose, version, granted_at, withdrawn_at | Không ghi đè lịch sử; đồng ý mới không thay thế bản cũ trong audit. |
| Clinic và Service | id, status, address, coordinates, timezone, service_id, price, duration | Mã bất biến; giá/thời lượng có ngày hiệu lực; tọa độ trong miền hợp lệ. |
| Slot và Hold | resource_ids, start_at, end_at, capacity, hold_id, expires_at | end > start; giữ chỗ nguyên tử; hết hạn không chiếm sức chứa. |
| Appointment | id, code, owner_id, clinic_service_snapshot, start_at, status, policy_version, version | code duy nhất; lịch sử chuyển tách riêng; không xóa cứng. |
| Encounter và Record | appointment_id, patient_id, author_id, draft, signed_at, version, amendment_of | Bản đã chốt bất biến; mỗi truy cập áp dụng quyền lâm sàng. |
| ScreeningSession | subject_id, body_region, answers_snapshot, questionnaire_version, rule_version, result, consent_id | Kết quả chỉ tạo khi đủ dữ liệu và có rule hợp lệ; tách bệnh án. |
| Product và SKU | id, sku_code, status, category, brand, attributes, price_version, content_version | sku_code duy nhất; SKU ngừng bán vẫn tham chiếu từ đơn cũ. |
| Inventory | sku_id, location_id, on_hand, reserved, version, lot và expiry nếu áp dụng | Không âm; on_hand ≥ reserved; mỗi thay đổi có movement và tham chiếu. |
| Cart và CartItem | cart_id, owner hoặc anonymous_id, sku_id, quantity, version | Một dòng/SKU/giỏ; không bảo đảm giá hay tồn trước checkout. |
| Order và OrderItem | code, owner_id, address_snapshot, amounts, currency, item_snapshots, status, policy_version | Dòng tiền đối chiếu được; số lượng nguyên dương; giá là snapshot. |
| PaymentAttempt | id, payable_type, payable_id, provider_ref, amount, currency, status, idempotency_key | Một attempt tham chiếu một đơn hoặc lịch; provider_ref và key duy nhất theo phạm vi. |
| RefundAttempt | payment_id, amount, reason, approver, provider_ref, status | Giới hạn số dư được hoàn; không cho amount âm hoặc vượt trần. |
| Shipment và ShipmentEvent | id, order_id, carrier, tracking_code, status, handover_at, eta, delivered_at, attempt_count, failure_reason, assignee, replaces_shipment_id, version; event_id, raw_status, occurred_at, received_at, actor, source, evidence_ref, correction_of | Một vận đơn hoạt động mỗi đơn; mã duy nhất theo hãng; sự kiện trùng bị loại; chứng cứ lưu riêng có quyền. ETA thay đổi có lịch sử; không dùng số điện thoại hoặc mã vận đơn làm thông tin xác thực. |
| Article và Review | version, author, approver, publish_status, published_at; rating, eligibility_ref | Nội dung duyệt có version; Review liên kết giao dịch đủ điều kiện. |
| Notification và Audit | event_id, subject_id, channel, send_status; actor, object, action, time, reason | Chống lặp event/kênh; audit tách dữ liệu bí mật và được bảo vệ. |
| DataRequest | subject_id, type, verification_status, status, assignee, due_at, outcome | Theo dõi yêu cầu dữ liệu; hạn xử lý do chính sách xác định. |

### 8 2 Validation và lỗi

| Trường hoặc tình huống | Quy tắc đề xuất | Phản hồi |
|---|---|---|
| Họ tên | 1–100 ký tự sau trim, Unicode, cho phép dấu và tên quốc tế; không bắt buộc tách họ tên | Lỗi ngay trường; không tự sửa mất dấu. |
| Email | Định dạng hợp lệ và tối đa 254 ký tự; quy tắc chuẩn hóa định danh phải nhất quán | Yêu cầu xác minh khi dùng để đăng nhập hoặc liên hệ chính. |
| Số điện thoại | Chuẩn hóa theo mã quốc gia được hỗ trợ; không hardcode chỉ 10 số nếu có khách quốc tế | Thông báo định dạng và mã quốc gia; xác minh trước đổi định danh. |
| Mật khẩu | Đề xuất tối thiểu 12 ký tự, cho phép dài ít nhất 64 và password manager; chính sách cuối theo D10 | Không ghi log; lỗi chung khi xác thực; không gửi mật khẩu qua email. |
| Ngày sinh | Ngày thực, không trong tương lai; hạn tuổi và người đại diện cần D07 | Không dùng ngày sinh tự khai làm bằng chứng định danh. |
| Ngày giờ lịch | Máy chủ xác định hiện tại, giờ mở, sức chứa và cutoff | SLOT_UNAVAILABLE hoặc HOLD_EXPIRED và cho chọn lại. |
| Số lượng và giá | Số lượng nguyên dương, giới hạn theo SKU; giá từ máy chủ; VND integer | INVALID_QUANTITY hoặc PRICE_CHANGED; yêu cầu xác nhận lại. |
| Ghi chú | Đề xuất tối đa 1000 ký tự; nội dung HTML xử lý như text | Không thực thi script; không chứa trong URL hoặc analytics. |
| File bằng chứng | Đề xuất JPG/PNG/PDF tối đa 10 MB/file, 5 file/yêu cầu; cần D06 duyệt | Kiểm MIME thực, quét tệp, chặn file nguy hiểm, lưu riêng có quyền. |
| Ghi đồng thời | Mỗi đối tượng có version hoặc kiểm tra điều kiện tương đương | VERSION_CONFLICT; tải lại và cho người dùng xem thay đổi. |
| Mất quyền hoặc đối tượng | Không lộ dữ liệu ngoài phạm vi, kể cả qua lỗi | UNAUTHENTICATED, FORBIDDEN hoặc NOT_FOUND theo chính sách chống dò. |
| Lỗi tích hợp | Tách pending khỏi failed và timeout | PAYMENT_PENDING hoặc PROVIDER_UNAVAILABLE; có mã hỗ trợ và retry an toàn. |

### 8 3 Lưu trữ và vòng đời

Phân loại dữ liệu thành công khai, cá nhân, sức khỏe nhạy cảm, giao dịch tài chính, bí mật tích hợp và audit. Mỗi loại phải có chủ sở hữu, mục đích, quyền truy cập, nơi lưu, thời hạn, cơ chế backup và xử lý hết hạn. Các thời hạn cụ thể là D08, không áp dụng một thời hạn duy nhất cho mọi dữ liệu. Bản sao lưu hết hạn theo vòng đời riêng; sau phục hồi phải tái áp dụng danh sách xóa/khóa cần thiết. Môi trường kiểm thử chỉ dùng dữ liệu giả hoặc đã xử lý theo chính sách, không sao chép tự do dữ liệu thật.

## 9 Giao diện ngoài và tích hợp

| Tích hợp | Dữ liệu và hành vi | Khi lỗi và điều kiện bật |
|---|---|---|
| Email SMS OTP | Định danh liên hệ đã xác minh, mã có hạn; callback gửi nếu có | Rate limit, retry có backoff, không lộ OTP; provider và chi phí là D05. |
| Push | Token thiết bị và nội dung ít nhạy cảm; deep link có kiểm tra quyền | Gửi lỗi không làm hỏng giao dịch; token sai bị bỏ; có inbox nếu thuộc P1. |
| Cổng thanh toán | Tạo attempt, redirect/deep link, webhook, truy vấn, hoàn và đối soát | Nhà cung cấp D05; kiểm chữ ký, replay, số tiền và ID; có sandbox trước production. |
| Bản đồ địa chỉ | Tọa độ cơ sở, vị trí người dùng khi cho phép, geocoding nếu có | Không có quyền vẫn nhập địa chỉ; giới hạn quota, fallback danh sách. |
| Đơn vị vận chuyển | Thông tin tối thiểu giao nhận, phí, tracking và callback trạng thái | Chưa tích hợp có thể nhập mã và cập nhật có quyền; không giả trạng thái tự động. |
| Apple Google | Token đăng nhập và thông tin đã được cấp | Xác thực issuer/audience/nonce; lỗi cho đăng nhập thường; bật ở P1. |
| Kho và phần mềm phòng khám | Đồng bộ theo hợp đồng dữ liệu nếu có | Chưa nằm trong baseline; cần chọn nguồn dữ liệu chủ và xử lý xung đột trước tích hợp. |
| Analytics vận hành | Sự kiện ẩn danh hoặc được giảm thiểu và consent phù hợp | Không gửi đáp án sàng lọc, chẩn đoán, tên, số điện thoại hoặc token vào nền tảng đo lường. |

### 9 1 Hợp đồng API ở mức yêu cầu

Các nhóm tài nguyên cần có gồm auth, profile, consents, clinics, services, availability, appointment holds, appointments, screenings, products, cart, order quotes, orders, payment attempts, refunds, articles, favorites, notifications, staff encounters, admin configuration và audit. Đây là phân rã nghiệp vụ, không ép buộc kiến trúc hoặc công nghệ cụ thể.

• Mọi API ghi giao dịch phải xác thực và kiểm quyền, xác minh dữ liệu ở máy chủ và nhận correlation ID. Các API tạo lịch/đơn/attempt/hoàn hỗ trợ idempotency; cùng key khác payload phải bị từ chối.

• Danh sách có phân trang, lọc và sắp xếp ổn định; thời gian ISO 8601, tiền có amount và currency, ID bất biến; không trả trường y tế thừa cho vai trò vận hành.

• Lỗi trả mã nghiệp vụ, thông điệp phù hợp người dùng và lỗi từng trường; không trả stack trace, secret hoặc dữ liệu người khác.

• Webhook phải xác minh nguồn, chữ ký và chống phát lại; lưu sự kiện trước xử lý và đánh dấu kết quả; khả năng xử lý sai thứ tự được kiểm thử.

• Thay đổi schema tương thích với bản app còn hỗ trợ; phiên bản API và kế hoạch ngừng hỗ trợ được thông báo trước theo D11.

## 10 Yêu cầu phi chức năng

Các chỉ tiêu dưới đây là mục tiêu đề xuất để định lượng nghiệm thu, chưa phải SLA đã cam kết. PO và trưởng kỹ thuật phải xác nhận tải, thiết bị, ngân sách và mô hình đo ở D10 trước khi phát triển. Không dùng kết quả đo local thay cho kiểm thử môi trường gần production.

| Mã | Nhóm | Mục tiêu | Cách kiểm chứng |
|---|---|---|---|
| NFR-01 | Hiệu năng tương tác | p95 API đọc ≤ 1 giây, ghi thông thường ≤ 2 giây, chưa gồm thời gian nhà cung cấp ngoài; lỗi hệ thống < 1% ở tải mục tiêu. | Đo tải 30 phút sau warmup, 200 người dùng đồng thời, hỗn hợp 70% đọc/20% lịch/10% đơn; cấu hình dữ liệu và hạ tầng được chốt trước test. |
| NFR-02 | Tải cạnh tranh | Không trùng slot vượt sức chứa, không âm tồn hoặc hoàn vượt số đã thu. | 100 yêu cầu đồng thời cho slot cuối hoặc SKU còn 1; chỉ một giao dịch chiếm tài nguyên; retry và timeout vẫn bảo toàn bất biến. |
| NFR-03 | Hiệu năng giao diện | Web trang chính đạt LCP p75 ≤ 2.5 giây và CLS ≤ 0.1 trong điều kiện thiết bị/mạng được chốt; app có phản hồi thao tác tức thời và trạng thái chờ rõ. | Đo trên tối thiểu một Android tầm trung, một iPhone được hỗ trợ và web mobile; không gộp thời gian tải ảnh nặng với dữ liệu đã cache. |
| NFR-04 | Khả dụng | Đề xuất 99.5% mỗi tháng cho API giao dịch, cách tính bảo trì theo thỏa thuận. | Theo dõi tổng phút sẵn sàng bằng probe có xác thực; báo sự cố và phân biệt phụ thuộc bên ngoài; báo cáo tháng. |
| NFR-05 | Khôi phục | Mục tiêu đề xuất RPO ≤ 15 phút, RTO ≤ 4 giờ cho dữ liệu giao dịch; backup được mã hóa và tách quyền. | Diễn tập khôi phục vào môi trường riêng, kiểm tra lịch/đơn/tiền và đối soát với provider trước mở ghi trở lại. |
| NFR-06 | Bảo mật tài khoản | TLS cho truyền dữ liệu; mật khẩu băm bằng cơ chế phù hợp; token/secret không trong log; MFA bắt buộc cho quyền quản trị và hoàn tiền khi vận hành. | Kiểm thử chiếm quyền, rate limit, CSRF nếu dùng cookie, session fixation, thu hồi phiên và lộ token; không có lỗi nghiêm trọng chưa xử lý trước phát hành. |
| NFR-07 | Phân quyền và riêng tư | Kiểm quyền đối tượng trên 100% API nhạy cảm và đường tải file; tối thiểu hóa dữ liệu; mã hóa dữ liệu nhạy cảm lưu trữ theo thiết kế được duyệt. | Kiểm thử chéo tài khoản, cơ sở và vai trò; không đọc được bằng đổi ID, URL file, export hoặc search. |
| NFR-08 | Tiếp cận và người lớn tuổi | Mục tiêu WCAG 2.2 AA cho luồng chính; text thường tương phản ≥ 4.5:1, phóng 200%, hỗ trợ bàn phím và screen reader; mục tiêu chạm app ≥ 44×44 đơn vị hiển thị. | Rà soát thủ công đăng nhập/sàng lọc/đặt lịch/checkout, focus, lỗi form, nhãn hình cơ thể; màu không là phương tiện báo trạng thái duy nhất. |
| NFR-09 | Tương thích và responsive | Đề xuất web từ 360 px đến 1920 px; Chrome Edge Safari hai bản ổn định gần nhất, Firefox bản ổn định; app iOS/Android mức tối thiểu chốt D11. | Ma trận thiết bị có viewport, OS, browser; không mất CTA hoặc tràn ngang luồng chính; test bàn phím ảo và font lớn. |
| NFR-10 | Toàn vẹn và idempotency | Các bất biến tiền, tồn, lịch và quyền phải tồn tại khi crash, retry và sự kiện sai thứ tự. | Fault injection sau giữ tài nguyên/trước commit/sau commit; đối soát không tạo bút toán hoặc giao dịch trùng. |
| NFR-11 | Quan sát vận hành | Có metrics, trace/correlation, cảnh báo lỗi provider, webhook tồn đọng, quá hạn giữ chỗ, job và bất biến dữ liệu. | Mô phỏng lỗi và xác nhận cảnh báo đến người trực theo tuyến được duyệt; log không chứa dữ liệu nhạy cảm không cần thiết. |
| NFR-12 | Quản lý thay đổi | Cấu hình và rule có version, người duyệt, hiệu lực và rollback; deployment có migration và kiểm tương thích app. | Thực hiện rollback ở staging; dữ liệu lịch sử đọc được; thay đổi rule không sửa kết quả cũ. |
| NFR-13 | Địa phương hóa | Nội dung cơ sở bằng tiếng Việt có dấu; tiền VND, ngày giờ hiển thị rõ và hỗ trợ Unicode; không hardcode nội dung vào ảnh. | Tên dài và dấu tiếng Việt không bị cắt; UTC/múi giờ không lệch lịch tại biên ngày; số tiền hiển thị thống nhất. |
| NFR-14 | Dữ liệu và tuân thủ | Trước production phải có danh mục dữ liệu, mục đích, cơ sở xử lý, nơi lưu, thời hạn và quy trình quyền dữ liệu do bên phụ trách phê duyệt. | Kiểm bộ tài liệu và cấu hình tương ứng, diễn tập yêu cầu dữ liệu; không tuyên bố tuân thủ chỉ dựa vào checklist kỹ thuật. |
| NFR-15 | Nội dung chuyên môn | Mọi rule, mức cảnh báo, lời khuyên và danh mục chuyên môn có người sở hữu và duyệt; dữ liệu demo bị loại khỏi production. | Đối chiếu version và quyết định duyệt; chạy test case chuyên môn; thiếu phê duyệt chặn bật tính năng tương ứng. |

## 11 Truy vết và nghiệm thu

### 11 1 Ma trận truy vết nhóm

| Nhóm | SCR tương ứng | FR | BR | UAT |
|---|---|---|---|---|
| Tài khoản và quyền | W14 W15 M03 A02 | FR-AUT và FR-ADM-01 | BR-01 BR-20 | UAT-01 UAT-02 UAT-15 |
| Sàng lọc | W02 W03 M05 M06 A06 | FR-SCR và FR-ADM-05 | BR-02 BR-03 | UAT-03 UAT-04 |
| Phòng khám và lịch | W04 đến W07 M07 M08 M11 S02 A03 | FR-CLI và FR-BKG và FR-STF | BR-04 BR-05 BR-12 | UAT-05 đến UAT-08 |
| Sản phẩm và giỏ | W08 W09 W10 M12 A04 | FR-CAT và FR-CRT và FR-ADM-03 | BR-07 BR-09 | UAT-09 UAT-10 |
| Đơn và thanh toán | W11 W12 M09 M12 A05 A08 | FR-ORD và FR-ADM-04 và FR-ADM-08 đến 11 | BR-06 BR-08 BR-10 BR-11 BR-21 | UAT-10 đến UAT-13 và UAT-21 đến UAT-22 |
| Kiến thức và tài khoản | W13 W15 M10 M13 A06 | FR-CMS và FR-ACC | BR-03 BR-13 BR-16 | UAT-14 UAT-16 |
| Hồ sơ chuyên môn | S03 W15 M10 | FR-MED và FR-ACC-02 | BR-13 BR-20 | UAT-14 UAT-15 |
| Báo cáo và vận hành | S01 S04 A01 A07 M14 | FR-RPT FR-NTF FR-MOB FR-ADM-06 đến 07 | BR-15 BR-17 đến 19 | UAT-17 đến UAT-20 |

Tiền tố W, S, A, M trong bảng là phần rút gọn của SCR-W, SCR-S, SCR-A, SCR-M. Mỗi FR có tiêu chí riêng tại mục 6; UAT dưới đây kiểm tra hành trình liên kết và ngoại lệ quan trọng. Bộ test chi tiết phải phân rã từ từng tiêu chí FR và NFR, không chỉ từ các đường đi thành công.

### 11 2 Kịch bản UAT đầu cuối

#### UAT-01 Đăng ký và khôi phục

Điều kiện và thao tác: Có định danh chưa dùng; đăng ký, xác minh, đăng xuất, quên mật khẩu, dùng token hai lần.

Kết quả phải đạt: Một tài khoản; token dùng lần hai bị từ chối; phiên cũ bị thu hồi theo chính sách.

Truy vết: FR-AUT-01 đến 04.

#### UAT-02 Chặn truy cập chéo

Điều kiện và thao tác: Hai khách và hai cơ sở; thay ID lịch/đơn/hồ sơ/file, đổi role hoặc clinic_id trong payload.

Kết quả phải đạt: Không trả dữ liệu ngoài quyền; log có đối tượng/tác nhân phù hợp; không tự nâng quyền.

Truy vết: FR-ADM-01 FR-ACC-02 NFR-07.

#### UAT-03 Sàng lọc hợp lệ

Điều kiện và thao tác: Bộ câu hỏi và rule được duyệt; chọn đầu gối, trả lời đủ, xem kết quả và đặt lịch.

Kết quả phải đạt: Kết quả đúng test case, nhãn tham khảo và version; dịch vụ gợi ý đúng ánh xạ.

Truy vết: FR-SCR-01 đến 06.

#### UAT-04 Sàng lọc ngoại lệ

Điều kiện và thao tác: Thiếu câu, đổi nhánh, rút đồng ý, rule bị tắt hoặc có cảnh báo ưu tiên.

Kết quả phải đạt: Không tính đáp án ẩn; không tạo kết quả đoán; cảnh báo theo rule; không gửi dữ liệu khi chưa đồng ý.

Truy vết: FR-SCR-01 đến 07.

#### UAT-05 Đặt lịch chuẩn

Điều kiện và thao tác: Cơ sở/dịch vụ hợp lệ còn slot; đi năm bước và bấm xác nhận nhiều lần.

Kết quả phải đạt: Một lịch và một lần chiếm sức chứa; biên nhận và lịch sử khớp trên web/app.

Truy vết: FR-BKG-01 đến 06.

#### UAT-06 Tranh slot và hết hạn

Điều kiện và thao tác: Hai khách cùng slot còn 1; một hold hết hạn; tiếp tục xác nhận từ màn hình cũ.

Kết quả phải đạt: Không vượt sức chứa; hold cũ bị từ chối; slot được giải phóng đúng một lần.

Truy vết: FR-BKG-02 BR-04.

#### UAT-07 Đổi hủy và hoàn lịch

Điều kiện và thao tác: Lịch đã xác nhận; đổi sang slot vừa hết, sau đó hủy lịch đã trả trước nếu bật.

Kết quả phải đạt: Đổi lỗi giữ lịch cũ; hủy theo policy; tiền đi vào yêu cầu hoàn, không báo đã hoàn khi pending.

Truy vết: FR-BKG-07 FR-ORD-08.

#### UAT-08 Tiếp đón và khóa ca

Điều kiện và thao tác: Lịch hôm nay; check in hai lần, phân công bác sĩ, đóng ca còn lịch và hoàn tất khám.

Kết quả phải đạt: Một encounter; chặn phân công sai; danh sách lịch ảnh hưởng; chuyển trạng thái có quyền.

Truy vết: FR-STF-01 đến 04.

#### UAT-09 Giỏ nhiều thiết bị

Điều kiện và thao tác: Giỏ khách và giỏ đăng nhập có cùng SKU; gộp, sửa hai thiết bị, sản phẩm hết hàng.

Kết quả phải đạt: Không cộng lặp hoặc mất thay đổi âm thầm; báo điều chỉnh và không mua vượt tồn.

Truy vết: FR-CRT-01 đến 02.

#### UAT-10 Tính giá và tồn

Điều kiện và thao tác: SKU tồn 1, mã còn 1 lượt; hai checkout đồng thời; client sửa tổng tiền.

Kết quả phải đạt: Máy chủ tính lại; chỉ một đơn giữ tài nguyên; lỗi rollback lượt và tồn, tổng không âm.

Truy vết: FR-ORD-01 đến 03.

#### UAT-11 Online và callback

Điều kiện và thao tác: Đơn pending; giả redirect thành công; gửi callback hợp lệ, lặp, sai số tiền và sai thứ tự.

Kết quả phải đạt: Chỉ bằng chứng hợp lệ cập nhật PAID; không tạo lặp; sai tiền vào ngoại lệ.

Truy vết: FR-ORD-04 FR-ORD-08.

#### UAT-12 Thanh toán muộn mất mạng

Điều kiện và thao tác: Khách đóng app sau trả tiền; callback đến sau hết hạn giữ tài nguyên.

Kết quả phải đạt: Khôi phục cùng mã giao dịch; không tự oversell/overbook; có đối soát và xử lý theo policy.

Truy vết: FR-ORD-04 FR-ORD-08 FR-MOB-02 đến 03.

#### UAT-13 COD hủy trả và hoàn

Điều kiện và thao tác: COD chưa thu; đơn online đã thu; hủy trước giao, giao lỗi và hoàn một phần lặp.

Kết quả phải đạt: COD không tạo hoàn giả; tồn chỉ nhập lại khi đủ điều kiện; tổng hoàn không vượt số thu.

Truy vết: FR-ORD-05 đến 08 FR-ADM-04.

#### UAT-14 Hồ sơ và nội dung

Điều kiện và thao tác: Bác sĩ lưu nháp rồi chốt và sửa; biên tập soạn bài chưa duyệt.

Kết quả phải đạt: Nháp không hiện cho khách; sửa thành phụ lục; bài chưa duyệt không công khai; không sửa chẩn đoán bằng tài khoản khách.

Truy vết: FR-MED-01 đến 04 FR-CMS-02.

#### UAT-15 Thu hồi quyền và audit

Điều kiện và thao tác: Nhân viên đang mở hồ sơ; admin khóa hoặc bỏ quyền; nhân viên gọi lại API và export.

Kết quả phải đạt: Bị chặn ngay ở máy chủ; audit lưu đầy đủ và không lộ nội dung bí mật.

Truy vết: FR-AUT-04 FR-ADM-01 FR-ADM-07.

#### UAT-16 Quyền dữ liệu

Điều kiện và thao tác: Khách tắt marketing, yêu cầu dữ liệu và đóng tài khoản có giao dịch mở.

Kết quả phải đạt: Ngừng marketing; cấp mã yêu cầu; xử lý nghĩa vụ còn mở theo policy; không xóa lịch sử tùy tiện.

Truy vết: FR-ACC-04 FR-NTF-03.

#### UAT-17 Dashboard và export

Điều kiện và thao tác: Dữ liệu mẫu gồm lịch đổi/hủy, đơn hoàn, COD và thanh toán lỗi trong hai múi giờ/kỳ.

Kết quả phải đạt: Chỉ số theo đúng căn cứ thời gian; không đếm đổi lịch hai lần; thu tiền tách doanh thu; export đúng phạm vi.

Truy vết: FR-RPT-01 đến 02 BR-18 đến 19.

#### UAT-18 Thông báo và provider lỗi

Điều kiện và thao tác: Giao dịch đã commit, gửi tin lỗi, retry rồi đổi/hủy lịch trước nhắc.

Kết quả phải đạt: Giao dịch vẫn tồn tại; không trùng gửi; nhắc cũ bị hủy; có log và hàng đợi xử lý.

Truy vết: FR-NTF-01 đến 03 FR-ADM-07.

#### UAT-19 Tiếp cận và mobile

Điều kiện và thao tác: Dùng bàn phím/screen reader, phóng 200%, font lớn, từ chối vị trí và mạng yếu.

Kết quả phải đạt: Hoàn tất luồng chính; không mất CTA, không crash; có phương án nhập địa chỉ và trạng thái chưa xác nhận.

Truy vết: FR-MOB-01 đến 04 NFR-08 đến 09.

#### UAT-20 Khôi phục và đối soát

Điều kiện và thao tác: Backup, phát sinh giao dịch, mô phỏng sự cố, phục hồi và replay webhook.

Kết quả phải đạt: Đạt RPO/RTO đã duyệt; không trùng tiền/tồn/lịch; đối soát trước mở lại ghi.

Truy vết: FR-ORD-08 NFR-05 NFR-10.

#### UAT-21 Quản trị vận đơn và giao thất bại

Điều kiện và thao tác: Đơn được xác nhận đủ tồn; Admin có quyền tạo vận đơn, lọc danh sách, cập nhật chờ bàn giao → đã bàn giao → đang vận chuyển → đang giao → giao thất bại → giao lại → đã giao. Thử cập nhật bằng tài khoản không quyền, tạo vận đơn trùng, hủy sau bàn giao và cập nhật song song.

Kết quả phải đạt: Một vận đơn hoạt động; transition và quyền được kiểm tra; lý do thất bại và từng lần phát được lưu; lịch sử không mất. Khách thấy đúng tiến trình web/app. COD vẫn chưa thu cho tới khi có chứng từ/đối soát; cập nhật giao hàng không tự đổi tiền. Truy vết: FR-ADM-08 đến FR-ADM-11, FR-ORD-05, BR-21.

#### UAT-22 Đồng bộ vận chuyển hoàn về và hiệu chỉnh

Điều kiện và thao tác: Gửi callback giả, trùng, thiếu mốc và sai thứ tự; gửi mốc đang giao sau đã giao; gửi hai mốc kết thúc mâu thuẫn. Mô phỏng hãng lỗi và giao thất bại chuyển hoàn; xác nhận nhận kho lặp; người có quyền hiệu chỉnh mốc sai bằng chứng cứ.

Kết quả phải đạt: Không lùi trạng thái vì callback cũ; mâu thuẫn vào hàng đợi, không ghi đè; chỉ sự kiện hợp lệ gửi thông báo một lần. Hoàn về chưa kiểm kho không tăng tồn bán; nhận kho lặp không tăng tồn hai lần; tiền hoàn được xử lý riêng. Hiệu chỉnh giữ sự kiện gốc và audit. Truy vết: FR-ADM-09 đến FR-ADM-11, FR-ORD-07 đến FR-ORD-08, BR-07, BR-11, BR-21.

### 11 3 Điều kiện nghiệm thu bản phát hành

• 100% yêu cầu P0 được duyệt có test case truy vết và đạt trên môi trường UAT; P1 chưa làm phải được liệt kê rõ trong release scope và không có CTA dẫn tới chức năng giả.

• Không còn lỗi chặn hoặc nghiêm trọng liên quan mất dữ liệu, quyền, tiền, tồn hoặc lịch; các lỗi còn lại có người chấp nhận, tác động và kế hoạch xử lý.

• Các bất biến giao dịch được kiểm thử đồng thời và lỗi mạng; tích hợp thanh toán, thông báo và đối soát đã chạy sandbox và kiểm tra cấu hình production.

• Quy tắc chuyên môn, nội dung sức khỏe, chính sách giao dịch và xử lý dữ liệu có phê duyệt; có dữ liệu danh mục thật và không còn số liệu demo.

• Đã diễn tập backup/restore, có người trực, runbook ngoại lệ, monitoring và cách khóa tính năng khi có sự cố; tài liệu hỗ trợ và đào tạo nội bộ hoàn tất.

## 12 Kế hoạch phát hành và điều kiện sẵn sàng

| Giai đoạn | Kết quả | Điều kiện ra |
|---|---|---|
| Khóa nghiệp vụ | Chốt D01 đến D11, mô hình quyền, chính sách lịch/đơn và phạm vi y khoa | PO cùng chủ thể chịu trách nhiệm ký baseline; mọi TBD chặn được giải quyết hoặc loại khỏi release. |
| Thiết kế UX và dữ liệu | Luồng đầy đủ cho các SCR thuộc release, trạng thái rỗng/lỗi, mô hình dữ liệu và hợp đồng API | Có trace SCR→FR, nội dung chuyên môn được duyệt, review accessibility và kỹ thuật. |
| P0 cơ sở | Tài khoản, sàng lọc rule đã duyệt, cơ sở/đặt lịch, sản phẩm/giỏ/đơn/thanh toán, CMS, vận hành và audit | P0 đạt UAT và NFR đã chốt; hồ sơ lâm sàng nâng cao có thể tắt nếu chưa sẵn sàng. |
| P1 đầy đủ theo sitemap | Lịch sử sàng lọc, yêu thích, đánh giá, map, hồ sơ công bố, kê đơn nếu được duyệt, inbox và self service hoàn | Phê duyệt chuyên môn và policy tương ứng; P1 có UAT và kiểm quyền riêng. |
| Pilot và triển khai | Chạy thử một cơ sở và nhóm người dùng được chọn; đối soát hàng ngày trong pilot | Sai lệch được giải quyết; vận hành xác nhận, có rollback và quyết định go live. Tuyến triển khai cụ thể TBD. |

### 12 1 Definition of Ready cho mỗi chức năng

Một chức năng sẵn sàng phát triển khi có FR được duyệt, chủ sở hữu quyết định, màn hình và trạng thái tương ứng, validation, quyền cấp đối tượng, dữ liệu/nguồn chủ, trạng thái và quy tắc, tích hợp sandbox nếu cần, tiêu chí chấp nhận và test data. Không dùng thiết kế màn hình đẹp làm điều kiện duy nhất để bắt đầu build.

### 12 2 Quản lý thay đổi

Mỗi thay đổi sau baseline cần mã change request, lý do, FR/SCR/BR/NFR bị ảnh hưởng, tác động dữ liệu và migration, chi phí/tiến độ, rủi ro và người duyệt. BA cập nhật truy vết; QA cập nhật test; UX cập nhật trạng thái; kỹ thuật kiểm tương thích app. Chỉ thay đổi đã được chấp thuận mới vào phạm vi release, trừ xử lý khẩn cấp theo quy trình sự cố đã thống nhất.

## 13 Giả định rủi ro và quyết định cần chốt

### 13 1 Danh sách quyết định

| Mã | Quyết định | Chủ trì | Nội dung cần chốt | Thời điểm |
|---|---|---|---|---|
| D01 | Phạm vi sản phẩm và phát hành | PO | Xác nhận toàn bộ sitemap, P0/P1 và kênh web/iOS/Android; có bán sản phẩm thật ngay bản đầu không | Trước thiết kế chi tiết |
| D02 | Mô hình cơ sở và tài khoản | PO và vận hành | Một đơn vị nhiều cơ sở hay nền tảng nhiều đơn vị; ai sở hữu bệnh nhân; quyền chia sẻ giữa cơ sở | Chặn dữ liệu và quyền |
| D03 | Sàng lọc chuyên môn | Người phụ trách y khoa | Vùng cơ thể, câu hỏi, công thức, mức nguy cơ, cảnh báo, nội dung và test case; một/nhiều vùng; có cần đăng nhập | Chặn sàng lọc |
| D04 | Đặt lịch | Quản lý cơ sở và PO | Xác nhận tự động/thủ công; TTL, sức chứa, tài nguyên; đổi/hủy/cutoff/vắng; trả tại cơ sở hay trước | Chặn booking |
| D05 | Thanh toán và thông báo | Tài chính kỹ thuật và PO | Provider, COD/chuyển khoản/online, thời hạn thanh toán, đối soát, hoàn; kênh OTP/nhắc và chi phí | Chặn giao dịch tích hợp |
| D06 | Thương mại kho và logistics | Vận hành và tài chính | SKU/lô/hạn dùng; giá đã gồm thuế chưa; ưu đãi; phí/vùng giao; hãng và bảng ánh xạ trạng thái, ETA, số lần giao lại, quyền hiệu chỉnh, bằng chứng giao/hoàn; đổi trả/hoàn một phần và file bằng chứng | Chặn commerce |
| D07 | Hồ sơ và chuyên môn khám | Chuyên môn và vận hành | Có bác sĩ, kê đơn điện tử hoặc chỉ tóm tắt; chữ ký và sửa hồ sơ; trẻ em/người đại diện; tạo tại quầy và gộp bệnh nhân | Chặn hồ sơ và kê đơn |
| D08 | Dữ liệu và nghĩa vụ áp dụng | Phụ trách dữ liệu và bên pháp lý | Mục đích/cơ sở xử lý, đồng ý, nơi lưu, thời hạn từng loại, quyền dữ liệu, backup và truy cập hỗ trợ | Chặn production dữ liệu thật |
| D09 | Nội dung và đánh giá | PO chuyên môn và biên tập | Nguồn bài, người duyệt, điều kiện đánh giá, cách tính sao, kiểm duyệt và xử lý phản ánh | Trước xuất bản và đánh giá |
| D10 | Chất lượng và vận hành | Kỹ thuật QA bảo mật và PO | Tải mục tiêu, SLA, RPO/RTO, chính sách mật khẩu/MFA, ngân sách, monitoring và mức lỗi được chấp nhận | Trước chốt kiến trúc và kế hoạch test |
| D11 | Nền tảng và phân phối app | PO UX và kỹ thuật | OS tối thiểu, browser, deep link, phiên bản API, lịch phát hành và cơ chế bắt buộc cập nhật | Trước thiết kế kỹ thuật app |

### 13 2 Giả định làm việc cần xác nhận

• Ngôn ngữ đầu tiên là tiếng Việt, tiền giao dịch VND, các cơ sở chính tại Việt Nam; chưa suy ra nghĩa vụ pháp lý cụ thể từ giả định này.

• Một khách tự đặt cho bản thân; tạo lịch tại quầy do nhân viên thực hiện theo quy trình riêng. Quản lý người phụ thuộc chưa nằm trong bản cơ sở.

• Web và app sử dụng chung nguồn dữ liệu nghiệp vụ và tài khoản; không yêu cầu cùng công nghệ giao diện.

• Sàng lọc dùng bộ quy tắc được chuyên môn duyệt thay vì mô hình AI tự suy luận; chưa có bộ quy tắc thực tế được cung cấp.

• Giá và tỷ lệ trong ảnh chỉ minh họa; ảnh không xác lập chính sách hoàn/hủy, chức năng kê đơn được phép hoặc cam kết hiệu quả điều trị.

• Trả tại cơ sở là mặc định đề xuất cho lịch; trả trước chỉ bật sau khi chốt D04/D05. Sản phẩm hỗ trợ phương thức thanh toán đã ký kết, không mặc định đã có nhà cung cấp.

### 13 3 Rủi ro và biện pháp

| Rủi ro | Tác động | Biện pháp và người phụ trách |
|---|---|---|
| Hiểu kết quả sàng lọc là chẩn đoán | Gây hiểu nhầm, nội dung không được kiểm chứng | Chuyên môn duyệt rule và nhãn; version và test case; PO chặn phát hành khi chưa duyệt. |
| Không chốt quyền cơ sở | Lộ hồ sơ hoặc không vận hành được | PO/chủ dữ liệu duyệt mô hình; kỹ thuật kiểm scope mọi API và export. |
| Trùng lịch tồn hoặc tiền | Mất niềm tin và sai lệch tài chính | Kỹ thuật dùng giao dịch/kiểm đồng thời; QA test tranh chấp; tài chính đối soát và xử lý ngoại lệ. |
| Tích hợp provider không ổn định | Khách đã trả nhưng chưa có xác nhận | Có pending, truy vấn, retry an toàn, hàng đợi ngoại lệ; vận hành có runbook. |
| Phạm vi lâm sàng lớn hơn ảnh | Chậm triển khai, thiếu điều kiện sử dụng hồ sơ/đơn | Tách P1, chốt D07, chỉ bật sau thẩm định; không quảng bá chuẩn hồ sơ khi chưa xác nhận. |
| Thiếu nội dung và dữ liệu thật | Màn hình hoàn chỉnh nhưng không sử dụng được | Lập data checklist cho cơ sở, dịch vụ, giá, SKU, ảnh, bài và rule; chỉ định người nhập và người duyệt. |
| App và web lệch trạng thái | Khách đặt lặp hoặc đọc dữ liệu cũ | Máy chủ là nguồn chủ, đồng bộ theo version, trạng thái cache rõ; QA kiểm đa thiết bị. |
| TBD được hiểu là đã phê duyệt | Đội xây sai kỳ vọng và phát sinh làm lại | BA quản lý decision log, khóa baseline cùng PO; liên kết quyết định chặn với release scope. |

### 13 4 Biên bản phê duyệt baseline

Việc phê duyệt xác nhận phạm vi và tiêu chí trong phiên bản này cùng danh sách ngoại lệ đã ghi nhận, không xác nhận một chức năng đã được xây dựng hoặc đạt kiểm định chuyên môn. Người duyệt điền tên, ngày, quyết định và điều kiện còn lại; không có tên ký sẵn trong bản đề xuất.

| Bên duyệt | Họ tên và ngày | Kết luận và điều kiện |
|---|---|---|
| Product Owner | Chưa xác nhận | Chưa xác nhận |
| Vận hành phòng khám | Chưa xác nhận | Chưa xác nhận |
| Chuyên môn y khoa | Chưa xác nhận | Chưa xác nhận |
| Vận hành thương mại và tài chính | Chưa xác nhận | Chưa xác nhận |
| Phụ trách dữ liệu và pháp lý | Chưa xác nhận | Chưa xác nhận |
| Trưởng kỹ thuật | Chưa xác nhận | Chưa xác nhận |
| QA Lead | Chưa xác nhận | Chưa xác nhận |
