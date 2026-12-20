using System.Drawing.Drawing2D;

namespace ClairSnap;

/// <summary>配色、字体、图标。整体是低饱和的炭灰 + 暖白。</summary>
static class Ui
{
    public static readonly Color Ink = Color.FromArgb(38, 38, 38);
    public static readonly Color InkHover = Color.FromArgb(62, 62, 62);
    public static readonly Color Paper = Color.FromArgb(246, 246, 244);
    public static readonly Color Line = Color.FromArgb(232, 232, 229);
    public static readonly Color Muted = Color.FromArgb(128, 128, 124);
    public static readonly Color Light = Color.FromArgb(236, 236, 236);

    /// <summary>中文界面用微软雅黑；英文界面用 Segoe UI，西文字形更舒服。</summary>
    public static string FontFamily => L.Zh ? "Microsoft YaHei UI" : "Segoe UI";

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Button Button(string text, bool primary = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Ink : Line,
            ForeColor = primary ? Color.White : Ink,
            Padding = new Padding(10, 2, 10, 2),
            Margin = new Padding(8, 0, 0, 0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? InkHover : Color.FromArgb(222, 222, 218);
        return b;
    }

    static Icon? icon, trayIcon;

    /// <summary>
    /// 图标来自嵌入的 assets/ClairSnap.ico（由 tools/make-icon.ps1 生成），里面每个尺寸都单独画过。
    /// Icon 对象保留整个 ico 的数据，窗口取大小图标时会各自挑最合适的那张。
    /// </summary>
    public static Icon AppIcon => icon ??= LoadIcon();

    /// <summary>托盘按系统小图标尺寸取（125% 缩放是 20px，150% 是 24px），高缩放屏幕上也清晰。</summary>
    public static Icon TrayIcon => trayIcon ??= new Icon(AppIcon, SystemInformation.SmallIconSize);

    static Icon LoadIcon()
    {
        using var stream = typeof(Ui).Assembly.GetManifestResourceStream("ClairSnap.ico");
        return stream != null ? new Icon(stream) : SystemIcons.Application;
    }
}
