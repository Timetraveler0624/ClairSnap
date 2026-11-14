using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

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

    public const string FontFamily = "Microsoft YaHei UI";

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

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    static Icon? icon;
    public static Icon AppIcon => icon ??= MakeIcon();

    // 一块圆角炭灰底，两只对角的取景框角。
    static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var bg = new SolidBrush(Color.FromArgb(52, 52, 52)))
            using (var path = RoundRect(new RectangleF(1, 1, 30, 30), 7))
                g.FillPath(bg, path);
            using var pen = new Pen(Light, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, new PointF[] { new(8, 15), new(8, 8), new(15, 8) });
            g.DrawLines(pen, new PointF[] { new(24, 17), new(24, 24), new(17, 24) });
        }
        var h = bmp.GetHicon();
        using var tmp = Icon.FromHandle(h);
        var owned = (Icon)tmp.Clone();
        DestroyIcon(h);
        return owned;
    }
}
