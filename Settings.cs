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

public sealed class Settings
{
    public const Keys DefaultHotkey = Keys.Alt | Keys.Shift | Keys.A;

    public string Hotkey { get; set; } = DefaultHotkey.ToString();
    public string SaveFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ClairSnap");

    public string BaseUrl { get; set; } = "https://api.deepseek.com";
    public string ApiKeyProtected { get; set; } = "";
    public string Model { get; set; } = "deepseek-flash";
    /// <summary>空字符串 = 不发送 reasoning_effort。</summary>
    public string Effort { get; set; } = "none";
    public string TargetLanguage { get; set; } = "简体中文";
    public List<ModelInfo> Models { get; set; } = new();

    [JsonIgnore]
    public Keys HotkeyKeys
    {
        get => Enum.TryParse<Keys>(Hotkey, out var k) ? k : DefaultHotkey;
        set => Hotkey = value.ToString();
    }

    /// <summary>API Key 用 Windows DPAPI 加密后落盘，只有当前 Windows 用户能解开。</summary>
    [JsonIgnore]
    public string ApiKey
    {
        get
        {
            if (string.IsNullOrEmpty(ApiKeyProtected)) return "";
            try
            {
                var bytes = ProtectedData.Unprotect(Convert.FromBase64String(ApiKeyProtected), null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch { return ""; }
        }
        set
        {
            ApiKeyProtected = string.IsNullOrEmpty(value)
                ? ""
                : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));
        }
    }

    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClairSnap");
    static string FilePath => Path.Combine(Dir, "settings.json");
    public static bool Exists => File.Exists(FilePath);

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new();
        }
        catch { }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
    }

    public Settings Clone() => JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(this, Json), Json)!;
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
}
