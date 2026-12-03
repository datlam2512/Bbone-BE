namespace Bbone.Application;

public sealed record KnowledgeChunk(string Id, string Title, string Text, string? Url, string Source);

public sealed record KnowledgeHit(KnowledgeChunk Chunk, double Score);

/// <summary>Retrieval for the chat model: the model may only paraphrase what is returned here.</summary>
public interface IHealthKnowledge
{
    Task<IReadOnlyList<KnowledgeHit>> SearchAsync(string query, CancellationToken cancellationToken);
}

/// <summary>
/// Built-in self-care summaries paraphrased from the NHS pages the questionnaire already cites.
/// Deliberately general: no medicines, doses or diagnoses. Published articles are added at runtime.
/// </summary>
public static class HealthKnowledge
{
    const string Joint = "https://www.nhs.uk/symptoms/joint-pain/";
    const string Back = "https://www.nhs.uk/conditions/back-pain/";
    const string Knee = "https://www.nhs.uk/symptoms/knee-pain/";
    const string Shoulder = "https://www.nhs.uk/symptoms/shoulder-pain/";
    const string Neck = "https://www.nhs.uk/conditions/neck-pain/";
    const string Hip = "https://www.nhs.uk/symptoms/hip-pain/";
    const string Ankle = "https://www.nhs.uk/symptoms/foot-pain/ankle-pain/";
    const string Wrist = "https://www.nhs.uk/symptoms/hand-pain/wrist-pain/";
    const string Elbow = "https://www.nhs.uk/symptoms/elbow-and-arm-pain/";
    const string Nhs = "NHS";

    public static readonly IReadOnlyList<KnowledgeChunk> BuiltIn =
    [
        new("nhs-joint-selfcare", "Đau khớp: tự chăm sóc ban đầu",
            "Với đau khớp nhẹ, có thể nghỉ ngơi vùng đau, tránh động tác làm đau tăng, chườm lạnh bọc trong khăn khoảng 20 phút mỗi lần, và vận động nhẹ nhàng khi đỡ đau. Giữ cân nặng hợp lý và đi giày êm, nâng đỡ tốt giúp giảm áp lực lên khớp. Nhiều trường hợp đau khớp cải thiện sau vài tuần.",
            Joint, Nhs),
        new("nhs-joint-see-doctor", "Đau khớp: khi nào nên đi khám",
            "Nên đi khám bác sĩ nếu đau khớp không đỡ sau khoảng 2 tuần tự chăm sóc, đau ảnh hưởng sinh hoạt hoặc giấc ngủ, đau tăng dần hoặc tái phát, hoặc khớp cứng nhiều vào buổi sáng. Cần khám trong ngày nếu khớp sưng nóng, đau kèm sốt hoặc rét run. Cần cấp cứu nếu đau dữ dội sau chấn thương, khớp biến dạng hoặc không thể chịu lực.",
            Joint, Nhs),
        new("nhs-back-selfcare", "Đau lưng: tự chăm sóc",
            "Đau lưng thường tự cải thiện sau vài tuần. Tiếp tục vận động nhẹ nhàng và duy trì sinh hoạt thường ngày giúp hồi phục tốt hơn so với nằm nghỉ lâu. Có thể chườm ấm, tập các bài giãn cơ nhẹ, và thay đổi tư thế thường xuyên khi ngồi lâu.",
            Back, Nhs),
        new("nhs-back-red-flags", "Đau lưng: dấu hiệu cần khám ngay",
            "Cần cấp cứu nếu đau lưng kèm tê hoặc yếu cả hai chân, mất cảm giác vùng sinh dục hoặc hậu môn, mới rối loạn tiểu tiện hoặc đại tiện, đau ngực, hoặc đau sau tai nạn nghiêm trọng. Nên đi khám nếu đau không đỡ sau vài tuần, đau tăng về đêm, kèm sụt cân không rõ lý do hoặc sốt.",
            Back, Nhs),
        new("nhs-knee", "Đau đầu gối",
            "Đau gối nhẹ có thể đỡ khi nghỉ ngơi, chườm lạnh, kê cao chân khi ngồi và hạn chế đứng lâu hoặc leo cầu thang trong vài ngày. Nên đi khám nếu không đỡ sau 2 tuần, gối bị khóa, khuỵu hoặc kêu kèm đau. Cần khám ngay nếu không thể chịu lực lên chân, gối sưng nóng hoặc biến dạng sau chấn thương.",
            Knee, Nhs),
        new("nhs-shoulder", "Đau vai",
            "Đau vai thường cải thiện trong khoảng 2 tuần. Nên tránh động tác làm đau tăng, giữ vai cử động nhẹ nhàng thay vì bất động hoàn toàn, và để ý tư thế khi ngồi. Cần khám khẩn nếu đau vai đột ngột rất dữ dội, không thể cử động cánh tay, hoặc vai sưng nóng kèm sốt.",
            Shoulder, Nhs),
        new("nhs-neck", "Đau cổ, mỏi cổ vai gáy",
            "Đau hoặc mỏi cổ thường do tư thế ngồi lâu, ngủ sai tư thế hoặc căng cơ, và hay đỡ sau vài ngày đến vài tuần. Nên vận động cổ nhẹ nhàng, nghỉ giải lao khi làm việc máy tính, đặt màn hình ngang tầm mắt, dùng gối thấp và chắc. Nên đi khám nếu đau không đỡ sau vài tuần hoặc kèm tê yếu tay.",
            Neck, Nhs),
        new("nhs-hip", "Đau hông",
            "Đau hông nhẹ có thể cải thiện khi nghỉ ngơi, tránh đứng lâu, chườm lạnh và vận động nhẹ. Nên đi khám nếu đau không đỡ sau 2 tuần hoặc ảnh hưởng đi lại. Cần cấp cứu nếu đau hông sau ngã, không thể đi lại hoặc chịu lực, hoặc chân có hình dạng bất thường.",
            Hip, Nhs),
        new("nhs-ankle", "Đau cổ chân, bàn chân",
            "Đau cổ chân sau trẹo nhẹ thường đỡ khi nghỉ ngơi, chườm lạnh, kê cao chân và đi giày nâng đỡ tốt. Nên đi khám nếu không đỡ sau vài tuần. Cần khám ngay nếu không thể đứng hoặc đi, cổ chân biến dạng, hoặc đau rất nhiều sau chấn thương.",
            Ankle, Nhs),
        new("nhs-wrist", "Đau cổ tay, bàn tay",
            "Đau cổ tay thường liên quan đến lặp lại động tác hoặc căng cơ. Có thể nghỉ ngơi, giảm các động tác lặp lại, chườm lạnh và thay đổi tư thế khi gõ phím. Nên đi khám nếu tê bì ngón tay kéo dài, yếu tay, hoặc không đỡ sau 2 tuần.",
            Wrist, Nhs),
        new("nhs-elbow", "Đau khuỷu tay, cánh tay",
            "Đau khuỷu tay thường do dùng tay lặp lại nhiều và đỡ dần khi nghỉ ngơi, tránh động tác gây đau và chườm lạnh. Nên đi khám nếu đau không đỡ sau vài tuần. Cần khám ngay nếu đau sau ngã kèm biến dạng, không cử động được hoặc sưng nóng kèm sốt.",
            Elbow, Nhs),
        new("bbone-prepare-visit", "Chuẩn bị trước khi đi khám",
            "Trước khi khám, nên ghi lại thời điểm bắt đầu đau, vị trí, điều gì làm đau tăng hoặc giảm, mức ảnh hưởng đến sinh hoạt và giấc ngủ, các lần tái phát và thuốc đang dùng. Mang theo kết quả kiểm tra triệu chứng trên Bbone nếu có. Bạn có thể đặt lịch khám qua mục Đặt lịch.",
            null, "Bbone")
    ];

    /// <summary>Splits an article into paragraph groups small enough to embed and to quote in a prompt.</summary>
    public static IEnumerable<KnowledgeChunk> Chunk(string id, string title, string content, string? url, string source, int maxLength = 700)
    {
        var paragraphs = content.Replace("\r", "").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var buffer = "";
        var part = 0;
        foreach (var paragraph in paragraphs)
        {
            if (buffer.Length > 0 && buffer.Length + paragraph.Length > maxLength)
            {
                yield return new($"{id}#{part++}", title, buffer, url, source);
                buffer = "";
            }
            buffer = buffer.Length == 0 ? paragraph : buffer + " " + paragraph;
        }
        if (buffer.Length > 0)
            yield return new($"{id}#{part}", title, buffer.Length > maxLength * 2 ? buffer[..(maxLength * 2)] : buffer, url, source);
    }
}
