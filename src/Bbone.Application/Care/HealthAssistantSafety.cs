using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Bbone.Application;

/// <summary>
/// Deterministic guard rails around the chat model. The model writes wording only:
/// red flags, urgency floors and output filtering are decided here so a small local model cannot downplay danger.
/// </summary>
public static partial class HealthAssistantSafety
{
    public const string Information = "Information";
    public const string Appointment = "Appointment";
    public const string Urgent = "Urgent";
    public const string Emergency = "Emergency";

    static readonly string[] Levels = [Information, Appointment, Urgent, Emergency];

    // Phrases are matched without Vietnamese diacritics so "khó thở", "kho tho" and "KHÓ THỞ" behave the same.
    static readonly string[] SelfHarm =
        ["tu tu", "tu sat", "muon chet", "khong muon song", "ket lieu", "tu hai ban than", "tu lam hai"];

    static readonly string[] EmergencySigns =
    [
        "kho tho", "dau nguc", "tuc nguc", "yeu nua nguoi", "liet", "meo mieng", "noi ngong", "ngat", "bat tinh", "co giat",
        "mat cam giac vung sinh duc", "te vung sinh duc", "te hau mon", "bi tieu", "khong tieu duoc", "tieu khong tu chu",
        "dai tien khong tu chu", "xuong loi ra", "gay xuong", "lech khop", "trat khop", "chay mau nhieu",
        "nga tu tren cao", "khong the dung", "khong the di", "khong dung duoc", "khong di duoc", "te ca hai chan", "yeu ca hai chan"
    ];

    static readonly string[] UrgentSigns =
    [
        "sung nong", "sot", "ret run", "dau du doi", "dot ngot", "dau tang nhanh", "khoa khop", "khuyu", "khong cu dong duoc",
        "khong nhac duoc tay", "khong gio duoc tay", "sung to", "tai nan", "bien dang"
    ];

    static readonly string[] AppointmentSigns =
    [
        "keo dai", "tai phat", "tai di tai lai", "lau roi", "may tuan", "vai tuan", "hai tuan", "2 tuan", "3 tuan", "nhieu tuan",
        "may thang", "vai thang", "nhieu thang", "mat ngu", "anh huong sinh hoat", "dau ve dem", "sut can", "tang dan", "ngay cang"
    ];

    // Words that, right before a sign, mean the user is denying it ("không khó thở").
    static readonly string[] Negations = ["khong ", "khong he ", "chua ", "chua tung ", "het "];

    // Output the assistant must never produce: drug names, doses or a definite diagnosis.
    static readonly string[] ForbiddenOutput =
    [
        "paracetamol", "acetaminophen", "ibuprofen", "diclofenac", "meloxicam", "celecoxib", "naproxen", "aspirin", "corticoid",
        "prednisolon", "methylprednisolon", "glucosamin", "khang sinh", "tiem khop", "lieu dung", "lieu luong", "uong ngay",
        "ban bi thoai hoa", "ban bi viem", "ban bi gout", "ban bi thoat vi", "ban bi loang xuong", "ban mac", "chac chan la",
        "chan doan cua ban", "ung thu", "ke don"
    ];

    public static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return " " + Spaces().Replace(builder.ToString(), " ").Trim() + " ";
    }

    public static int Rank(string level) => Math.Max(0, Array.IndexOf(Levels, level));

    public static string Max(string a, string b) => Rank(a) >= Rank(b) ? Level(a) : Level(b);

    static string Level(string value) => Levels.Contains(value) ? value : Information;

    public static bool MentionsSelfHarm(string text) => Contains(Normalize(text), SelfHarm);

    /// <summary>The highest urgency implied by what the user wrote, ignoring signs they explicitly deny.</summary>
    public static string Floor(string text)
    {
        var normalized = Normalize(text);
        if (Contains(normalized, EmergencySigns)) return Emergency;
        if (Contains(normalized, UrgentSigns)) return Urgent;
        return Contains(normalized, AppointmentSigns) ? Appointment : Information;
    }

    public static bool IsForbiddenOutput(string reply)
    {
        var normalized = Normalize(reply);
        return Contains(normalized, ForbiddenOutput) || Dose().IsMatch(normalized);
    }

    /// <summary>Strips thinking tags and markdown, then trims to a short overview at a sentence boundary.</summary>
    public static string Tidy(string reply, int maxLength = 600)
    {
        var text = ThinkBlock().Replace(reply, "");
        text = Markdown().Replace(text, "");
        text = Spaces().Replace(text, " ").Trim();
        if (text.Length <= maxLength) return text;
        var cut = text[..maxLength];
        var end = cut.LastIndexOfAny(['.', '!', '?']);
        return end > maxLength / 2 ? cut[..(end + 1)] : cut.TrimEnd() + "…";
    }

    static bool Contains(string normalized, string[] phrases)
    {
        foreach (var phrase in phrases)
        {
            var needle = " " + phrase + " ";
            var index = normalized.IndexOf(needle, StringComparison.Ordinal);
            while (index >= 0)
            {
                var before = normalized[..(index + 1)];
                if (!Negations.Any(n => before.EndsWith(" " + n, StringComparison.Ordinal)))
                    return true;
                index = normalized.IndexOf(needle, index + 1, StringComparison.Ordinal);
            }
        }
        return false;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"<think>.*?</think>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ThinkBlock();

    [GeneratedRegex(@"[*#_`>]+")]
    private static partial Regex Markdown();

    [GeneratedRegex(@" \d+ ?(mg|mcg|ml|g|vien|goi|ong|lan ngay|lan moi ngay) ")]
    private static partial Regex Dose();
}
