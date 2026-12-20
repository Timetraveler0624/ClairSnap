using System.Runtime.InteropServices;

namespace ClairSnap;

/// <summary>出错时写一行到 %APPDATA%\ClairSnap\log.txt。从不记录 API Key 或识别出的文字。</summary>
static class Log
{
    static readonly object Gate = new();
    public static string FilePath => Path.Combine(Settings.Dir, "log.txt");

    public static void Error(string where, Exception ex) => Write($"[{where}] {ex}");

    public static void Info(string text) => Write(text);

    static void Write(string text)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Settings.Dir);
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > 512 * 1024)
                    File.Move(FilePath, FilePath + ".old", overwrite: true);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}{Environment.NewLine}");
            }
        }
        catch { }
    }
}

/// <summary>剪贴板经常被别的程序短暂锁住，读写都要重试。</summary>
static class Clip
{
    public static bool SetImage(Image img) => Retry(() => Clipboard.SetImage(img));

    public static bool SetText(string text) => Retry(() => Clipboard.SetText(text));

    public static bool Retry(Action action)
    {
        for (int i = 0; ; i++)
        {
            try { action(); return true; }
            catch (ExternalException) when (i < 6) { Thread.Sleep(40); }
            catch (Exception ex)
            {
                Log.Error("clipboard", ex);
                return false;
            }
        }
    }
}

/// <summary>每块显示器各自的缩放。PerMonitorV2 下坐标都是物理像素。</summary>
static class Dpi
{
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(Point pt, uint flags);

    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

    public const int WM_DPICHANGED = 0x02E0;

    /// <summary>屏幕上某一点所在显示器的缩放倍数（1.0 = 100%）。</summary>
    public static float ScaleAt(Point screenPoint)
    {
        try
        {
            var mon = MonitorFromPoint(screenPoint, 2 /* MONITOR_DEFAULTTONEAREST */);
            if (GetDpiForMonitor(mon, 0, out uint x, out _) == 0 && x > 0) return x / 96f;
        }
        catch { }
        return 1f;
    }
}
