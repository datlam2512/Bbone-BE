-- Updates the five local knowledge guides while preserving their existing links and article IDs.
BEGIN;
DO $seed$
DECLARE entry jsonb;
DECLARE updated_article "Articles"%ROWTYPE;
BEGIN
 IF NOT EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key"='LocalKnowledgeResources:v1') THEN
   RAISE EXCEPTION 'Import seed-knowledge-resources.sql first';
 END IF;
 IF EXISTS (SELECT 1 FROM "BusinessSettings" WHERE "Key"='LocalKnowledgeResources:v2') THEN
   RETURN;
 END IF;

 FOR entry IN SELECT * FROM jsonb_array_elements($catalog$
[
  {
    "slug": "thoai-hoa-khop-tai-lieu-who",
    "title": "Thoái hóa khớp gối: dấu hiệu, cách đánh giá và hướng chăm sóc",
    "category": "Khớp gối",
    "refs": [
      {
        "Title": "WHO — Osteoarthritis",
        "Url": "https://www.who.int/news-room/fact-sheets/detail/osteoarthritis"
      },
      {
        "Title": "NHS — Osteoarthritis: treatment and support",
        "Url": "https://www.nhs.uk/conditions/osteoarthritis/treatment/"
      },
      {
        "Title": "BVĐK Tâm Anh — Thoái hóa khớp gối",
        "Url": "https://tamanhhospital.vn/benh/thoai-hoa-khop-goi/"
      },
      {
        "Title": "NHS — Knee pain",
        "Url": "https://www.nhs.uk/symptoms/knee-pain/"
      }
    ],
    "content": "Đau gối khi lên cầu thang hoặc đứng dậy khỏi ghế có thể làm thay đổi sinh hoạt hằng ngày. Hiểu triệu chứng, biết lúc nào cần đi khám và chuẩn bị câu hỏi giúp bạn tham gia chủ động hơn vào quá trình chăm sóc.\n\n## Điều gì thay đổi ở khớp gối?\n\nThoái hóa ảnh hưởng đến cả khớp, bao gồm sụn, xương và các cấu trúc quanh khớp. Đau, cứng và hạn chế vận động là những biểu hiện thường được mô tả. Tiền sử chấn thương và tuổi tác có thể liên quan, nhưng riêng việc đau khi đi lại chưa đủ để xác định nguyên nhân. [1] [3]\n\nHãy thử mô tả một việc cụ thể thay cho câu “gối đau nhiều”. Chẳng hạn, bạn có cần vịn tay khi đứng dậy không? Bạn có phải dừng giữa một đoạn đường vốn đi được dễ dàng không? Những thay đổi này giúp cuộc trao đổi khi đi khám cụ thể hơn.\n\n## Bác sĩ đánh giá những gì?\n\nBuổi khám thường bắt đầu bằng bệnh sử và kiểm tra khớp. Bạn có thể được hỏi đau từ khi nào, có chấn thương trước đó hay không và cứng khớp xuất hiện vào lúc nào. Việc có cần chụp hình hay khảo sát thêm phụ thuộc vào tình trạng khi thăm khám. [1] [3]\n\nNếu từng chụp phim hoặc tập phục hồi, hãy mang theo kết quả và ghi lại điều bạn thấy có ích hoặc làm triệu chứng nặng hơn. Có thể hỏi bác sĩ mục tiêu nào nên ưu tiên trước, chẳng hạn đi bộ được xa hơn hay đứng lên dễ hơn.\n\n## Chăm sóc lâu dài hướng đến chức năng\n\nVận động trị liệu có thể gồm tập tăng sức mạnh cơ quanh khớp và hoạt động cải thiện sức bền, với mức phù hợp từng người. Khi cân nặng là yếu tố liên quan, bác sĩ có thể trao đổi về hỗ trợ quản lý cân nặng. Điều trị bằng thuốc hoặc các can thiệp khác cần được cân nhắc theo bệnh nền, tác dụng phụ và mục tiêu chăm sóc. [1] [2]\n\n## Khi nào cần được đánh giá sớm?\n\nNếu gối đột ngột sưng nhiều, bị biến dạng, khóa hoặc khuỵu kèm đau, hay bạn không thể chịu lực, hãy tìm trợ giúp y tế khẩn. Khớp nóng đỏ kèm sốt hoặc rét run cũng cần được đánh giá sớm. [4]"
  },
  {
    "slug": "dau-that-lung-thong-tin-who",
    "title": "Đau thắt lưng: cách theo dõi triệu chứng và khi nào cần đi khám",
    "category": "Cột sống",
    "refs": [
      {
        "Title": "WHO — Low back pain",
        "Url": "https://www.who.int/news-room/fact-sheets/detail/low-back-pain"
      },
      {
        "Title": "NHS — Back pain",
        "Url": "https://www.nhs.uk/conditions/back-pain/"
      }
    ],
    "content": "Đau thắt lưng có thể ảnh hưởng đến việc ngồi làm việc, lái xe, ngủ hoặc chăm sóc gia đình. Một bản ghi ngắn về diễn tiến và khả năng vận động sẽ hữu ích hơn việc chỉ nhớ cơn đau mạnh đến đâu.\n\n## Đau thắt lưng là gì?\n\nĐây là vùng từ dưới bờ sườn đến mông. Triệu chứng có thể ở lưng hoặc lan xuống chân. WHO lưu ý nhiều trường hợp không xác định được một nguyên nhân cấu trúc cụ thể. Khi đánh giá, nhân viên y tế có thể quan tâm cả thời gian đau, khả năng thực hiện công việc và các biểu hiện đi kèm. [1]\n\n## Ghi lại diễn tiến trong sinh hoạt\n\nBắt đầu bằng một mốc dễ nhớ: cơn đau xuất hiện sau hoạt động nào hay tăng lên từ từ? Sau đó, ghi việc khó làm nhất trong ngày. Ví dụ, bạn có thể đứng nấu ăn trong bao lâu, có phải nghỉ giữa đường khi đi bộ hay có thức giấc vì đau. Nếu đau lan xuống chân, ghi rõ bên nào và có kèm tê hoặc yếu hay không.\n\nHãy mang theo thông tin về lần chấn thương gần đây, bệnh nền và thuốc đang dùng. Nếu đau đã từng xảy ra, mô tả lần này giống hoặc khác lần trước ở điểm nào.\n\n## Vận động và phục hồi\n\nHướng dẫn NHS khuyên duy trì hoạt động phù hợp khả năng và tránh nằm nghỉ kéo dài. Nếu một bài tập làm đau nặng hơn, dừng bài tập đó và trao đổi với nhân viên y tế nếu cần. Nếu tình trạng ảnh hưởng công việc hoặc kéo dài, bác sĩ có thể cùng bạn cân nhắc hướng phục hồi phù hợp. [1] [2]\n\n## Khi nào nên liên hệ cơ sở y tế?\n\nNếu đau kéo dài, ảnh hưởng sinh hoạt, tăng về đêm hoặc kèm sụt cân ngoài ý muốn, nên trao đổi với bác sĩ. Đau dữ dội đột ngột, đau tăng nhanh hoặc kèm sốt, rét run cần được đánh giá khẩn. [2]\n\nĐến cấp cứu ngay nếu đau lưng kèm tê hoặc yếu cả hai chân, mất cảm giác quanh vùng sinh dục hay hậu môn, mới thay đổi khả năng tiểu tiện hoặc đại tiện, kèm đau ngực, hoặc bắt đầu sau tai nạn nghiêm trọng. [2]"
  },
  {
    "slug": "loang-xuong-tai-lieu-niams",
    "title": "Loãng xương: hiểu nguy cơ gãy xương và chuẩn bị buổi khám",
    "category": "Sức khỏe xương",
    "refs": [
      {
        "Title": "NIAMS — Osteoporosis",
        "Url": "https://www.niams.nih.gov/health-topics/osteoporosis"
      },
      {
        "Title": "NHS — Osteoporosis",
        "Url": "https://www.nhs.uk/conditions/osteoporosis/"
      }
    ],
    "content": "Nhiều người chỉ nghĩ đến sức khỏe xương sau một lần té ngã. Trao đổi sớm về tiền sử gãy xương, thuốc đang dùng và khả năng giữ thăng bằng giúp bác sĩ có thêm thông tin để đánh giá nguy cơ.\n\n## Vì sao khó nhận ra loãng xương?\n\nLoãng xương làm xương suy giảm sức bền và dễ gãy hơn. Quá trình này thường không gây biểu hiện rõ trước khi xảy ra gãy xương. Các vị trí hay được nhắc đến là cổ tay, vùng hông và đốt sống. Tuổi cao và giai đoạn sau mãn kinh là những yếu tố liên quan, đồng thời nam giới cũng có thể mắc. [1] [2]\n\n## Những thông tin nên mang theo khi đi khám\n\nGhi lại các lần gãy xương trước đây, kể cả khi đã lành. Nếu nhớ, hãy ghi cơ chế chấn thương như ngã từ tư thế đứng hay va chạm mạnh. Tiền sử gia đình, bệnh nền và danh sách thuốc đang dùng cũng có thể giúp đánh giá. Với thuốc corticosteroid dùng kéo dài, hãy cho bác sĩ biết tên và thời gian sử dụng. [2]\n\nBạn có thể mang theo kết quả đo mật độ xương trước đây, nếu có, cùng thời điểm đo. Một câu hỏi thiết thực là kết quả này có thay đổi cách chăm sóc hay kế hoạch theo dõi của mình không.\n\n## Đo mật độ xương và đánh giá nguy cơ\n\nBác sĩ có thể cân nhắc đo mật độ xương bằng DXA và xem xét các yếu tố nguy cơ khác. Việc có cần đo hay điều trị được quyết định trong bối cảnh cụ thể, ví dụ có tiền sử gãy xương và có nguy cơ té ngã hay không. [2]\n\n## Giảm nguy cơ gãy xương trong đời sống\n\nChăm sóc xương có thể gồm dinh dưỡng đủ chất, vận động phù hợp và giảm nguy cơ té ngã. Hãy rà soát lối đi trong nhà, ánh sáng và những chỗ dễ vấp. Nếu từng gãy xương hoặc cảm thấy mất thăng bằng, trao đổi với người có chuyên môn trước khi chọn bài tập. [1] [2]"
  },
  {
    "slug": "van-dong-suc-khoe-xuong-niams",
    "title": "Vận động cho xương chắc khỏe: chịu sức nặng, sức mạnh và thăng bằng",
    "category": "Vận động và phục hồi",
    "refs": [
      {
        "Title": "NIAMS — Exercise for Your Bone Health",
        "Url": "https://www.niams.nih.gov/health-topics/exercise-your-bone-health"
      },
      {
        "Title": "NHS — Osteoporosis prevention",
        "Url": "https://www.nhs.uk/conditions/osteoporosis/prevention/"
      }
    ],
    "content": "Đi bộ, tập sức mạnh và tập thăng bằng phục vụ những mục tiêu khác nhau. Hiểu từng nhóm giúp bạn chọn hoạt động dựa trên khả năng hiện tại và những việc bạn muốn tiếp tục làm hằng ngày.\n\n## Hoạt động chịu sức nặng là gì?\n\nTrong nhóm này, cơ thể nâng đỡ trọng lượng của mình khi vận động trên mặt đất. Đi bộ là một ví dụ dễ hình dung. Mức tác động thay đổi theo hoạt động, nên khi chọn hình thức vận động cần cân nhắc tiền sử té ngã, gãy xương và khả năng vận động. [1] [2]\n\n## Tập sức mạnh hỗ trợ việc gì?\n\nCơ làm việc chống lại lực cản, chẳng hạn từ dây đàn hồi hoặc tạ. Mục tiêu thực tế có thể là đứng dậy khỏi ghế dễ hơn, mang đồ nhẹ hoặc bước lên bậc thềm tự tin hơn. Hãy trao đổi với người hướng dẫn về động tác phù hợp, đặc biệt nếu từng gãy xương hoặc đã được chẩn đoán loãng xương. [1]\n\n## Vì sao cần tập thăng bằng?\n\nGiữ thăng bằng giúp cơ thể ứng phó với những tình huống như đổi hướng hoặc bước qua vật cản. Nếu bạn từng suýt ngã, hãy kể lại hoàn cảnh cụ thể, ví dụ lúc quay người, bước khỏi xe hoặc đi trên nền trơn. Thông tin này giúp người hướng dẫn chọn điểm bắt đầu phù hợp. [1] [2]\n\n## Chọn điểm bắt đầu và theo dõi\n\nGhi một hoạt động bạn muốn duy trì và một khó khăn đang gặp. Ví dụ, bạn muốn đi chợ gần nhà nhưng lo mất thăng bằng khi qua bậc cửa. Có thể hỏi nhân viên y tế nên ưu tiên sức mạnh, thăng bằng hay cần đánh giá thêm. Sau khi bắt đầu, ghi lại mức tự tin, khả năng hoàn thành hoạt động và triệu chứng xuất hiện trong hoặc sau buổi tập.\n\nNgười có loãng xương, tiền sử gãy xương hoặc khó giữ thăng bằng nên trao đổi với bác sĩ hoặc chuyên viên phục hồi về mức tải và động tác phù hợp. [1]"
  },
  {
    "slug": "suc-khoe-co-xuong-khop-who",
    "title": "Sức khỏe cơ xương khớp: theo dõi triệu chứng và chuẩn bị đi khám",
    "category": "Sức khỏe cơ xương khớp",
    "refs": [
      {
        "Title": "WHO — Musculoskeletal health",
        "Url": "https://www.who.int/news-room/fact-sheets/detail/musculoskeletal-conditions"
      },
      {
        "Title": "NHS — Joint pain",
        "Url": "https://www.nhs.uk/symptoms/joint-pain/"
      }
    ],
    "content": "Từ mở nắp chai đến bước xuống cầu thang, nhiều việc hằng ngày cần cơ, xương và khớp phối hợp. Khi thấy khó vận động, bạn có thể bắt đầu bằng cách ghi rõ hoạt động nào thay đổi và thay đổi từ khi nào.\n\n## Sức khỏe cơ xương khớp bao gồm những gì?\n\nWHO dùng khái niệm này cho các vấn đề liên quan đến cơ, xương, khớp và mô liên kết. Ảnh hưởng có thể ngắn hạn sau chấn thương hoặc kéo dài và làm hạn chế sinh hoạt. Phục hồi chức năng hướng đến khả năng vận động và tham gia các hoạt động có ý nghĩa với mỗi người. [1]\n\n## Mô tả triệu chứng sao cho dễ hiểu\n\nChỉ ra vị trí khó chịu cụ thể, cho biết một bên hay cả hai bên và cảm giác có lan sang vùng khác không. Ghi mốc bắt đầu và diễn tiến. Nếu có sưng hoặc cứng khớp, hãy để ý thời điểm xuất hiện, ví dụ ngay khi thức dậy hoặc sau một hoạt động.\n\nThêm một ví dụ về ảnh hưởng thực tế. “Tôi khó nắm tay nắm cửa từ tuần trước” hoặc “Tôi phải dừng giữa cầu thang vì đau” giúp người khám hiểu mức thay đổi so với sinh hoạt bình thường của bạn.\n\n## Chuẩn bị câu hỏi cho buổi khám\n\nMang theo danh sách thuốc, thông tin chấn thương gần đây và kết quả đã có. Bạn có thể hỏi nên theo dõi biểu hiện nào, khi nào cần tái khám và hoạt động nào phù hợp với khả năng hiện tại. Nếu được hướng dẫn tập phục hồi, hãy hỏi cách nhận biết khi cần điều chỉnh mức tập và cách theo dõi tiến bộ.\n\n## Khi nào nên tìm trợ giúp?\n\nĐau khớp ảnh hưởng giấc ngủ hoặc sinh hoạt, kéo dài hay tái phát là những lý do nên trao đổi với bác sĩ. Đau kèm khớp sưng nóng hoặc sốt, rét run cần được đánh giá khẩn. Nếu đau rất nhiều sau chấn thương, khớp biến dạng, hoặc không thể đi lại hay chịu lực, hãy tìm trợ giúp cấp cứu. [2]"
  }
]
$catalog$::jsonb)
 LOOP
   UPDATE "Articles" a
   SET "Title"=entry->>'title', "Category"=entry->>'category', "Content"=entry->>'content',
       "Version"=gen_random_uuid(), "UpdatedAt"=now()
   WHERE a."Slug"=entry->>'slug' AND a."Published" AND a."ApprovedBy" IS NULL
     AND EXISTS (SELECT 1 FROM "Users" u WHERE u."Id"=a."AuthorId" AND u."Email"='editor@bbone.example')
   RETURNING a.* INTO STRICT updated_article;

   UPDATE "ArticleRevisions"
   SET "Status"='Superseded', "Version"=gen_random_uuid(), "UpdatedAt"=now()
   WHERE "ArticleId"=updated_article."Id" AND "Status"='Published';

   INSERT INTO "ArticleRevisions" ("Id","Version","CreatedAt","UpdatedAt","ArticleId","AuthorId","ApprovedBy","Title","Content","CoverImageUrl","ReferencesJson","PublishAt","Status","BaseVersion")
   VALUES (gen_random_uuid(),gen_random_uuid(),now(),now(),updated_article."Id",updated_article."AuthorId",NULL,
           updated_article."Title",updated_article."Content",updated_article."CoverImageUrl",
           (entry->'refs')::text,NULL,'Published',updated_article."Version");
 END LOOP;

 INSERT INTO "BusinessSettings"("Id","Version","CreatedAt","UpdatedAt","Key","Value","Reason")
 VALUES(gen_random_uuid(),gen_random_uuid(),now(),now(),'LocalKnowledgeResources:v2','{"count":5}','Long-form educational articles with numbered references');
END $seed$;
COMMIT;
