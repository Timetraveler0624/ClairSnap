using System.Runtime.InteropServices;

namespace ClairSnap;

/// <summary>
/// 划词：读取当前前台程序里选中的文字。
/// 做法和大多数划词工具一样：替用户按一下 Ctrl+C，读剪贴板，再把剪贴板原来的内容放回去。
/// </summary>
static class Selection
{
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion u; }

    // 联合体按最大的成员（MOUSEINPUT）对齐，否则 64 位下 SendInput 会因为结构体大小不对而失败。
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 0x2;
    const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_C = 0x43;

    static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>返回选中的文字；什么都没选中、或者程序不让复制时返回 null。</summary>
    public static async Task<string?> GetSelectedTextAsync()
    {
        // 快捷键触发时 Alt、Shift 还按着，这时发 Ctrl+C 会变成 Ctrl+Alt+Shift+C。等手松开（最多一秒）。
        for (int i = 0; i < 50 && (Down(VK_MENU) || Down(VK_SHIFT) || Down(VK_CONTROL) || Down(VK_LWIN) || Down(VK_RWIN)); i++)
            await Task.Delay(20);

        var backup = Backup();
        uint before = GetClipboardSequenceNumber();

        SendCtrlC();
        bool changed = false;
        for (int i = 0; i < 20 && !changed; i++)
        {
            await Task.Delay(25);
            changed = GetClipboardSequenceNumber() != before;
        }
        if (!changed) return null;
        await Task.Delay(30); // 有些程序分几次写剪贴板，稍等它写完。

        string? text = null;
        Clip.Retry(() => text = Clipboard.ContainsText() ? Clipboard.GetText() : null);
        Restore(backup);
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    static void SendCtrlC()
    {
        static INPUT Key(int vk, bool up) => new()
        {
            type = INPUT_KEYBOARD,
            u = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } },
        };
        var inputs = new[] { Key(VK_CONTROL, false), Key(VK_C, false), Key(VK_C, true), Key(VK_CONTROL, true) };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    // 只备份常见格式：文字、富文本、网页片段、图片、文件。别的格式（某些程序的私有格式）放不回去，就不碰。
    static readonly string[] Formats =
    {
        DataFormats.UnicodeText, DataFormats.Text, DataFormats.Rtf, DataFormats.Html, DataFormats.Bitmap, DataFormats.FileDrop,
    };

    static DataObject? Backup()
    {
        DataObject? copy = null;
        Clip.Retry(() =>
        {
            var current = Clipboard.GetDataObject();
            if (current == null) return;
            foreach (var f in Formats)
            {
                try
                {
                    if (!current.GetDataPresent(f, false)) continue;
                    var data = current.GetData(f, false);
                    if (data == null) continue;
                    copy ??= new DataObject();
                    copy.SetData(f, data);
                }
                catch { }
            }
        });
        return copy;
    }

    /// <summary>原来是空的或者是放不回去的格式，就让刚复制的文字留在剪贴板里，不去清空。</summary>
    static void Restore(DataObject? backup)
    {
        if (backup != null) Clip.Retry(() => Clipboard.SetDataObject(backup, true));
    }
}
