using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace ClairSnap;

/// <summary>OpenAI 兼容接口：读模型列表、流式翻译。</summary>
static class Llm
{
    static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    static string Join(string baseUrl, string path) => baseUrl.Trim().TrimEnd('/') + path;

    public static async Task<List<ModelInfo>> ListModelsAsync(string baseUrl, string apiKey, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, Join(baseUrl, "/models"));
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        using var resp = await Http.SendAsync(req, timeout.Token);
        var body = await resp.Content.ReadAsStringAsync(timeout.Token);
        if (!resp.IsSuccessStatusCode) throw new Exception(Describe(resp, body));

        var list = new List<ModelInfo>();
        foreach (var m in JsonNode.Parse(body)?["data"]?.AsArray() ?? new JsonArray())
        {
            if (m is null) continue;
            list.Add(new ModelInfo
            {
                Id = (string?)m["id"] ?? "",
                Name = (string?)m["name"],
                ContextWindow = (long?)m["context_window"],
                InputModalities = Strings(m["input_modalities"]),
                EffortLevels = Strings(m["effort"]?["supported_levels"]),
                DefaultEffort = (string?)m["effort"]?["default_level"],
            });
        }
        return list.Where(m => m.Id.Length > 0).ToList();
    }

    static List<string> Strings(JsonNode? node) =>
        node is JsonArray arr ? arr.Select(x => (string?)x ?? "").Where(x => x.Length > 0).ToList() : new();

    static string SystemPrompt(string target) =>
        $"你是一个翻译引擎。把用户发来的文本翻译成{target}；如果原文本身已经是{target}，就翻译成英文。" +
        "只输出译文，不要解释，不要加引号或前缀，保留原有的段落和换行结构。" +
        "原文来自截图 OCR，可能有少量识别错误或被打断的换行，请按语义理解后通顺地翻译。";

    public static async Task TranslateAsync(string text, Settings s, Action<string> onText, Action onThinking, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["model"] = s.Model,
            ["stream"] = true,
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = SystemPrompt(s.TargetLanguage) },
                new JsonObject { ["role"] = "user", ["content"] = text }),
        };
        if (!string.IsNullOrEmpty(s.Effort)) body["reasoning_effort"] = s.Effort;

        using var req = new HttpRequestMessage(HttpMethod.Post, Join(s.BaseUrl, "/chat/completions"))
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.ApiKey);

        using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!resp.IsSuccessStatusCode)
            throw new Exception(Describe(resp, await resp.Content.ReadAsStringAsync(ct)));

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            if (!line.StartsWith("data:")) continue;
            var data = line[5..].Trim();
            if (data == "[DONE]") break;

            var delta = JsonNode.Parse(data)?["choices"]?[0]?["delta"];
            var content = (string?)delta?["content"];
            if (!string.IsNullOrEmpty(content)) onText(content);
            else if (!string.IsNullOrEmpty((string?)delta?["reasoning_content"])) onThinking();
        }
    }

    static string Describe(HttpResponseMessage resp, string body)
    {
        string? msg = null;
        try { msg = (string?)JsonNode.Parse(body)?["error"]?["message"]; } catch { }
        int code = (int)resp.StatusCode;
        return code switch
        {
            401 => "API Key 不对（401）",
            402 => "余额不足（402）",
            429 => "请求太频繁（429）",
            _ => $"{code} {msg ?? resp.ReasonPhrase}",
        };
    }
}
