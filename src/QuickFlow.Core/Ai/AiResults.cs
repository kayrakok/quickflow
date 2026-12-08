using QuickFlow.Core.Commands;
using QuickFlow.Core.Localization;

namespace QuickFlow.Core.Ai;

/// <summary>The launcher row for an AI answer in its three states: waiting, answered, failed.</summary>
public static class AiResults
{
    /// <summary>Opens the question (with the length instruction) in ChatGPT in the user's own browser.</summary>
    public static string ChatGptUrl(string question, AppLanguage lang) =>
        "https://chatgpt.com/?q=" + Uri.EscapeDataString(AiQuestion.BuildPrompt(question, lang));

    public static SearchResult Loading(string question, AppLanguage lang) => new()
    {
        Title = L.T("ai.loading", lang),
        Subtitle = L.T("ai.loadingSub", lang),
        Category = ResultCategory.Ai,
        Score = 1000,
        Action = new OpenUrlAction(ChatGptUrl(question, lang)),
    };

    public static SearchResult Answer(string question, AiAnswer answer, AppLanguage lang)
    {
        if (!answer.Ok) return Failed(question, answer.Failure, lang);
        return new SearchResult
        {
            Title = answer.Text,
            Subtitle = L.F("ai.answerSub", lang, answer.ProviderName),
            Category = ResultCategory.Ai,
            Score = 1000,
            Action = new CopyTextAction(answer.Text),
            CopyText = answer.Text,
            SecondaryActions = [new SecondaryAction(L.T("ai.openChatGpt", lang), new OpenUrlAction(ChatGptUrl(question, lang)))],
        };
    }

    public static SearchResult Failed(string question, AiFailure failure, AppLanguage lang) => failure == AiFailure.NotConfigured
        ? new SearchResult
        {
            Title = L.T("ai.setupTitle", lang),
            Subtitle = L.T("ai.setupSub", lang),
            Category = ResultCategory.Ai,
            Score = 1000,
            Action = new OpenToolAction(ToolId.Settings, "ai"),
            SecondaryActions = [new SecondaryAction(L.T("ai.openChatGpt", lang), new OpenUrlAction(ChatGptUrl(question, lang)))],
        }
        : new SearchResult
        {
            Title = L.T("ai.failTitle", lang),
            Subtitle = L.T("ai.fail." + failure, lang),
            Category = ResultCategory.Ai,
            Score = 1000,
            Action = new OpenUrlAction(ChatGptUrl(question, lang)),
        };

    /// <summary>
    /// Whether a question should get an AI row: not when the query is a launcher command that already has a direct
    /// result (calculation, conversion, "not …", "timer …", "qr …" and other keyword commands all score 900 or more).
    /// </summary>
    public static bool ShouldAsk(string query, IReadOnlyList<SearchResult> results) =>
        AiQuestion.IsQuestion(query) && !results.Any(r => r.Score >= DirectResultScore);

    /// <summary>Keyword commands and exact answers score at least this much; fuzzy app/file matches stay below.</summary>
    public const double DirectResultScore = 900;
}
