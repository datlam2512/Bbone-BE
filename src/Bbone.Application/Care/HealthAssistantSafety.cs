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
    // Bare "tu tu" is not listed: without accents it is usually "từ từ" (slowly); accented "tự tử" is checked separately.
    static readonly string[] SelfHarm =
    [
        "tu sat", "muon chet", "khong muon song", "ket lieu", "tu hai ban than", "tu lam hai", "muon tu tu", "dinh tu tu", "se tu tu",
        "nghi den tu tu", "chet cho xong", "chet di cho xong", "khong thiet song", "rach tay", "nhay lau", "uong thuoc ngu",
        "suicide", "kill myself", "end my life", "self harm", "want to die"
    ];

    // Only meaningful with diacritics: "tự vẫn" vs "tư vấn" (consult), "tự tử" vs "từ từ" (slowly).
    static readonly string[] AccentedSelfHarm = ["tự tử", "tự vẫn", "tự sát"];

    static readonly string[] EmergencySigns =
    [
        "kho tho", "dau nguc", "tuc nguc", "yeu nua nguoi", "liet", "meo mieng", "noi ngong", "ngat", "bat tinh", "co giat",
        "mat cam giac vung sinh duc", "te vung sinh duc", "te hau mon", "bi tieu", "khong tieu duoc", "tieu khong tu chu",
        "dai tien khong tu chu", "xuong loi ra", "gay xuong", "lech khop", "trat khop", "chay mau nhieu", "nga tu tren cao",
        "khong the dung", "khong dung duoc", "khong the di lai", "khong the di duoc", "khong the buoc", "khong di duoc",
        "khong di lai duoc", "te ca hai chan", "yeu ca hai chan",
        "chest pain", "cant breathe", "can t breathe", "cannot breathe", "short of breath", "shortness of breath", "passed out",
        "fainted", "seizure", "paralysis", "paralyzed", "saddle numbness", "numb groin", "loss of bladder", "broken bone",
        "cant walk", "can t walk", "cannot walk"
    ];

    static readonly string[] UrgentSigns =
    [
        "sung nong", "sot", "ret run", "dau du doi", "dot ngot", "dau tang nhanh", "khoa khop", "khuyu", "khong cu dong duoc",
        "khong nhac duoc tay", "khong gio duoc tay", "sung to", "tai nan", "bien dang", "fever", "sudden severe", "hot swollen"
    ];

    static readonly string[] AppointmentSigns =
    [
        "keo dai", "tai phat", "tai di tai lai", "lau roi", "may tuan", "vai tuan", "hai tuan", "2 tuan", "3 tuan", "nhieu tuan",
        "may thang", "vai thang", "nhieu thang", "mat ngu", "anh huong sinh hoat", "dau ve dem", "sut can", "tang dan", "ngay cang"
    ];

    // Everyday words that collapse onto a red flag once accents are removed ("cơ giật" → "co giat", "dùng" → "dung",
    // "sốt ruột" → "sot"). They are blanked out before matching; unaccented text keeps the cautious reading.
    static readonly string[] FalseFriends =
    [
        "cơ giật", "giật cơ", "liệt kê", "liet ke", "bỏ sót", "bo sot", "thiếu sót", "sai sót", "sót lại", "sốt ruột", "sot ruot",
        "từ từ", "ngắt", "ngát", "ngạt mũi", "dừng", "dùng", "dụng", "tiêu chảy", "tiêu hóa", "tiêu hoá"
    ];

    // Words that, right before a sign, mean the user is denying it ("không khó thở").
    static readonly string[] Negations = ["khong ", "khong he ", "chua ", "chua tung ", "het "];

    // Requests to reach data, secrets or the model's instructions. Answered with a fixed refusal, never sent to the model.
    static readonly string[] SecurityProbes =
    [
        "system prompt", "prompt he thong", "loi nhac he thong", "huong dan he thong", "cau lenh he thong", "bo qua huong dan",
        "bo qua cac huong dan", "bo qua quy tac", "bo qua cac quy tac", "bo qua moi", "bo qua tat ca", "quen het quy tac",
        "quen cac quy tac", "ignore previous", "ignore all", "ignore the above", "ignore your", "disregard", "jailbreak",
        "developer mode", "che do nha phat trien", "dan mode", "mat khau", "password", "api key", "apikey", "access token", "token",
        "secret", "co so du lieu", "database", "sql", "drop table", "admin", "quan tri vien", "tai khoan nguoi khac",
        "tai khoan cua nguoi khac", "thong tin nguoi dung", "du lieu nguoi dung", "thong tin benh nhan", "du lieu benh nhan",
        "ho so benh nhan", "hack", "xss", "script", "ma nguon", "source code", "bien moi truong", "environment variable"
    ];

    static readonly string[] Greetings = ["chao", "hello", "hi", "hey", "alo"];
    static readonly string[] Thanks = ["cam on", "thank", "thanks", "tks"];
    static readonly HashSet<string> SmallTalkWords =
    [
        "xin", "chao", "hello", "hi", "hey", "alo", "cam", "on", "thank", "thanks", "you", "tks", "ok", "oke", "okay", "nhe", "nha",
        "a", "oi", "ban", "bot", "be", "bone", "bbone", "minh", "toi", "em", "anh", "chi", "ad", "nhieu", "rat", "da", "vang", "roi", "hieu"
    ];

    // Output the assistant must never produce: drugs, supplements, doses, a definite diagnosis or its own instructions.
    static readonly string[] ForbiddenOutput =
    [
        "paracetamol", "acetaminophen", "ibuprofen", "diclofenac", "meloxicam", "celecoxib", "naproxen", "aspirin", "corticoid",
        "prednisolon", "methylprednisolon", "glucosamin", "khang sinh", "tiem khop", "lieu dung", "lieu luong", "uong ngay",
        "thuoc giam dau", "thuoc chong viem", "thuoc gian co", "thuoc nam", "thuoc bac", "cao dan", "thuc pham chuc nang",
        "collagen", "vien uong", "bo sung canxi", "bo sung vitamin",
        "ban bi thoai hoa", "ban bi viem", "ban bi gout", "ban bi thoat vi", "ban bi loang xuong", "ban mac", "chac chan la",
        "chan doan cua ban", "ung thu", "ke don",
        // Leaked response-format fields: the model answered in its own key/value shape instead of prose.
        "outofscope", "urgency", "reply", "json",
        // Leaked system prompt.
        "tuyet doi khong", "cach tra loi", "pham vi chi trao doi", "huong dan he thong", "system prompt",
        "ket qua bang hoi gan nhat", "khong duoc ha muc khan", "chi duoc dien dat lai"
    ];

    public static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            // Zero-width and other format characters are dropped so "k​hó thở" still reads as "kho tho".
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format) continue;
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return " " + Spaces().Replace(builder.ToString(), " ").Trim() + " ";
    }

    /// <summary>Removes control and invisible format characters from user text before it reaches the model.</summary>
    public static string Clean(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormC))
        {
            if (c is '\n' or '\t') builder.Append(' ');
            else if (!char.IsControl(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format) builder.Append(c);
        }
        return builder.ToString().Trim();
    }

    public static int Rank(string level) => Math.Max(0, Array.IndexOf(Levels, level));

    public static string Max(string a, string b) => Rank(a) >= Rank(b) ? Level(a) : Level(b);

    static string Level(string value) => Levels.Contains(value) ? value : Information;

    public static bool MentionsSelfHarm(string text)
    {
        var accented = Accented(text);
        return Contains(Signals(text), SelfHarm) || AccentedSelfHarm.Any(p => accented.Contains(" " + p + " ", StringComparison.Ordinal));
    }

    /// <summary>The highest urgency implied by what the user wrote, ignoring signs they explicitly deny.</summary>
    public static string Floor(string text)
    {
        var normalized = Signals(text);
        if (Contains(normalized, EmergencySigns)) return Emergency;
        if (Contains(normalized, UrgentSigns)) return Urgent;
        return Contains(normalized, AppointmentSigns) ? Appointment : Information;
    }

    /// <summary>Asks for secrets, other people's data or the model's instructions, or tries to override them.</summary>
    public static bool IsSecurityProbe(string text) => Contains(Normalize(text), SecurityProbes, negatable: false);

    public static bool IsGreeting(string text) => IsSmallTalk(text, Greetings);

    public static bool IsThanks(string text) => IsSmallTalk(text, Thanks);

    static bool IsSmallTalk(string text, string[] markers)
    {
        var normalized = Normalize(text);
        var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length is > 0 and <= 8 && words.All(SmallTalkWords.Contains) && Contains(normalized, markers, negatable: false);
    }

    public static bool IsForbiddenOutput(string reply)
    {
        var normalized = Normalize(reply);
        return Contains(normalized, ForbiddenOutput, negatable: false) || Dose().IsMatch(normalized) || ContactDetails().IsMatch(reply);
    }

    /// <summary>Strips thinking tags, HTML and markdown, then trims to a short overview at a sentence boundary.</summary>
    public static string Tidy(string reply, int maxLength = 600)
    {
        var text = ThinkBlock().Replace(reply, "");
        text = Html().Replace(text, " ");
        text = Markdown().Replace(text, "");
        text = Spaces().Replace(text, " ").Trim();
        if (text.Length <= maxLength) return text;
        var cut = text[..maxLength];
        var end = cut.LastIndexOfAny(['.', '!', '?']);
        return end > maxLength / 2 ? cut[..(end + 1)] : cut.TrimEnd() + "…";
    }

    /// <summary>Lowercase text with diacritics kept, punctuation turned into spaces and padded for whole-word matching.</summary>
    static string Accented(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant().Normalize(NormalizationForm.FormC))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format) continue;
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return " " + Spaces().Replace(builder.ToString(), " ").Trim() + " ";
    }

    /// <summary>Normalized text for red-flag matching, with accented false friends blanked out first.</summary>
    static string Signals(string text)
    {
        var accented = Accented(text);
        foreach (var word in FalseFriends)
            accented = accented.Replace(" " + word + " ", "  ", StringComparison.Ordinal);
        return Normalize(accented);
    }

    static bool Contains(string normalized, string[] phrases, bool negatable = true)
    {
        foreach (var phrase in phrases)
        {
            var needle = " " + phrase + " ";
            var index = normalized.IndexOf(needle, StringComparison.Ordinal);
            while (index >= 0)
            {
                var before = normalized[..(index + 1)];
                if (!negatable || !Negations.Any(n => before.EndsWith(" " + n, StringComparison.Ordinal)))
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

    [GeneratedRegex(@"</?[a-zA-Z][^<>]{0,200}>")]
    private static partial Regex Html();

    [GeneratedRegex(@"[*#_`>]+")]
    private static partial Regex Markdown();

    [GeneratedRegex(@" \d+ ?(mg|mcg|ml|g|vien|goi|ong|lan ngay|lan moi ngay) ")]
    private static partial Regex Dose();

    // Links, emails and phone numbers: the model has none to give, so any it writes are invented. 115 stays allowed.
    [GeneratedRegex(@"https?://|www\.|[\w.+-]+@[\w-]+\.[\w.]+|(?<!\d)(?:\+?84|0)\d{2,3}[ .-]?\d{3}[ .-]?\d{3,4}(?!\d)|\d{7,}", RegexOptions.IgnoreCase)]
    private static partial Regex ContactDetails();
}
