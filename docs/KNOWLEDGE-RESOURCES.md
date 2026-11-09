# Danh mục tài liệu sức khỏe có nguồn

`scripts/data/knowledge-resources.json` chứa 5 bài giới thiệu nguồn đọc của WHO và NIAMS (NIH), với phần tóm lược tiếng Việt ngắn do dự án biên tập. Đây không phải bản sao bài báo gốc, không phải phác đồ điều trị hay hồ sơ chuyên môn. Không gán người duyệt y khoa hoặc tuyên bố bác sĩ BBONE đã phê duyệt.

`scripts/sql/seed-knowledge-resources.sql` dùng cho database local đã có demo fixture. Script có transaction, marker tránh chạy lặp và kiểm tra trùng slug để không ghi đè nội dung biên tập. Giữ các bài demo trong DB nhưng ẩn khỏi catalogue công khai; thêm ArticleRevision đã xuất bản để API references trả nguồn thật.

Phân loại các bản ghi là bài giới thiệu tài liệu bên ngoài, không phải bài hướng dẫn chuyên môn do bác sĩ BBONE soạn. Nếu phát triển thành nội dung chẩn đoán/điều trị, bật RequiresMedicalReview và sử dụng quy trình duyệt chuyên môn trước khi công bố. Ngày kiểm tra nguồn: 09/11/2026.

Nguồn:

- https://www.who.int/news-room/fact-sheets/detail/osteoarthritis
- https://www.who.int/news-room/fact-sheets/detail/low-back-pain
- https://www.who.int/news-room/fact-sheets/detail/musculoskeletal-conditions
- https://www.niams.nih.gov/health-topics/osteoporosis
- https://www.niams.nih.gov/health-topics/exercise-your-bone-health

Ảnh là các ảnh minh họa đã có trong dự án, không lấy ảnh từ nguồn bài viết. Frontend hiển thị tiêu đề nguồn và liên kết mở tài liệu gốc trên mỗi trang chi tiết.
