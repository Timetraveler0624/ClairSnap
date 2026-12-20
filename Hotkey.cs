using System.Runtime.InteropServices;

namespace ClairSnap;

/// <summary>全局快捷键：一个隐藏窗口接收 WM_HOTKEY，可以同时注册多个。</summary>
sealed class HotkeyWindow : NativeWindow, IDisposable
{
    const int WM_HOTKEY = 0x0312;
    const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    readonly Dictionary<int, Action> handlers = new();
    readonly HashSet<int> registered = new();

    public HotkeyWindow() => CreateHandle(new CreateParams());

    /// <summary>注册（或改注册）编号为 id 的快捷键。combo 没有具体按键时只注销。被占用时返回 false。</summary>
    public bool Register(int id, Keys combo, Action handler)
    {
        Unregister(id);
        handlers[id] = handler;
        if ((combo & Keys.KeyCode) == Keys.None) return true;

        uint mods = MOD_NOREPEAT;
        if (combo.HasFlag(Keys.Alt)) mods |= MOD_ALT;
        if (combo.HasFlag(Keys.Control)) mods |= MOD_CONTROL;
        if (combo.HasFlag(Keys.Shift)) mods |= MOD_SHIFT;
        if (!RegisterHotKey(Handle, id, mods, (uint)(combo & Keys.KeyCode))) return false;
        registered.Add(id);
        return true;
    }

    public void Unregister(int id)
    {
        if (registered.Remove(id)) UnregisterHotKey(Handle, id);
    }

    public void UnregisterAll()
    {
        foreach (var id in registered.ToList()) Unregister(id);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && handlers.TryGetValue((int)m.WParam, out var h)) h();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}

/// <summary>设置窗口里录快捷键用的输入框：按下组合键即记录。允许清空时，Backspace / Delete 清除。</summary>
sealed class HotkeyBox : TextBox
{
    Keys combo;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AllowNone { get; init; }

    public HotkeyBox()
    {
        ReadOnly = true;
        BackColor = Color.White;
        Cursor = Cursors.Hand;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Keys Combo
    {
        get => combo;
        set { combo = value; Text = Display(value); }
    }

    string Display(Keys k) => (k & Keys.KeyCode) == Keys.None && AllowNone ? L.T("不启用", "Off") : Format(k);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (keyData is Keys.Tab or (Keys.Tab | Keys.Shift) or Keys.Escape or Keys.Enter)
            return base.ProcessCmdKey(ref msg, keyData);

        if (AllowNone && keyData is Keys.Back or Keys.Delete)
        {
            Combo = Keys.None;
            return true;
        }
        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            Text = Format(keyData & Keys.Modifiers) + " + …";
            return true;
        }
        Combo = keyData;
        return true;
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Text = Display(combo);
    }

    public static string Format(Keys k)
    {
        var parts = new List<string>();
        if (k.HasFlag(Keys.Control)) parts.Add("Ctrl");
        if (k.HasFlag(Keys.Alt)) parts.Add("Alt");
        if (k.HasFlag(Keys.Shift)) parts.Add("Shift");
        var key = k & Keys.KeyCode;
        if (key is not (Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu))
            parts.Add(KeyName(key));
        return string.Join(" + ", parts);
    }

    static string KeyName(Keys key) => key switch
    {
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
        Keys.PrintScreen => "PrtSc",
        Keys.Oemtilde => "`",
        Keys.OemMinus => "-",
        Keys.Oemplus => "=",
        Keys.Oemcomma => ",",
        Keys.OemPeriod => ".",
        Keys.OemQuestion => "/",
        _ => key.ToString(),
    };

    /// <summary>返回 null 表示没问题；否则是一句提醒。</summary>
    public static string? Warning(Keys k)
    {
        var key = k & Keys.KeyCode;
        var mods = k & Keys.Modifiers;
        if (key == Keys.None) return L.T("还没按下具体的键。", "No key pressed yet.");
        bool standalone = key is >= Keys.F1 and <= Keys.F24 or Keys.PrintScreen or Keys.Pause;
        if (standalone) return null;
        if (mods == Keys.None)
            return L.T(
                $"单独一个「{Format(k)}」做全局快捷键，打字时每次按到它都会被抢走。",
                $"Using \"{Format(k)}\" alone as a global shortcut will steal it every time you type it.");
        if (mods == Keys.Shift)
            return L.T(
                $"「{Format(k)}」做全局快捷键，ClairSnap 开着的时候，任何地方都打不出这个键的 Shift 字符（比如大写字母）。",
                $"With \"{Format(k)}\" as a global shortcut, you won't be able to type its shifted character (such as a capital letter) anywhere while ClairSnap is running.");
        return null;
    }
}
