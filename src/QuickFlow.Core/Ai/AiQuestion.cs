using System.Text.RegularExpressions;
using QuickFlow.Core.Localization;

namespace QuickFlow.Core.Ai;

/// <summary>
/// Decides when a launcher query is a question worth sending to the AI, and builds the prompt.
/// Everything here is pure so it can be unit tested.
/// </summary>
public static partial class AiQuestion
{
    private static readonly HashSet<string> TurkishQuestionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ne", "nedir", "neler", "nelerdir", "nasıl", "nasil", "neden", "niçin", "nicin", "niye", "kim", "kimdir", "kimin",
        "hangi", "hangisi", "kaç", "kac", "kaçtır", "nerede", "nereden", "nereye", "neresi", "neresidir", "zaman",
        "açıkla", "acikla", "anlat", "farkı", "farki", "mı", "mi", "mu", "mü", "mıdır", "midir", "mudur", "müdür",
        "anlamı", "anlami", "demek", "ortalama", "yapılır", "yapilir",
    };

    private static readonly HashSet<string> EnglishQuestionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "what", "what's", "whats", "how", "why", "who", "whom", "whose", "when", "where", "which", "is", "are", "can",
        "does", "do", "did", "should", "could", "would", "explain", "define", "meaning", "difference",
    };

    private static readonly HashSet<string> ExplanationWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "nasıl", "nasil", "neden", "niçin", "nicin", "niye", "açıkla", "acikla", "anlat", "farkı", "farki", "yapılır", "yapilir",
        "how", "why", "explain", "difference", "compare",
    };

    [GeneratedRegex(@"[\p{L}\p{N}'’]+")]
    private static partial Regex WordRegex();

    public static IReadOnlyList<string> Words(string text) =>
        WordRegex().Matches(text).Select(m => m.Value.Trim('\'', '’')).Where(w => w.Length > 0).ToList();

    /// <summary>
    /// True for natural-language questions such as "Plütonyum elementinin atom numarası nedir".
    /// Short commands ("notepad", "100 usd try", "timer 5m") are not questions.
    /// </summary>
    public static bool IsQuestion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        if (t.Length < 8 || t.Contains("://") || t.StartsWith('=') || t.StartsWith('>')) return false;
        var words = Words(t);
        if (words.Count < 2) return false;
        // Mostly numbers and operators: a calculation, not a question.
        var letters = t.Count(char.IsLetter);
        if (letters < t.Count(c => !char.IsWhiteSpace(c)) / 2) return false;
        var endsWithQuestionMark = t.EndsWith('?');
        var hasQuestionWord = words.Any(w => TurkishQuestionWords.Contains(w) || EnglishQuestionWords.Contains(w));
        if (endsWithQuestionMark) return true;
        if (hasQuestionWord && words.Count >= 3) return true;
        return words.Count >= 6;
    }

    /// <summary>How many words the answer may use: short for facts, longer for "how/why" questions.</summary>
    public static int WordLimit(string question)
    {
        var words = Words(question);
        if (words.Any(ExplanationWords.Contains)) return 60;
        if (words.Count <= 7) return 30;
        return 45;
    }

    /// <summary>The text sent to the AI: the question as typed plus the length instruction.</summary>
    public static string BuildPrompt(string question, AppLanguage language)
    {
        var q = question.Trim();
        var n = WordLimit(q);
        return language == AppLanguage.English
            ? $"{q} (Explain briefly in at most {n} words.)"
            : $"{q} (En fazla {n} kelime ile kısaca açıkla.)";
    }

    [GeneratedRegex(@"<think>.*?</think>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ThinkRegex();

    /// <summary>Removes reasoning blocks and Markdown decoration so the answer reads well in one launcher row.</summary>
    public static string CleanAnswer(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var s = ThinkRegex().Replace(raw, "");
        s = s.Replace("**", "").Replace("__", "").Replace("`", "");
        var lines = s.Split('\n').Select(l => l.Trim().TrimStart('#').Trim()).Where(l => l.Length > 0);
        return string.Join(" ", lines).Trim();
    }
}
