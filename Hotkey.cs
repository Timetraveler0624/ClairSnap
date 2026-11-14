using System.Runtime.InteropServices;

namespace ClairSnap;

/// <summary>全局快捷键：一个隐藏窗口接收 WM_HOTKEY。</summary>
sealed class HotkeyWindow : NativeWindow, IDisposable
{
    const int WM_HOTKEY = 0x0312;
    const int Id = 1;
    const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    bool registered;
    public event Action? Pressed;

    public HotkeyWindow() => CreateHandle(new CreateParams());

    public bool Register(Keys combo)
    {
        Unregister();
        uint mods = MOD_NOREPEAT;
        if (combo.HasFlag(Keys.Alt)) mods |= MOD_ALT;
        if (combo.HasFlag(Keys.Control)) mods |= MOD_CONTROL;
        if (combo.HasFlag(Keys.Shift)) mods |= MOD_SHIFT;
        registered = RegisterHotKey(Handle, Id, mods, (uint)(combo & Keys.KeyCode));
        return registered;
    }

    public void Unregister()
    {
        if (registered) UnregisterHotKey(Handle, Id);
        registered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY) Pressed?.Invoke();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();
        DestroyHandle();
    }
}

/// <summary>设置窗口里录快捷键用的输入框：按下组合键即记录。</summary>
sealed class HotkeyBox : TextBox
{
    Keys combo;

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
        set { combo = value; Text = Format(value); }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (keyData is Keys.Tab or (Keys.Tab | Keys.Shift) or Keys.Escape or Keys.Enter)
            return base.ProcessCmdKey(ref msg, keyData);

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
        Text = Format(combo);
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
        if (key == Keys.None) return "还没按下具体的键。";
        bool standalone = key is >= Keys.F1 and <= Keys.F24 or Keys.PrintScreen or Keys.Pause;
        if (standalone) return null;
        if (mods == Keys.None)
            return $"单独一个「{Format(k)}」做全局快捷键，打字时每次按到它都会被截图抢走。";
        if (mods == Keys.Shift)
            return $"「{Format(k)}」做全局快捷键，ClairSnap 开着的时候，任何地方都打不出这个键的 Shift 字符（比如大写字母）。";
        return null;
    }
}
