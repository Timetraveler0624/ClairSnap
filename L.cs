using System.Globalization;

namespace ClairSnap;

/// <summary>
/// 界面语言。字符串直接以 (中文, English) 成对写在调用处，读代码时一眼能看到两种说法。
/// </summary>
static class L
{
    /// <summary>当前界面是否中文。由 <see cref="Apply"/> 设置。</summary>
    public static bool Zh { get; private set; } = SystemIsChinese;

    static bool SystemIsChinese => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";

    /// <param name="setting">"auto" / "zh" / "en"</param>
    public static void Apply(string? setting) => Zh = setting switch
    {
        "zh" => true,
        "en" => false,
        _ => SystemIsChinese,
    };

    public static string T(string zh, string en) => Zh ? zh : en;
}

/// <summary>翻译目标语言。代码同时用于免费机翻接口；EnglishName 写进大模型提示词。</summary>
sealed record Lang(string Code, string Native, string EnglishName)
{
    public override string ToString() => Native;

    public static readonly Lang[] All =
    {
        new("zh-Hans", "简体中文", "Simplified Chinese"),
        new("zh-Hant", "繁體中文", "Traditional Chinese"),
        new("en", "English", "English"),
        new("ja", "日本語", "Japanese"),
        new("ko", "한국어", "Korean"),
        new("fr", "Français", "French"),
        new("de", "Deutsch", "German"),
        new("es", "Español", "Spanish"),
        new("ru", "Русский", "Russian"),
        new("pt", "Português", "Portuguese"),
    };

    public static Lang? Find(string? code) => All.FirstOrDefault(l => l.Code == code);

    /// <summary>把系统语言（zh-CN、zh-TW、ja-JP……）映射到列表里的一项。</summary>
    public static Lang? FromCulture(CultureInfo c)
    {
        if (c.TwoLetterISOLanguageName == "zh")
        {
            string n = c.Name;
            bool trad = n.Contains("Hant") || n.EndsWith("TW") || n.EndsWith("HK") || n.EndsWith("MO");
            return Find(trad ? "zh-Hant" : "zh-Hans");
        }
        return Find(c.TwoLetterISOLanguageName);
    }

    /// <summary>新装时的默认目标语言：系统语言，系统是英文或不在列表里时用英文。</summary>
    public static string DefaultTarget => FromCulture(CultureInfo.CurrentUICulture)?.Code ?? "en";

    /// <summary>
    /// 原文本身已经是目标语言时改译成什么：目标不是英文就译成英文；
    /// 目标是英文时译成系统语言（系统也是英文就不改，返回 null）。
    /// </summary>
    public static Lang? Secondary(string target)
    {
        if (target != "en") return Find("en");
        var native = FromCulture(CultureInfo.CurrentUICulture);
        return native is { Code: not "en" } ? native : null;
    }

    /// <summary>旧版设置里存的是显示名（“简体中文”），迁移成代码。</summary>
    public static string Migrate(string? value) =>
        Find(value)?.Code
        ?? All.FirstOrDefault(l => l.Native == value)?.Code
        ?? DefaultTarget;
}
