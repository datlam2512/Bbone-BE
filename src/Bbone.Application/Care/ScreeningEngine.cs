using Bbone.Domain;

namespace Bbone.Application;

/// <summary>Evaluates approved data only; no clinical thresholds are invented in code.</summary>
public static class ScreeningEngine
{
    public static Dictionary<string, string> Normalize(ScreeningQuestion[] questions, Dictionary<string, string> answers)
    {
        Guard.Against(answers.Keys.Any(key => questions.All(q => q.Id != key)), "UNKNOWN_ANSWER", "Câu trả lời không thuộc bộ câu hỏi.");
        var normalized = new Dictionary<string, string>();
        var preceding = new HashSet<string>();
        foreach (var question in questions)
        {
            if (question.VisibleWhen != null)
                Guard.Against(question.VisibleWhen.Any(condition => !preceding.Contains(condition.Key) ||
                    !questions.Single(q => q.Id == condition.Key).Options.Contains(condition.Value)),
                    "INVALID_BRANCH", "Nhánh chỉ được tham chiếu lựa chọn của câu hỏi đứng trước.");
            preceding.Add(question.Id);
            var visible = question.VisibleWhen == null ||
                question.VisibleWhen.All(condition => normalized.TryGetValue(condition.Key, out var value) && value == condition.Value);
            if (!visible) continue; // Hidden answers never enter rule evaluation or the persisted snapshot.
            Guard.Against(!answers.TryGetValue(question.Id, out var answer) || !question.Options.Contains(answer),
                "INCOMPLETE_ANSWERS", "Câu trả lời đang hiển thị còn thiếu hoặc không hợp lệ.");
            normalized[question.Id] = answer!;
        }
        return normalized;
    }

    public static ScreeningRule Assess(ScreeningRule[] rules, Dictionary<string, string> answers) =>
        Guard.Found(rules.FirstOrDefault(rule => rule.Matches.All(condition =>
            answers.TryGetValue(condition.Key, out var value) && value == condition.Value)));
}
