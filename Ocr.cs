using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace ClairSnap;

/// <summary>Windows 自带的离线 OCR（Windows.Media.Ocr）。</summary>
static class Ocr
{
    public static async Task<string> RecognizeAsync(Bitmap source)
    {
        var zh = OcrEngine.TryCreateFromLanguage(new Language("zh-Hans-CN"));
        var en = OcrEngine.TryCreateFromLanguage(new Language("en-US"));
        var main = zh ?? OcrEngine.TryCreateFromUserProfileLanguages()
                   ?? throw new InvalidOperationException("这台电脑没有可用的 OCR 语言包");

        // 屏幕文字通常很小，放大两倍识别率明显更好；同时不能超过引擎的尺寸上限。
        double scale = Math.Min(2.0, (double)OcrEngine.MaxImageDimension / Math.Max(source.Width, source.Height));
        using var bmp = Resize(source, scale);

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;

        var decoder = await BitmapDecoder.CreateAsync(ms.AsRandomAccessStream());
        using var soft = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);

        var mainResult = await main.RecognizeAsync(soft);
        var lines = mainResult.Lines.Select(l => (Text: JoinWords(l.Words.Select(w => w.Text)), Box: Bounds(l))).ToList();

        // 中文引擎认西文很差（Clair → CIair，2.0 → 2，0）。纯西文的行，换成英文引擎在同一高度认出的那一行。
        if (en != null && zh != null && lines.Any(l => !l.Text.Any(IsHan)))
        {
            var enLines = (await en.RecognizeAsync(soft)).Lines.Select(l => (Text: l.Text, Box: Bounds(l))).ToList();
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Text.Any(IsHan)) continue;
                var best = enLines.OrderByDescending(e => Overlap(lines[i].Box, e.Box)).FirstOrDefault();
                if (best.Text != null && Overlap(lines[i].Box, best.Box) > 0.5)
                    lines[i] = (best.Text, lines[i].Box);
            }
        }
        return string.Join("\r\n", lines.Select(l => l.Text));
    }

    static Windows.Foundation.Rect Bounds(OcrLine line)
    {
        var rects = line.Words.Select(w => w.BoundingRect).ToList();
        if (rects.Count == 0) return default;
        double l = rects.Min(r => r.X), t = rects.Min(r => r.Y);
        double r = rects.Max(x => x.X + x.Width), b = rects.Max(x => x.Y + x.Height);
        return new Windows.Foundation.Rect(l, t, r - l, b - t);
    }

    /// <summary>两行在垂直方向和水平方向的重叠程度（相对较矮/较窄的那个），取较小值。</summary>
    static double Overlap(Windows.Foundation.Rect a, Windows.Foundation.Rect b)
    {
        double v = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
        double h = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
        if (v <= 0 || h <= 0) return 0;
        return Math.Min(v / Math.Min(a.Height, b.Height), h / Math.Min(a.Width, b.Width));
    }

    static Bitmap Resize(Bitmap src, double scale)
    {
        int w = Math.Max(1, (int)(src.Width * scale));
        int h = Math.Max(1, (int)(src.Height * scale));
        var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(dst);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
        return dst;
    }

    // 中文引擎会把每个汉字当成一个“词”，用空格隔开。只在两个西文词之间保留空格。
    static string JoinWords(IEnumerable<string> words)
    {
        var sb = new StringBuilder();
        foreach (var w in words)
        {
            if (w.Length == 0) continue;
            if (sb.Length > 0 && NeedsSpace(sb[sb.Length - 1], w[0])) sb.Append(' ');
            sb.Append(w);
        }
        return sb.ToString();
    }

    static bool IsCjk(char c) => c >= 0x2E80;

    /// <summary>真正的汉字、假名、谚文；不含全角标点。</summary>
    static bool IsHan(char c) => c is (>= '\u3040' and <= '\u30FF') or (>= '\u3400' and <= '\u9FFF') or (>= '\uAC00' and <= '\uD7AF') or (>= '\uF900' and <= '\uFAFF');

    static bool NeedsSpace(char prev, char next) =>
        !IsCjk(prev) && !IsCjk(next) && !",.;:!?)]}%".Contains(next) && !"([{".Contains(prev);
}
