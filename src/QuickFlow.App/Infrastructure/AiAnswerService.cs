using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using QuickFlow.Core.Ai;
using QuickFlow.Core.Localization;
using QuickFlow.Core.Settings;

namespace QuickFlow.App.Infrastructure;

/// <summary>
/// Answers launcher questions with ChatGPT or Ollama. Keeps the API key encrypted for the Windows user and
/// remembers recent answers so reopening the launcher does not ask again.
/// </summary>
public sealed class AiAnswerService : IDisposable
{
    private readonly HttpClient _http;
    private readonly AiClient _client;
    private readonly Func<AppSettings> _settings;
    private readonly Dictionary<string, AiAnswer> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> _cacheOrder = new();
    private readonly object _lock = new();

    public AiAnswerService(Func<AppSettings> settings, string userAgent)
    {
        _settings = settings;
        // Local models can take a while on the first question (the model has to load).
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        _client = new AiClient(_http);
    }

    public bool Enabled => _settings().AiAnswersEnabled;

    public bool HasApiKey => !string.IsNullOrEmpty(Unprotect(_settings().OpenAiApiKeyProtected));

    public bool TryGetCached(string question, out AiAnswer answer)
    {
        lock (_lock) return _cache.TryGetValue(question.Trim(), out answer!);
    }

    public async Task<AiAnswer> AskAsync(string question, CancellationToken ct)
    {
        var q = question.Trim();
        if (TryGetCached(q, out var cached)) return cached;
        var s = _settings();
        var prompt = AiQuestion.BuildPrompt(q, s.LanguageEnum);
        var answer = await _client.AskAsync(prompt, AiOptions.From(s, Unprotect(s.OpenAiApiKeyProtected)), ct);
        if (answer.Ok)
        {
            lock (_lock)
            {
                if (_cache.TryAdd(q, answer)) _cacheOrder.Enqueue(q);
                while (_cacheOrder.Count > 50) _cache.Remove(_cacheOrder.Dequeue());
            }
        }
        else Log.Warn($"AI answer failed: {answer.Failure} ({answer.ProviderName})");
        return answer;
    }

    public void ClearCache()
    {
        lock (_lock) { _cache.Clear(); _cacheOrder.Clear(); }
    }

    /// <summary>The message shown in the launcher when no answer could be produced.</summary>
    public static string Describe(AiFailure f) => L.T("ai.fail." + f);

    // ------------------------------------------------------------------ API key storage

    public static string Protect(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }

    public static string? Unprotect(string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return null;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored), Entropy, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            // E.g. settings restored from another computer or user: the key cannot be read here.
            return null;
        }
    }

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("QuickFlow.OpenAiKey.v1");

    public void Dispose() => _http.Dispose();
}
