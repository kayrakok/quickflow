using System.Net;
using System.Text;
using QuickFlow.Core.Ai;
using QuickFlow.Core.Commands;
using QuickFlow.Core.Localization;
using QuickFlow.Core.Settings;
using QuickFlow.Core.Util;

namespace QuickFlow.Tests;

public class AiQuestionTests
{
    [Theory]
    [InlineData("Plütonyum elementinin atom numarası nedir", true)]
    [InlineData("Türkiye'nin başkenti neresidir?", true)]
    [InlineData("fotosentez nasıl olur", true)]
    [InlineData("what is the capital of France", true)]
    [InlineData("ışık hızı saniyede kaç kilometre", true)]
    [InlineData("notepad", false)]
    [InlineData("google chrome", false)]
    [InlineData("visual studio code", false)]
    [InlineData("100 usd try", false)]
    [InlineData("timer 15dk", false)]
    [InlineData("kdv 1000", false)]
    [InlineData("(12 + 30) * 4 / 2", false)]
    [InlineData("https://example.com/what is this", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void RecognisesQuestions(string text, bool expected) => Assert.Equal(expected, AiQuestion.IsQuestion(text));

    [Fact]
    public void WordLimitDependsOnTheKindOfQuestion()
    {
        Assert.Equal(30, AiQuestion.WordLimit("Plütonyum elementinin atom numarası nedir"));
        Assert.Equal(60, AiQuestion.WordLimit("fotosentez nasıl olur"));
        Assert.Equal(60, AiQuestion.WordLimit("why is the sky blue"));
        Assert.Equal(45, AiQuestion.WordLimit("Osmanlı İmparatorluğu hangi yılda kuruldu ve ilk padişahı kimdir"));
    }

    [Fact]
    public void PromptAddsTheLengthInstruction()
    {
        Assert.Equal("Plütonyum elementinin atom numarası nedir (En fazla 30 kelime ile kısaca açıkla.)",
            AiQuestion.BuildPrompt("  Plütonyum elementinin atom numarası nedir ", AppLanguage.Turkish));
        Assert.Equal("why is the sky blue (Explain briefly in at most 60 words.)",
            AiQuestion.BuildPrompt("why is the sky blue", AppLanguage.English));
    }

    [Theory]
    [InlineData("<think>let me see</think>**94**", "94")]
    [InlineData("# Cevap\nPlütonyumun atom numarası `94`'tür.", "Cevap Plütonyumun atom numarası 94'tür.")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void CleansAnswers(string? raw, string expected) => Assert.Equal(expected, AiQuestion.CleanAnswer(raw));
}

public class AiClientTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            Requests.Add((request, body));
            return respond(request);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static AiOptions Options(AiProvider p, string? key = null, string ollamaModel = "") =>
        new(p, key, AppSettings.DefaultOpenAiModel, AppSettings.DefaultOllamaUrl, ollamaModel);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ChatGptAnswer()
    {
        var h = new FakeHandler(_ => Json(HttpStatusCode.OK, """{"choices":[{"message":{"role":"assistant","content":"**94**"}}]}"""));
        var a = await new AiClient(new HttpClient(h)).AskAsync("soru (En fazla 30 kelime ile kısaca açıkla.)", Options(AiProvider.Auto, "sk-test"), Ct);
        Assert.True(a.Ok);
        Assert.Equal("94", a.Text);
        Assert.Equal("ChatGPT · gpt-4o-mini", a.ProviderName);
        var (req, body) = Assert.Single(h.Requests);
        Assert.Equal(AiClient.OpenAiEndpoint, req.RequestUri!.ToString());
        Assert.Equal("Bearer sk-test", req.Headers.Authorization!.ToString());
        Assert.Contains("gpt-4o-mini", body);
        Assert.Contains("En fazla 30 kelime", body);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{}", AiFailure.InvalidKey)]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"code":"insufficient_quota"}}""", AiFailure.QuotaOrRateLimit)]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"code":"model_not_found"}}""", AiFailure.ModelNotFound)]
    [InlineData(HttpStatusCode.NotFound, "{}", AiFailure.ModelNotFound)]
    [InlineData(HttpStatusCode.InternalServerError, "oops", AiFailure.Other)]
    public async Task ChatGptErrors(HttpStatusCode code, string body, AiFailure expected)
    {
        var h = new FakeHandler(_ => Json(code, body));
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.ChatGpt, "sk-test"), Ct);
        Assert.Equal(expected, a.Failure);
    }

    [Fact]
    public async Task ChatGptWithoutKeyNeedsSetupAndSendsNothing()
    {
        var h = new FakeHandler(_ => throw new InvalidOperationException("no request expected"));
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.ChatGpt), Ct);
        Assert.Equal(AiFailure.NotConfigured, a.Failure);
        Assert.Empty(h.Requests);
    }

    [Fact]
    public async Task OllamaUsesTheFirstInstalledModel()
    {
        var h = new FakeHandler(r => r.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Json(HttpStatusCode.OK, """{"models":[{"name":"gpt-oss:20b"},{"name":"llama3"}]}"""),
            "/api/chat" => Json(HttpStatusCode.OK, """{"message":{"role":"assistant","content":"<think>hmm</think>Atom numarası 94."},"done":true}"""),
            _ => Json(HttpStatusCode.NotFound, "{}"),
        });
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.Auto), Ct);
        Assert.True(a.Ok);
        Assert.Equal("Atom numarası 94.", a.Text);
        Assert.Equal("Ollama · gpt-oss:20b", a.ProviderName);
        Assert.Contains("\"stream\":false", h.Requests[^1].Body);
        Assert.StartsWith(AppSettings.DefaultOllamaUrl, h.Requests[^1].Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task OllamaNamedModelSkipsTheModelList()
    {
        var h = new FakeHandler(_ => Json(HttpStatusCode.OK, """{"message":{"content":"94"}}"""));
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.Ollama, ollamaModel: "llama3"), Ct);
        Assert.Equal("Ollama · llama3", a.ProviderName);
        Assert.Equal("/api/chat", Assert.Single(h.Requests).Request.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task AutoWithNothingRunningNeedsSetup()
    {
        var h = new FakeHandler(_ => throw new HttpRequestException("connection refused"));
        var client = new AiClient(new HttpClient(h));
        Assert.Equal(AiFailure.NotConfigured, (await client.AskAsync("q", Options(AiProvider.Auto), Ct)).Failure);
        // Asking Ollama explicitly reports it as unreachable instead.
        Assert.Equal(AiFailure.Unreachable, (await client.AskAsync("q", Options(AiProvider.Ollama), Ct)).Failure);
    }

    [Fact]
    public async Task SlowAnswerIsATimeout()
    {
        var h = new FakeHandler(_ => throw new TaskCanceledException("timeout"));
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.ChatGpt, "sk-test"), Ct);
        Assert.Equal(AiFailure.Timeout, a.Failure);
    }

    [Fact]
    public async Task CancellingThrows()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var h = new FakeHandler(_ => Json(HttpStatusCode.OK, "{}"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.ChatGpt, "sk-test"), cts.Token));
    }

    [Fact]
    public async Task EmptyAnswerIsReported()
    {
        var h = new FakeHandler(_ => Json(HttpStatusCode.OK, """{"choices":[{"message":{"content":"  "}}]}"""));
        var a = await new AiClient(new HttpClient(h)).AskAsync("q", Options(AiProvider.ChatGpt, "sk-test"), Ct);
        Assert.Equal(AiFailure.EmptyAnswer, a.Failure);
    }
}

public class AiResultsTests
{
    private const string Question = "Plütonyum elementinin atom numarası nedir";

    [Fact]
    public void LoadingRowOpensChatGptWithThePrompt()
    {
        var r = AiResults.Loading(Question, AppLanguage.Turkish);
        Assert.Equal("Yapay zeka cevabı hazırlanıyor...", r.Title);
        Assert.Equal(ResultCategory.Ai, r.Category);
        var url = Assert.IsType<OpenUrlAction>(r.Action).Url;
        Assert.StartsWith("https://chatgpt.com/?q=", url);
        Assert.Equal(AiQuestion.BuildPrompt(Question, AppLanguage.Turkish), Uri.UnescapeDataString(url["https://chatgpt.com/?q=".Length..]));
    }

    [Fact]
    public void AnswerRowCopiesTheAnswer()
    {
        var r = AiResults.Answer(Question, new AiAnswer("Plütonyumun atom numarası 94'tür.", "ChatGPT · gpt-4o-mini"), AppLanguage.Turkish);
        Assert.Equal("Plütonyumun atom numarası 94'tür.", r.Title);
        Assert.Equal("Plütonyumun atom numarası 94'tür.", r.CopyText);
        Assert.IsType<CopyTextAction>(r.Action);
        Assert.Contains("ChatGPT", r.Subtitle);
        Assert.Single(r.SecondaryActions);
    }

    [Fact]
    public void FailedRows()
    {
        var setup = AiResults.Answer(Question, AiAnswer.Fail(AiFailure.NotConfigured), AppLanguage.Turkish);
        var open = Assert.IsType<OpenToolAction>(setup.Action);
        Assert.Equal(ToolId.Settings, open.Tool);
        Assert.Equal("ai", open.Argument);

        var failed = AiResults.Answer(Question, AiAnswer.Fail(AiFailure.InvalidKey, "ChatGPT"), AppLanguage.Turkish);
        Assert.Equal(L.T("ai.fail.InvalidKey", AppLanguage.Turkish), failed.Subtitle);
        Assert.IsType<OpenUrlAction>(failed.Action);
    }

    [Fact]
    public void NoAiRowForCommands()
    {
        var web = new SearchResult { Title = "Google'da ara", Category = ResultCategory.Web, Score = 5 };
        Assert.True(AiResults.ShouldAsk(Question, [web]));
        Assert.False(AiResults.ShouldAsk("notepad", [web]));
        var note = new SearchResult { Title = "Not ekle", Category = ResultCategory.Note, Score = 955 };
        Assert.False(AiResults.ShouldAsk("not yarın saat beşte toplantı var mı", [note, web]));
        var app = new SearchResult { Title = "Notepad", Category = ResultCategory.Application, Score = 600 };
        Assert.True(AiResults.ShouldAsk(Question, [app, web]));
    }
}

public class AiSettingsTests
{
    [Fact]
    public void Defaults()
    {
        var s = new AppSettings();
        Assert.True(s.AiAnswersEnabled);
        Assert.Equal(AiProvider.Auto, s.AiProvider);
        Assert.Equal("", s.OpenAiApiKeyProtected);
        Assert.Equal("gpt-4o-mini", s.OpenAiModel);
        Assert.Equal("http://localhost:11434", s.OllamaUrl);
    }

    [Theory]
    [InlineData("http://127.0.0.1:11434/", "http://127.0.0.1:11434")]
    [InlineData("http://localhost:8080", "http://localhost:8080")]
    [InlineData("http://example.com:11434", AppSettings.DefaultOllamaUrl)]
    [InlineData("file:///C:/x", AppSettings.DefaultOllamaUrl)]
    [InlineData("", AppSettings.DefaultOllamaUrl)]
    public void OllamaStaysOnThisComputer(string url, string expected)
    {
        var s = new AppSettings { OllamaUrl = url };
        s.Normalize();
        Assert.Equal(expected, s.OllamaUrl);
    }

    [Fact]
    public void NormalizeFixesAiValues()
    {
        var s = new AppSettings { AiProvider = (AiProvider)42, OpenAiModel = "  ", OllamaModel = " llama3 " };
        s.Normalize();
        Assert.Equal(AiProvider.Auto, s.AiProvider);
        Assert.Equal(AppSettings.DefaultOpenAiModel, s.OpenAiModel);
        Assert.Equal("llama3", s.OllamaModel);
    }
}

public class LauncherPlacementTests
{
    [Fact]
    public void CentersInTheWorkArea()
    {
        Assert.Equal((460, 320), LauncherPlacement.Center(0, 0, 1920, 1040, 1000, 400));
        // Second monitor to the right, with a taskbar at the top.
        Assert.Equal((2380, 360), LauncherPlacement.Center(1920, 40, 3840, 1080, 1000, 400));
    }

    [Fact]
    public void NeverLeavesTheWorkArea()
    {
        Assert.Equal((0, 0), LauncherPlacement.Center(0, 0, 800, 600, 1000, 900));
        Assert.Equal(640, LauncherPlacement.FitVertically(900, 400, 0, 1040));
        Assert.Equal(100, LauncherPlacement.FitVertically(100, 400, 0, 1040));
        Assert.Equal(0, LauncherPlacement.FitVertically(-50, 400, 0, 1040));
    }
}
