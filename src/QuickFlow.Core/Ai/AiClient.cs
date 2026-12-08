using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using QuickFlow.Core.Settings;

namespace QuickFlow.Core.Ai;

public enum AiFailure
{
    None,
    /// <summary>No API key and no running Ollama: the user has to set something up.</summary>
    NotConfigured,
    InvalidKey,
    QuotaOrRateLimit,
    ModelNotFound,
    Unreachable,
    Timeout,
    EmptyAnswer,
    Other,
}

public sealed record AiAnswer(string Text, string ProviderName, AiFailure Failure = AiFailure.None)
{
    public bool Ok => Failure == AiFailure.None;
    public static AiAnswer Fail(AiFailure f, string provider = "") => new("", provider, f);
}

/// <summary>What the client needs to know; the API key is passed already decrypted.</summary>
public sealed record AiOptions(AiProvider Provider, string? OpenAiKey, string OpenAiModel, string OllamaUrl, string OllamaModel)
{
    public static AiOptions From(AppSettings s, string? key) => new(s.AiProvider, key, s.OpenAiModel, s.OllamaUrl, s.OllamaModel);
}

/// <summary>Sends one question to ChatGPT (OpenAI API) or to a local Ollama model and returns a short answer.</summary>
public sealed class AiClient(HttpClient http)
{
    public const string OpenAiEndpoint = "https://api.openai.com/v1/chat/completions";
    public const string ChatGptName = "ChatGPT";

    private string? _ollamaModelCache;

    public async Task<AiAnswer> AskAsync(string prompt, AiOptions o, CancellationToken ct)
    {
        var hasKey = !string.IsNullOrWhiteSpace(o.OpenAiKey);
        switch (o.Provider)
        {
            case AiProvider.ChatGpt:
                return hasKey ? await AskOpenAiAsync(prompt, o, ct) : AiAnswer.Fail(AiFailure.NotConfigured, ChatGptName);
            case AiProvider.Ollama:
                return await AskOllamaAsync(prompt, o, ct);
            default:
                if (hasKey) return await AskOpenAiAsync(prompt, o, ct);
                var local = await AskOllamaAsync(prompt, o, ct);
                // Auto mode with nothing running locally means nothing is set up yet.
                return local.Failure == AiFailure.Unreachable ? AiAnswer.Fail(AiFailure.NotConfigured) : local;
        }
    }

    private async Task<AiAnswer> AskOpenAiAsync(string prompt, AiOptions o, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["model"] = o.OpenAiModel,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt }),
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, OpenAiEndpoint) { Content = JsonContent.Create(body) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.OpenAiKey!.Trim());
        var name = $"{ChatGptName} · {o.OpenAiModel}";
        try
        {
            using var res = await http.SendAsync(req, ct);
            var json = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode) return AiAnswer.Fail(MapError(res.StatusCode, json), name);
            var text = JsonNode.Parse(json)?["choices"]?[0]?["message"]?["content"]?.GetValue<string>();
            var clean = AiQuestion.CleanAnswer(text);
            return clean.Length == 0 ? AiAnswer.Fail(AiFailure.EmptyAnswer, name) : new AiAnswer(clean, name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return AiAnswer.Fail(Classify(ex), name);
        }
    }

    private async Task<AiAnswer> AskOllamaAsync(string prompt, AiOptions o, CancellationToken ct)
    {
        try
        {
            var model = o.OllamaModel.Length > 0 ? o.OllamaModel : _ollamaModelCache ??= await FirstOllamaModelAsync(o.OllamaUrl, ct);
            if (model is null) return AiAnswer.Fail(AiFailure.ModelNotFound, "Ollama");
            var name = $"Ollama · {model}";
            var body = new JsonObject
            {
                ["model"] = model,
                ["stream"] = false,
                ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt }),
            };
            using var res = await http.PostAsJsonAsync(o.OllamaUrl + "/api/chat", body, ct);
            var json = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
            {
                if (res.StatusCode == HttpStatusCode.NotFound) _ollamaModelCache = null;
                return AiAnswer.Fail(res.StatusCode == HttpStatusCode.NotFound ? AiFailure.ModelNotFound : AiFailure.Other, name);
            }
            var clean = AiQuestion.CleanAnswer(JsonNode.Parse(json)?["message"]?["content"]?.GetValue<string>());
            return clean.Length == 0 ? AiAnswer.Fail(AiFailure.EmptyAnswer, name) : new AiAnswer(clean, name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return AiAnswer.Fail(Classify(ex), "Ollama");
        }
    }

    /// <summary>Name of the first model installed in Ollama, or null when there is none.</summary>
    public async Task<string?> FirstOllamaModelAsync(string url, CancellationToken ct)
    {
        var json = await http.GetStringAsync(url + "/api/tags", ct);
        var models = JsonNode.Parse(json)?["models"]?.AsArray();
        return models?.Select(m => m?["name"]?.GetValue<string>()).FirstOrDefault(n => !string.IsNullOrEmpty(n));
    }

    internal static AiFailure MapError(HttpStatusCode code, string body)
    {
        var errorCode = "";
        try { errorCode = JsonNode.Parse(body)?["error"]?["code"]?.GetValue<string>() ?? ""; } catch (JsonException) { }
        return code switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => AiFailure.InvalidKey,
            HttpStatusCode.TooManyRequests => AiFailure.QuotaOrRateLimit,
            HttpStatusCode.NotFound => AiFailure.ModelNotFound,
            HttpStatusCode.BadRequest when errorCode == "model_not_found" => AiFailure.ModelNotFound,
            _ => AiFailure.Other,
        };
    }

    private static AiFailure Classify(Exception ex) => ex switch
    {
        TaskCanceledException or TimeoutException => AiFailure.Timeout,
        HttpRequestException => AiFailure.Unreachable,
        JsonException => AiFailure.Other,
        _ => AiFailure.Other,
    };
}
