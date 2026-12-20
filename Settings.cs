using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace ClairSnap;

/// <summary>从 GET /models 读到的模型元数据。字段缺失时为空。</summary>
public sealed class ModelInfo
{
    public string Id { get; set; } = "";
    public string? Name { get; set; }
    public long? ContextWindow { get; set; }
    public List<string> InputModalities { get; set; } = new();
    public List<string> EffortLevels { get; set; } = new();
    public string? DefaultEffort { get; set; }
}

/// <summary>某个接口地址下存的 Key、模型和模型列表。切换服务商时各自归位，不串用。</summary>
public sealed class ProviderProfile
{
    public string ApiKeyProtected { get; set; } = "";
    public string Model { get; set; } = "";
    public string Effort { get; set; } = "";
    public List<ModelInfo> Models { get; set; } = new();
}

public sealed class Settings
{
    public const Keys DefaultHotkey = Keys.Alt | Keys.Shift | Keys.A;
    public const Keys DefaultTranslateHotkey = Keys.Alt | Keys.S;

    public const string EngineFree = "free";
    public const string EngineLlm = "llm";

    // ── 截图 ──
    public string Hotkey { get; set; } = DefaultHotkey.ToString();
    public string SaveFolder { get; set; } = DefaultSaveFolder;

    // ── 文字 ──
    /// <summary>OCR 语言标签，空 = 自动。</summary>
    public string OcrLanguage { get; set; } = "";
    /// <summary>划词翻译快捷键，"None" = 不启用。</summary>
    public string TranslateHotkey { get; set; } = DefaultTranslateHotkey.ToString();

    // ── 翻译 ──
    /// <summary>free = 免费机翻（无需 Key），llm = OpenAI 兼容的大模型接口。旧版设置没有这一项，加载时补上。</summary>
    public string? Engine { get; set; }
    public string TargetLanguage { get; set; } = Lang.DefaultTarget;
    public string BaseUrl { get; set; } = "https://api.deepseek.com";
    public string ApiKeyProtected { get; set; } = "";
    public string Model { get; set; } = "deepseek-flash";
    /// <summary>空字符串 = 不发送 reasoning_effort。</summary>
    public string Effort { get; set; } = "";
    public List<ModelInfo> Models { get; set; } = new();
    /// <summary>各服务商的配置，键是规范化后的接口地址。上面几项是当前在用的那一份。</summary>
    public Dictionary<string, ProviderProfile> Providers { get; set; } = new();

    // ── 界面 ──
    /// <summary>auto / zh / en</summary>
    public string UiLanguage { get; set; } = "auto";
    /// <summary>结果窗口上次的大小（96 DPI 下的逻辑像素），0 = 默认。</summary>
    public int ResultWidth { get; set; }
    public int ResultHeight { get; set; }

    static string DefaultSaveFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ClairSnap");

    [JsonIgnore]
    public Keys HotkeyKeys
    {
        get => Enum.TryParse<Keys>(Hotkey, out var k) ? k : DefaultHotkey;
        set => Hotkey = value.ToString();
    }

    [JsonIgnore]
    public Keys TranslateHotkeyKeys
    {
        get => Enum.TryParse<Keys>(TranslateHotkey, out var k) ? k : Keys.None;
        set => TranslateHotkey = value.ToString();
    }

    [JsonIgnore]
    public bool UseLlm => Engine == EngineLlm;

    public static string NormalizeUrl(string url) => url.Trim().TrimEnd('/').ToLowerInvariant();

    public static string Protect(string plain) => string.IsNullOrEmpty(plain)
        ? ""
        : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser));

    public static string Unprotect(string blob)
    {
        if (string.IsNullOrEmpty(blob)) return "";
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(blob), null, DataProtectionScope.CurrentUser)); }
        catch { return ""; }
    }

    [JsonIgnore]
    public string SaveFolderOrDefault => string.IsNullOrWhiteSpace(SaveFolder) ? DefaultSaveFolder : SaveFolder;

    /// <summary>API Key 用 Windows DPAPI 加密后落盘，只有当前 Windows 用户能解开。</summary>
    [JsonIgnore]
    public string ApiKey
    {
        get => Unprotect(ApiKeyProtected);
        set => ApiKeyProtected = Protect(value);
    }

    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClairSnap");
    static string FilePath => Path.Combine(Dir, "settings.json");
    public static bool Exists => File.Exists(FilePath);

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Settings Load()
    {
        Settings s;
        try
        {
            s = File.Exists(FilePath)
                ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new()
                : new();
        }
        catch (Exception ex)
        {
            // 文件坏了：留一份备份再从默认值开始，免得用户的配置悄无声息地没了。
            Log.Error("settings.load", ex);
            try { File.Copy(FilePath, FilePath + ".broken", overwrite: true); } catch { }
            s = new();
        }

        // 旧版（0.1）迁移：填过 Key 的用户继续用大模型；目标语言从显示名改成代码。
        s.Engine ??= string.IsNullOrEmpty(s.ApiKeyProtected) ? EngineFree : EngineLlm;
        s.TargetLanguage = Lang.Migrate(s.TargetLanguage);
        // 按服务商分开存 Key 之前的设置：把当前这份归到它的地址下。
        s.Providers ??= new();
        if (!string.IsNullOrWhiteSpace(s.BaseUrl) && !s.Providers.ContainsKey(NormalizeUrl(s.BaseUrl)))
            s.Providers[NormalizeUrl(s.BaseUrl)] = new() { ApiKeyProtected = s.ApiKeyProtected, Model = s.Model, Effort = s.Effort, Models = s.Models };
        return s;
    }

    /// <summary>先写临时文件再替换，写到一半断电也不会把原文件弄坏。</summary>
    public void Save()
    {
        Directory.CreateDirectory(Dir);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        File.Move(tmp, FilePath, overwrite: true);
    }

    public bool TrySave()
    {
        try { Save(); return true; }
        catch (Exception ex) { Log.Error("settings.save", ex); return false; }
    }

    public Settings Clone() => JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(this, Json), Json)!;

    /// <summary>
    /// 把另一份设置的值抄进来。全程只有一个 Settings 实例：开着的结果窗口、贴图都拿着它的引用，
    /// 如果设置窗口保存时整个换掉，它们之后再存盘就会把旧值写回去。
    /// </summary>
    public void CopyFrom(Settings other)
    {
        foreach (var p in typeof(Settings).GetProperties())
            if (p.CanWrite && p.CanRead && p.GetCustomAttributes(typeof(JsonIgnoreAttribute), false).Length == 0)
                p.SetValue(this, p.GetValue(other));
    }
}

static class AutoStart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "ClairSnap";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(Name) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(Name, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(Name, false);
        }
    }

    /// <summary>exe 挪过位置后，自启项还指着旧路径。启动时顺手改到当前位置。</summary>
    public static void RefreshPath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(Name) is string old && old != $"\"{Environment.ProcessPath}\"")
                key.SetValue(Name, $"\"{Environment.ProcessPath}\"");
        }
        catch { }
    }
}
