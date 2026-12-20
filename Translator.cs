using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace ClairSnap;

/// <summary>流式回调：每来一段译文调一次 onText；模型在思考时调 onThinking。</summary>
sealed record TranslateCallbacks(Action<string> OnText, Action OnThinking);

static class Translator
{
    /// <summary>按设置选引擎。返回实际用到的引擎名，显示在状态栏里。</summary>
    public static Task<string> RunAsync(string text, Settings s, TranslateCallbacks cb, CancellationToken ct) =>
        s.UseLlm ? Llm.TranslateAsync(text, s, cb, ct) : FreeMt.TranslateAsync(text, s.TargetLanguage, cb, ct);

    internal static readonly HttpClient Http = CreateHttp();

    static HttpClient CreateHttp()
    {
        var http = new HttpClient(new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(10),
            AutomaticDecompression = DecompressionMethods.All,
        })
        { Timeout = Timeout.InfiniteTimeSpan };
        // 如实报上自己是谁。微软的接口不带 User-Agent 会拒绝（400 Client Browser Version not supported）。
        var version = typeof(Translator).Assembly.GetName().Version;
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"ClairSnap/{version?.ToString(3) ?? "1.0"}");
        return http;
    }

    /// <summary>
    /// OCR 出来的文字一行一断，句子常被拦腰截开。机翻是按句翻的，断开的半句会翻得很怪，
    /// 所以先把同一段里的行接回去：上一行不是以句末标点结尾，就和下一行连起来。空行保留为分段。
    /// </summary>
    public static string MergeLines(string text)
    {
        var sb = new StringBuilder();
        var lines = text.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0)
            {
                if (sb.Length > 0 && !sb.ToString().EndsWith("\n\n")) sb.Append(sb[^1] == '\n' ? "\n" : "\n\n");
                continue;
            }
            if (sb.Length > 0 && sb[^1] != '\n')
            {
                char prev = sb[^1];
                if (EndsSentence(prev)) sb.Append('\n');
                else if (!IsCjk(prev) && !IsCjk(line[0])) sb.Append(prev == '-' ? "" : " ");
            }
            sb.Append(line);
        }
        return sb.ToString().Trim();
    }

    static bool EndsSentence(char c) => ".!?;:。！？；：…」』\"”)）".Contains(c);
    static bool IsCjk(char c) => c >= 0x2E80;
}

/// <summary>
/// 免费机翻，无需注册和 Key：先用微软 Edge 浏览器内置翻译的接口，失败了换谷歌网页翻译的接口。
/// 两个都不是公开文档化的 API，随时可能变；失败时会提示用户换成大模型。
/// </summary>
static class FreeMt
{
    public static async Task<string> TranslateAsync(string text, string target, TranslateCallbacks cb, CancellationToken ct)
    {
        text = Translator.MergeLines(text);
        var secondary = Lang.Secondary(target)?.Code;

        Exception? first = null;
        try
        {
            var (result, detected) = await MicrosoftAsync(text, target, ct);
            if (secondary != null && Same(detected, target))
                (result, _) = await MicrosoftAsync(text, secondary, ct);
            cb.OnText(result);
            return "Microsoft";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { first = ex; Log.Error("translate.microsoft", ex); }

        try
        {
            var (result, detected) = await GoogleAsync(text, target, ct);
            if (secondary != null && Same(detected, target))
                (result, _) = await GoogleAsync(text, secondary, ct);
            cb.OnText(result);
            return "Google";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            Log.Error("translate.google", ex);
            throw new Exception(L.T(
                "免费翻译暂时连不上，可以在设置里换成大模型。",
                "Free translation is unavailable right now. You can switch to an LLM in Settings.") + $" ({first?.Message})");
        }
    }

    /// <summary>检测到的语言和目标语言是不是同一种（zh-CN 与 zh-Hans 算同一种）。</summary>
    static bool Same(string? detected, string target)
    {
        if (string.IsNullOrEmpty(detected)) return false;
        string d = detected switch { "zh-CN" or "zh-SG" or "zh" => "zh-Hans", "zh-TW" or "zh-HK" => "zh-Hant", _ => detected };
        return string.Equals(d, target, StringComparison.OrdinalIgnoreCase)
            || string.Equals(d.Split('-')[0], target, StringComparison.OrdinalIgnoreCase);
    }

    static async Task<(string Text, string? Detected)> MicrosoftAsync(string text, string to, CancellationToken ct)
    {
        var url = $"https://edge.microsoft.com/translate/translatetext?to={Uri.EscapeDataString(to)}&isEnterpriseClient=false";
        var body = new JsonArray(text).ToJsonString();
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        var json = await SendAsync(req, ct);
        var item = JsonNode.Parse(json)?[0];
        var result = (string?)item?["translations"]?[0]?["text"] ?? throw new Exception("empty response");
        return (result, (string?)item?["detectedLanguage"]?["language"]);
    }

    static async Task<(string Text, string? Detected)> GoogleAsync(string text, string to, CancellationToken ct)
    {
        string tl = to switch { "zh-Hans" => "zh-CN", "zh-Hant" => "zh-TW", _ => to };
        var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl={tl}&dt=t";
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("q", text) }),
        };
        var json = await SendAsync(req, ct);
        var root = JsonNode.Parse(json);
        var sb = new StringBuilder();
        foreach (var seg in root?[0]?.AsArray() ?? new JsonArray())
            sb.Append((string?)seg?[0]);
        if (sb.Length == 0) throw new Exception("empty response");
        return (sb.ToString(), (string?)root?[2]);
    }

    static async Task<string> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var resp = await Translator.Http.SendAsync(req, timeout.Token);
        var body = await resp.Content.ReadAsStringAsync(timeout.Token);
        if (!resp.IsSuccessStatusCode) throw new Exception($"HTTP {(int)resp.StatusCode}");
        return body;
    }
}

/// <summary>OpenAI 兼容接口：读模型列表、流式翻译。DeepSeek、OpenAI、Gemini、OpenRouter、Ollama 都走这一套。</summary>
static class Llm
{
    public sealed record Preset(string Name, string Url)
    {
        public override string ToString() => Name;
    }

    public static Preset[] Presets => new Preset[]
    {
        new("DeepSeek", "https://api.deepseek.com"),
        new("OpenAI", "https://api.openai.com/v1"),
        new("Gemini", "https://generativelanguage.googleapis.com/v1beta/openai"),
        new("OpenRouter", "https://openrouter.ai/api/v1"),
        new(L.T("硅基流动", "SiliconFlow"), "https://api.siliconflow.cn/v1"),
        new(L.T("Ollama（本地）", "Ollama (local)"), "http://localhost:11434/v1"),
    };

    static string Join(string baseUrl, string path) => baseUrl.Trim().TrimEnd('/') + path;

    static void Authorize(HttpRequestMessage req, string apiKey)
    {
        // 本地服务（Ollama、LM Studio）不需要 Key，空着就不带这个头。
        if (!string.IsNullOrWhiteSpace(apiKey))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
    }

    public static async Task<List<ModelInfo>> ListModelsAsync(string baseUrl, string apiKey, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, Join(baseUrl, "/models"));
        Authorize(req, apiKey);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        using var resp = await Translator.Http.SendAsync(req, timeout.Token);
        var body = await resp.Content.ReadAsStringAsync(timeout.Token);
        if (!resp.IsSuccessStatusCode) throw new Exception(Describe(resp, body, apiKey));

        var list = new List<ModelInfo>();
        foreach (var m in JsonNode.Parse(body)?["data"]?.AsArray() ?? new JsonArray())
        {
            if (m is null) continue;
            list.Add(new ModelInfo
            {
                Id = (string?)m["id"] ?? "",
                Name = Str(m["name"]),
                ContextWindow = Long(m["context_window"]) ?? Long(m["context_length"]),
                InputModalities = Strings(m["input_modalities"]),
                EffortLevels = Strings(m["effort"]?["supported_levels"]),
                DefaultEffort = Str(m["effort"]?["default_level"]),
            });
        }
        return list.Where(m => m.Id.Length > 0).OrderBy(m => m.Id).ToList();
    }

    // 各家 /models 的扩展字段五花八门，类型不对就当没有。
    static string? Str(JsonNode? n) { try { return (string?)n; } catch { return null; } }
    static long? Long(JsonNode? n) { try { return (long?)n; } catch { return null; } }

    static List<string> Strings(JsonNode? node) =>
        node is JsonArray arr ? arr.Select(Str).Where(x => !string.IsNullOrEmpty(x)).Select(x => x!).ToList() : new();

    static string SystemPrompt(string target)
    {
        var t = Lang.Find(target)?.EnglishName ?? target;
        var alt = Lang.Secondary(target)?.EnglishName;
        return $"You are a translation engine. Translate the user's text into {t}." +
               (alt != null ? $" If the text is already in {t}, translate it into {alt} instead." : "") +
               " Output only the translation: no explanations, no quotes, no prefixes. Keep the original paragraphs and line breaks." +
               " The text comes from OCR of a screenshot or from a text selection, so it may contain recognition errors or broken line breaks;" +
               " infer the intended meaning and translate it fluently.";
    }

    public static async Task<string> TranslateAsync(string text, Settings s, TranslateCallbacks cb, CancellationToken ct)
    {
        bool sendEffort = !string.IsNullOrEmpty(s.Effort);
        try
        {
            await StreamAsync(text, s, sendEffort, cb, ct);
        }
        catch (HttpRequestException ex) when (sendEffort && ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
        {
            // 不少兼容接口不认 reasoning_effort，或者不认某个取值（DeepSeek 回 422，多数回 400）。去掉它再试一次。
            Log.Info($"400 with reasoning_effort={s.Effort}, retrying without it: {ex.Message}");
            await StreamAsync(text, s, false, cb, ct);
        }
        return string.IsNullOrWhiteSpace(s.Model) ? "LLM" : s.Model;
    }

    static async Task StreamAsync(string text, Settings s, bool sendEffort, TranslateCallbacks cb, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["model"] = s.Model,
            ["stream"] = true,
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = SystemPrompt(s.TargetLanguage) },
                new JsonObject { ["role"] = "user", ["content"] = text }),
        };
        if (sendEffort) body["reasoning_effort"] = s.Effort;

        using var req = new HttpRequestMessage(HttpMethod.Post, Join(s.BaseUrl, "/chat/completions"))
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        Authorize(req, s.ApiKey);

        // 只给“拿到响应头”设上限；之后流式输出多久都行，用户关窗口会取消。
        using var headerTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        headerTimeout.CancelAfter(TimeSpan.FromSeconds(45));
        using var resp = await Translator.Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, headerTimeout.Token);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException(Describe(resp, await resp.Content.ReadAsStringAsync(ct), s.ApiKey), null, resp.StatusCode);

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            if (!line.StartsWith("data:")) continue;
            var data = line[5..].Trim();
            if (data == "[DONE]") break;

            JsonNode? node;
            try { node = JsonNode.Parse(data); } catch { continue; }
            if (node?["error"] is JsonNode err)
                throw new Exception(Str(err["message"]) ?? err.ToJsonString());

            // Azure 的第一块、带 usage 的最后一块，choices 都是空数组。
            if (node?["choices"] is not JsonArray { Count: > 0 } choices) continue;
            var delta = choices[0]?["delta"];
            var content = Str(delta?["content"]);
            if (!string.IsNullOrEmpty(content)) cb.OnText(content);
            else if (!string.IsNullOrEmpty(Str(delta?["reasoning_content"]) ?? Str(delta?["reasoning"]))) cb.OnThinking();
        }
    }

    static string Describe(HttpResponseMessage resp, string body, string apiKey)
    {
        string? msg = null;
        try { msg = Str(JsonNode.Parse(body)?["error"]?["message"]); } catch { }
        int code = (int)resp.StatusCode;
        return code switch
        {
            401 when string.IsNullOrWhiteSpace(apiKey) => L.T("这个接口需要 API Key（401）", "This endpoint needs an API key (401)"),
            401 => L.T("API Key 不对（401）", "Invalid API key (401)"),
            402 => L.T("余额不足（402）", "Insufficient balance (402)"),
            404 => L.T("接口地址或模型名不对（404）", "Wrong endpoint URL or model name (404)"),
            429 => L.T("请求太频繁或额度用完（429）", "Rate limited or out of quota (429)"),
            _ => $"{code} {msg ?? resp.ReasonPhrase}",
        };
    }
}
