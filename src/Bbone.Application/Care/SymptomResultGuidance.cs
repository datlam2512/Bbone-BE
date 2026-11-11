namespace Bbone.Application;

public sealed record SymptomObservation(string Title, string Explanation);

public sealed record SymptomResultGuidance(SymptomObservation[] Observations, string[] NextSteps)
{
    public static SymptomResultGuidance From(SymptomCheckSnapshot result, SymptomDefinition definition)
    {
        var answers = result.Answers;
        var needsImmediateCare = result.Outcome is "Emergency" or "Urgent";
        var observations = new List<SymptomObservation>();

        foreach (var question in definition.Questions.Where(q => q.Trigger == result.Outcome && answers[q.Id] == "Có"))
            observations.Add(Explain(question.Id));

        if (!needsImmediateCare)
        {
            if (answers["adult"] == "Không")
                observations.Add(new("Độ tuổi", "Bảng hỏi này dành cho người từ 18 tuổi. Hãy nhờ người chăm sóc hỗ trợ tìm nơi khám phù hợp với độ tuổi."));

            var duration = answers["duration"] switch
            {
                "Từ 2 tuần trở lên" => "Bạn cho biết triệu chứng đã kéo dài ít nhất hai tuần. Nếu vẫn chưa cải thiện, hãy trao đổi với bác sĩ về diễn tiến từ lúc bắt đầu.",
                "Tái diễn nhiều lần" => "Bạn cho biết triệu chứng đã xuất hiện nhiều lần. Hãy ghi lại khoảng cách giữa các lần và hoạt động thường xảy ra trước đó.",
                _ => "Bạn cho biết triệu chứng mới xuất hiện hoặc kéo dài dưới hai tuần. Hãy để ý triệu chứng đang giảm, giữ nguyên hay tăng lên."
            };
            observations.Add(new("Thời gian và diễn tiến", duration));

            if (answers.Values.Contains("Không chắc"))
                observations.Add(new("Thông tin còn chưa rõ", "Bạn chọn “Không chắc” ở ít nhất một câu. Hãy nói rõ điều bạn chưa xác định được khi trao đổi với nhân viên y tế."));
        }

        var nextSteps = result.Outcome switch
        {
            "Emergency" => new[]
            {
                "Đến cơ sở cấp cứu ngay hoặc gọi cấp cứu địa phương nếu cần hỗ trợ di chuyển.",
                "Khi liên hệ, nói ngay dấu hiệu bạn đang gặp và thời điểm bắt đầu."
            },
            "Urgent" =>
            [
                "Liên hệ cơ sở y tế trong ngày. Khi liên hệ, mô tả ngay dấu hiệu được nêu ở trên.",
                "Nếu xuất hiện dấu hiệu cấp cứu, hãy đến cấp cứu ngay."
            ],
            _ =>
            [
                result.Outcome == "Appointment"
                    ? "Trao đổi với bác sĩ và mang theo tóm tắt câu trả lời nếu thuận tiện."
                    : "Nếu triệu chứng tăng lên, kéo dài, tái diễn hoặc ảnh hưởng sinh hoạt, hãy liên hệ cơ sở y tế.",
                "Ghi lại thời điểm bắt đầu, vị trí khó chịu, hoạt động làm nặng hoặc giảm triệu chứng và mức ảnh hưởng đến sinh hoạt.",
                "Nếu xuất hiện dấu hiệu cần khám khẩn hoặc cấp cứu, hãy tìm trợ giúp y tế theo hướng dẫn trong nguồn tham khảo."
            ]
        };
        return new(observations.ToArray(), nextSteps);
    }

    private static SymptomObservation Explain(string questionId) => questionId switch
    {
        "injury" => new("Dấu hiệu sau chấn thương hoặc khớp thay đổi hình dạng", "Bạn báo có ít nhất một dấu hiệu trong câu hỏi này. Nhân viên y tế cần đánh giá trực tiếp mức độ chấn thương hoặc thay đổi hình dạng."),
        "weight" => new("Không thể đi lại hoặc chịu lực", "Bạn cho biết chân đau đến mức không thể đi lại hoặc đứng chịu lực. Mất khả năng chịu lực là lý do cần được đánh giá ngay."),
        "neurology" => new("Đau lưng kèm thay đổi cảm giác, sức chân hoặc tiểu tiện, đại tiện", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Hãy nói cụ thể dấu hiệu đang gặp khi liên hệ cấp cứu."),
        "chest" => new("Đau lưng kèm đau ngực hoặc sau tai nạn nghiêm trọng", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Hãy mô tả rõ triệu chứng hoặc hoàn cảnh tai nạn khi liên hệ cấp cứu."),
        "hot" => new("Khớp sưng nóng hoặc đau khớp kèm dấu hiệu toàn thân", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Khi liên hệ cơ sở y tế, hãy cho biết khớp có sưng nóng hay bạn đang sốt, rét run hoặc thấy không khỏe."),
        "rapid" => new("Đau lưng dữ dội đột ngột hoặc tăng nhanh", "Diễn tiến đau mà bạn ghi nhận là lý do cần được đánh giá khẩn. Hãy nói rõ cơn đau bắt đầu lúc nào và thay đổi nhanh ra sao."),
        "locking" => new("Đầu gối bị khóa, khuỵu hoặc kêu kèm đau", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Hãy mô tả hiện tượng xảy ra khi đứng, đi lại hay gập gối để nhân viên y tế đánh giá."),
        "arm" => new("Đau vai dữ dội đột ngột hoặc không cử động được tay", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Khi liên hệ cơ sở y tế, hãy mô tả cử động đang bị hạn chế và thời điểm bắt đầu."),
        "impact" => new("Ảnh hưởng sinh hoạt hoặc giấc ngủ", "Bạn cho biết triệu chứng đang ảnh hưởng đến sinh hoạt hoặc giấc ngủ. Hãy mô tả cụ thể việc gì khó thực hiện hoặc bạn bị mất ngủ ra sao."),
        "night" => new("Đau lưng về đêm, không đỡ khi nghỉ hoặc sụt cân ngoài ý muốn", "Bạn báo có ít nhất một dấu hiệu trong nhóm này. Hãy ghi lại dấu hiệu cụ thể để trao đổi với bác sĩ."),
        "worsening" => new("Triệu chứng tăng dần hoặc tái phát", "Diễn tiến bạn ghi nhận là lý do để trao đổi với bác sĩ. Hãy mô tả triệu chứng thay đổi thế nào giữa các lần."),
        _ => new("Dấu hiệu cần lưu ý", "Hãy mô tả câu trả lời này khi trao đổi với nhân viên y tế.")
    };
}
