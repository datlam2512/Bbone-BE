-- Local PostgreSQL article catalogue, written for BBONE with links to Vietnamese originals.
BEGIN;
DO $seed$
DECLARE entry jsonb;
DECLARE editor_id uuid;
DECLARE article_id uuid;
DECLARE article_version uuid;
BEGIN
 IF NOT EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key"='LocalKnowledgeResources:v2') THEN
   RAISE EXCEPTION 'Import seed-knowledge-editorial.sql first';
 END IF;
 SELECT "Id" INTO STRICT editor_id FROM "Users" WHERE "Email"='editor@bbone.example';
 FOR entry IN SELECT * FROM jsonb_array_elements($catalog$
[
  {
    "slug": "te-ban-tay-va-hoi-chung-ong-co-tay",
    "title": "Tê bàn tay về đêm: tìm hiểu hội chứng ống cổ tay",
    "category": "Bàn tay và cổ tay",
    "refs": [
      {
        "Title": "BVĐK Tâm Anh — Hội chứng ống cổ tay",
        "Url": "https://tamanhhospital.vn/benh/hoi-chung-ong-co-tay/"
      }
    ],
    "content": "Tê tay khi ngủ hoặc khó cầm đồ là những thay đổi dễ nhận thấy. Vị trí tê, thời điểm xuất hiện và những việc bị ảnh hưởng là thông tin hữu ích khi đi khám.\n\n## Ống cổ tay nằm ở đâu?\n\nỐng cổ tay là đường hẹp ở cổ tay có dây thần kinh giữa đi qua. Khi dây thần kinh này bị chèn ép, người bệnh có thể thấy tê hoặc châm chích ở ngón cái, ngón trỏ, ngón giữa và một phần ngón áp út. Một số người nhận thấy triệu chứng rõ hơn vào ban đêm. [1]\n\n## Những chi tiết nên ghi lại\n\nThử đánh dấu trên hình bàn tay những ngón bị tê và ghi rõ tay phải, tay trái hay cả hai. Nếu triệu chứng làm bạn thức giấc hoặc khó cài cúc áo, hãy ghi thêm ví dụ đó. Tê tay có thể do nhiều nguyên nhân, nên mô tả vị trí có ích hơn việc tự đặt tên bệnh. [1]\n\n## Buổi khám có thể gồm những gì?\n\nBác sĩ có thể hỏi về chấn thương cổ tay, bệnh nền, công việc và các động tác thường lặp lại. Tùy biểu hiện khi thăm khám, bác sĩ có thể cân nhắc thăm dò dẫn truyền thần kinh để làm rõ tình trạng. Nếu tê tái diễn hoặc tay yếu dần, hãy trao đổi với bác sĩ về bước đánh giá phù hợp. [1]"
  },
  {
    "slug": "dau-got-chan-khi-buoc-xuong-giuong",
    "title": "Đau gót chân khi bước xuống giường: những điều nên theo dõi",
    "category": "Bàn chân và cổ chân",
    "refs": [
      {
        "Title": "Vinmec — Viêm cân gan chân",
        "Url": "https://www.vinmec.com/vie/benh/viem-can-gan-chan-3265"
      }
    ],
    "content": "Cảm giác đau ở những bước đầu tiên sau khi ngủ dậy là một chi tiết đáng ghi lại. Hãy để ý điểm đau nằm dưới gót, sau gót hay lan dọc gan bàn chân.\n\n## Dải cân gan chân có vai trò gì?\n\nDải cân gan chân nằm ở mặt dưới bàn chân và nối vùng gót với phần trước bàn chân. Đau vùng gót khi bắt đầu đi lại sau khi nghỉ là một kiểu biểu hiện được mô tả trong viêm cân gan chân. Cùng một vị trí đau có thể gặp ở những vấn đề khác và cần được xem xét trong bối cảnh cụ thể. [1]\n\n## Ghi lại hoàn cảnh xuất hiện đau\n\nSo sánh cảm giác lúc vừa bước khỏi giường với lúc đã đi lại một thời gian. Ghi xem bạn có vừa đổi giày, tăng quãng đường đi bộ, đứng lâu hơn thường lệ hay có chấn thương hay không. Nếu đau ở cả hai chân, ghi riêng bên nào đau hơn và việc gì khó thực hiện nhất.\n\n## Trao đổi khi đi khám\n\nViệc đánh giá thường dựa vào bệnh sử, vị trí đau và khám bàn chân. Bạn có thể mang theo đôi giày thường dùng hoặc mô tả rõ điều kiện đi lại trong ngày. Hỏi bác sĩ về cách điều chỉnh hoạt động, chọn giày phù hợp và thời điểm cần tái khám nếu triệu chứng vẫn tiếp diễn. [1]"
  },
  {
    "slug": "dau-goi-khi-van-dong",
    "title": "Đau gối khi vận động: cách mô tả vị trí và diễn tiến",
    "category": "Khớp gối",
    "refs": [
      {
        "Title": "Vinmec — Các vấn đề thường gặp ở khớp gối",
        "Url": "https://www.vinmec.com/vie/bai-viet/cac-van-de-thuong-gap-o-khop-goi-vi"
      }
    ],
    "content": "Đau sau một buổi chạy và đau ngay sau khi xoay người có thể cần được đánh giá theo những hướng khác nhau. Ghi đúng hoàn cảnh xuất hiện giúp cuộc trao đổi với bác sĩ cụ thể hơn.\n\n## Vị trí đau có thể gợi ý điều gì?\n\nKhớp gối có xương, sụn chêm, dây chằng và gân phối hợp khi chịu lực. Đau phía trước, phía sau hoặc dọc khe khớp là những mô tả hữu ích. Nguồn của Vinmec trình bày nhiều vấn đề ở các cấu trúc này, trong đó đau vùng trước gối có thể gặp khi gân bánh chè chịu tải lặp lại. [1]\n\n## Nhìn lại những thay đổi gần đây\n\nGhi xem bạn vừa tăng quãng chạy, đổi mặt sân, đổi bài tập hay từng bị xoay gối khi đặt chân xuống đất. Ghi thêm cơn đau xuất hiện trong lúc tập, ngay khi dừng hay vào hôm sau. Nếu có sưng hoặc gối khuỵu, mô tả thời điểm xuất hiện và việc bạn có thể tiếp tục đi lại hay không.\n\n## Chuẩn bị cho lần đánh giá\n\nNếu phải dừng các hoạt động quen thuộc vì đau, hãy kể những việc cụ thể như xuống cầu thang hoặc đứng dậy từ ghế thấp. Có thể hỏi nhân viên y tế nên điều chỉnh hoạt động nào trước và cần dựa vào dấu hiệu nào để quay lại tập luyện. Đau gối có nhiều nguyên nhân và việc đánh giá phụ thuộc vào diễn tiến, chấn thương và kết quả khám. [1]"
  },
  {
    "slug": "co-xuong-khop-khi-lam-viec-van-phong",
    "title": "Đau cổ vai gáy khi làm việc: cách theo dõi trong ngày",
    "category": "Cột sống",
    "refs": [
      {
        "Title": "BVĐK Tâm Anh — Các bệnh xương khớp ở dân văn phòng",
        "Url": "https://tamanhhospital.vn/tin-tuc/cac-benh-xuong-khop-tan-cong-dan-van-phong/"
      }
    ],
    "content": "Khi cổ hoặc vai khó chịu sau nhiều giờ làm việc, thời điểm đau tăng và các động tác bị hạn chế là hai thông tin dễ bắt đầu theo dõi.\n\n## Nhận diện tình huống làm tăng khó chịu\n\nMột ngày làm việc có thể gồm nhiều việc khác nhau như họp trực tuyến, gõ phím và xem điện thoại. Hãy ghi xem triệu chứng bắt đầu trong việc nào, tập trung ở cổ hay vai, có lan xuống tay hay không. Tài liệu của Tâm Anh nêu việc ngồi lâu và ít thay đổi tư thế là những yếu tố cần xem xét. [1]\n\n## Thử điều chỉnh công việc trong khả năng\n\nBạn có thể để ý xem việc đổi tư thế hoặc đứng dậy trong giờ nghỉ có làm mức khó chịu thay đổi không. Nếu thường xuyên phải cúi nhìn màn hình hoặc với tay ra xa để dùng chuột, hãy xem lại cách đặt thiết bị. Ghi kết quả qua vài ngày để có ví dụ cụ thể khi trao đổi với nhân viên y tế. [1]\n\n## Mang theo những thông tin nào khi đi khám?\n\nGhi thời điểm bắt đầu, việc đau có ảnh hưởng giấc ngủ hoặc khả năng quay đầu hay không, và có tê hay yếu tay đi kèm không. Nếu đã thử điều chỉnh bàn làm việc, hãy kể thay đổi nào giúp ích. Các triệu chứng cổ, vai và tay có thể xuất phát từ nhiều vấn đề khác nhau. [1]"
  },
  {
    "slug": "viem-gan-va-dau-khi-lap-lai-dong-tac",
    "title": "Đau khi lặp lại động tác: tìm hiểu các vấn đề về gân",
    "category": "Vận động và phục hồi",
    "refs": [
      {
        "Title": "BVĐK Tâm Anh — Viêm gân",
        "Url": "https://tamanhhospital.vn/benh/viem-gan/"
      }
    ],
    "content": "Đau khi nhấc vật, cầm nắm hoặc lên cầu thang có thể liên quan đến các cấu trúc quanh khớp. Quan sát động tác gây đau giúp mô tả vấn đề cụ thể hơn khi được đánh giá.\n\n## Gân giúp cơ thể vận động thế nào?\n\nGân nối cơ với xương và truyền lực khi cơ co. Những vị trí thường được đề cập trong các vấn đề về gân gồm vai, cổ tay, đầu gối và vùng gót chân. Các hoạt động lặp lại hoặc việc tăng tải có thể là thông tin liên quan trong bệnh sử. [1]\n\n## Phân biệt vị trí đau với hoạt động gây đau\n\nGhi riêng hai điều: bạn đau ở điểm nào và động tác nào làm đau tăng. Ví dụ, một người có thể đau vùng trước gối khi bật nhảy, còn người khác khó chịu ở vai khi đưa tay lên cao. Mô tả càng rõ, người khám càng dễ tập trung vào những động tác cần đánh giá. [1]\n\n## Đặt mục tiêu cho quá trình phục hồi\n\nKhi trao đổi với bác sĩ hoặc chuyên viên phục hồi, hãy nói rõ bạn muốn quay lại việc gì, chẳng hạn xách đồ nhẹ, làm vườn hoặc chơi thể thao. Hỏi cách điều chỉnh mức vận động và dấu hiệu nào cho biết nên dừng hoặc cần đánh giá lại. Hướng chăm sóc phụ thuộc vào vị trí gân và mức ảnh hưởng của triệu chứng. [1]"
  }
]
$catalog$::jsonb)
 LOOP
   IF EXISTS (SELECT 1 FROM "Articles" WHERE "Slug"=entry->>'slug') THEN
     CONTINUE;
   END IF;
   article_id:=gen_random_uuid();
   article_version:=gen_random_uuid();
   INSERT INTO "Articles" ("Id","Version","CreatedAt","UpdatedAt","Title","Slug","Category","Content","CoverImageUrl","AuthorId","ApprovedBy","RequiresMedicalReview","Published")
   VALUES (article_id,article_version,now(),now(),entry->>'title',entry->>'slug',entry->>'category',entry->>'content','',editor_id,NULL,false,true);
   INSERT INTO "ArticleRevisions" ("Id","Version","CreatedAt","UpdatedAt","ArticleId","AuthorId","ApprovedBy","Title","Content","CoverImageUrl","ReferencesJson","PublishAt","Status","BaseVersion")
   VALUES (gen_random_uuid(),gen_random_uuid(),now(),now(),article_id,editor_id,NULL,entry->>'title',entry->>'content','',(entry->'refs')::text,NULL,'Published',article_version);
 END LOOP;
END $seed$;
COMMIT;
