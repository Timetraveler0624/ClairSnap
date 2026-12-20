using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ClairSnap;

/// <summary>
/// 冻结全屏 → 框选 → 工具条。
/// 截图本身（框选、复制、保存）在这里完成；“拿截图去做什么”（提取文字、翻译）通过 Extract 事件交给外面。
/// </summary>
sealed class CaptureOverlay : Form
{
    /// <summary>选区图像、选区在屏幕上的位置、是否要翻译。</summary>
    public event Action<Bitmap, Rectangle, bool>? Extract;

    /// <summary>贴图：选区图像、选区在屏幕上的位置。</summary>
    public event Action<Bitmap, Rectangle>? Pin;

    sealed class Tool
    {
        public required string Text;
        public required Action Run;
        public bool Primary;
        public bool GapBefore;
        public Rectangle Bounds;
    }

    enum Mode { Idle, Creating, Moving, Resizing }

    [Flags]
    enum Edge { None = 0, L = 1, T = 2, R = 4, B = 8, Inside = 16 }

    readonly Settings settings;
    readonly Rectangle screen;
    readonly Bitmap shot, dim;
    readonly List<Tool> tools;

    Font? font;
    float fontScale;
    Rectangle sel, bar;
    Mode mode;
    Edge resizing;
    Point anchor;
    Rectangle selAtDown;
    int hover = -1;

    /// <summary>
    /// 界面缩放跟着“当前在看的那块屏”走：没有选区时是鼠标所在的屏，有选区时是选区中心所在的屏。
    /// 遮罩横跨所有屏幕，窗体自己的 DeviceDpi 只代表其中一块，混合缩放时不能用。
    /// </summary>
    float S = 1f;
    bool HasSel => sel.Width >= 2 && sel.Height >= 2;

    Font UiFont
    {
        get
        {
            if (font == null || fontScale != S)
            {
                font?.Dispose();
                font = new Font(Ui.FontFamily, 12.5f * S, FontStyle.Regular, GraphicsUnit.Pixel);
                fontScale = S;
            }
            return font;
        }
    }

    /// <summary>窗体坐标 → 屏幕坐标。</summary>
    Point ToScreen(Point p) => new(p.X + screen.X, p.Y + screen.Y);

    /// <summary>某一点（窗体坐标）所在显示器的范围（窗体坐标）。</summary>
    Rectangle MonitorAt(Point p)
    {
        var r = Screen.FromPoint(ToScreen(p)).Bounds;
        r.Offset(-screen.X, -screen.Y);
        return r;
    }

    public CaptureOverlay(Settings settings)
    {
        this.settings = settings;
        screen = SystemInformation.VirtualScreen;

        shot = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(shot))
            g.CopyFromScreen(screen.Location, Point.Empty, screen.Size);

        dim = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(dim))
        {
            var all = new Rectangle(Point.Empty, screen.Size);
            g.DrawImage(shot, all, all, GraphicsUnit.Pixel);
            using var veil = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
            g.FillRectangle(veil, all);
        }

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = screen;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        Text = "ClairSnap";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);

        tools = new()
        {
            new Tool { Text = L.T("提取文字", "Text"), Run = () => Emit(false) },
            new Tool { Text = L.T("翻译", "Translate"), Run = () => Emit(true) },
            new Tool { Text = L.T("贴图", "Pin"), Run = EmitPin },
            new Tool { Text = L.T("保存", "Save"), Run = Save },
            new Tool { Text = L.T("取消", "Cancel"), Run = Close, GapBefore = true },
            new Tool { Text = L.T("复制", "Copy"), Run = Copy, Primary = true },
        };

        S = Dpi.ScaleAt(Cursor.Position);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
    }

    protected override void WndProc(ref Message m)
    {
        // 遮罩横跨多块缩放不同的屏幕时，系统会按“窗体主要落在哪块屏”发 DPI 变化，
        // WinForms 默认会照着改窗体尺寸，遮罩就和截图错位了。这里吞掉，尺寸始终等于整个虚拟桌面。
        if (m.Msg == Dpi.WM_DPICHANGED) { m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }

    // ───────────── 绘制 ─────────────

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var clip = e.ClipRectangle;

        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(dim, clip, clip, GraphicsUnit.Pixel);
        if (HasSel)
        {
            var r = Rectangle.Intersect(sel, clip);
            if (!r.IsEmpty) g.DrawImage(shot, r, r, GraphicsUnit.Pixel);
        }
        g.CompositingMode = CompositingMode.SourceOver;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (!HasSel)
        {
            DrawHint(g);
            return;
        }

        using (var pen = new Pen(Ui.Light, 1))
        {
            g.SmoothingMode = SmoothingMode.None;
            g.DrawRectangle(pen, sel.X, sel.Y, sel.Width - 1, sel.Height - 1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        if (mode != Mode.Creating) DrawHandles(g);
        DrawSizeLabel(g);
        if (mode == Mode.Idle) DrawToolbar(g);
    }

    Rectangle hintBox;

    void DrawHint(Graphics g)
    {
        string text = L.T("拖动框选    左键双击 / 回车 截整屏    Esc 退出", "Drag to select    Double-click / Enter  whole screen    Esc  exit");
        var size = TextRenderer.MeasureText(g, text, UiFont, Size.Empty, TextFormatFlags.NoPadding);
        int padX = (int)(16 * S), padY = (int)(9 * S);
        // 提示放在鼠标所在那块屏的正上方，多屏时不会落在两块屏的接缝上。
        var mon = MonitorAt(PointToClient(Cursor.Position));
        var box = new Rectangle(mon.X + (mon.Width - size.Width) / 2 - padX, mon.Y + (int)(28 * S), size.Width + padX * 2, size.Height + padY * 2);
        hintBox = box;
        FillPill(g, box, Color.FromArgb(230, Ui.Ink));
        TextRenderer.DrawText(g, text, UiFont, box, Color.FromArgb(200, 200, 200), Ui.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    void DrawHandles(Graphics g)
    {
        int h = Math.Max(5, (int)(5 * S));
        using var fill = new SolidBrush(Ui.Light);
        foreach (var p in HandlePoints())
            g.FillRectangle(fill, p.X - h / 2, p.Y - h / 2, h, h);
    }

    IEnumerable<Point> HandlePoints()
    {
        int cx = sel.X + sel.Width / 2, cy = sel.Y + sel.Height / 2;
        int l = sel.Left, t = sel.Top, r = sel.Right - 1, b = sel.Bottom - 1;
        return new[] { new Point(l, t), new Point(cx, t), new Point(r, t), new Point(r, cy), new Point(r, b), new Point(cx, b), new Point(l, b), new Point(l, cy) };
    }

    void DrawSizeLabel(Graphics g)
    {
        string text = $"{sel.Width} × {sel.Height}";
        var size = TextRenderer.MeasureText(g, text, UiFont, Size.Empty, TextFormatFlags.NoPadding);
        int padX = (int)(8 * S), padY = (int)(4 * S), gap = (int)(6 * S);
        int w = size.Width + padX * 2, h = size.Height + padY * 2;
        int y = sel.Top - gap - h;
        if (y < 0) y = sel.Top + gap;
        var box = new Rectangle(sel.Left, y, w, h);
        FillPill(g, box, Color.FromArgb(220, Ui.Ink));
        TextRenderer.DrawText(g, text, UiFont, box, Ui.Light, Ui.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    void LayoutToolbar()
    {
        S = Dpi.ScaleAt(ToScreen(new Point(sel.X + sel.Width / 2, sel.Y + sel.Height / 2)));
        int h = (int)(34 * S), padX = (int)(13 * S), gap = (int)(6 * S), inset = (int)(4 * S);
        int x = inset;
        foreach (var t in tools)
        {
            if (t.GapBefore) x += gap;
            int w = TextRenderer.MeasureText(t.Text, UiFont, Size.Empty, TextFormatFlags.NoPadding).Width + padX * 2;
            t.Bounds = new Rectangle(x, inset, w, h - inset * 2);
            x += w;
        }
        int total = x + inset;

        // 工具条夹在选区所在那块屏里，不跑到别的屏上去。
        var mon = MonitorAt(new Point(sel.X + sel.Width / 2, sel.Y + sel.Height / 2));
        int left = Math.Clamp(sel.Right - total, mon.Left, Math.Max(mon.Left, mon.Right - total));
        int top = sel.Bottom + gap;
        if (top + h > mon.Bottom) top = sel.Top - gap - h;
        if (top < mon.Top) top = sel.Bottom - gap - h;

        bar = new Rectangle(left, top, total, h);
        foreach (var t in tools) t.Bounds.Offset(left, top);
    }

    void DrawToolbar(Graphics g)
    {
        FillPill(g, bar, Ui.Ink, 7 * S);
        for (int i = 0; i < tools.Count; i++)
        {
            var t = tools[i];
            Color back = Ui.Ink, fore = Color.FromArgb(214, 214, 214);
            if (t.Primary)
            {
                back = i == hover ? Color.White : Ui.Light;
                fore = Ui.Ink;
                FillPill(g, t.Bounds, back, 5 * S);
            }
            else if (i == hover)
            {
                back = Ui.InkHover;
                fore = Color.White;
                FillPill(g, t.Bounds, back, 5 * S);
            }
            TextRenderer.DrawText(g, t.Text, UiFont, t.Bounds, fore, back,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    void FillPill(Graphics g, Rectangle r, Color color, float radius = -1)
    {
        if (radius < 0) radius = 6 * S;
        using var brush = new SolidBrush(color);
        using var path = Ui.RoundRect(r, radius);
        g.FillPath(brush, path);
    }

    // ───────────── 鼠标 ─────────────

    Edge HitTest(Point p)
    {
        if (!HasSel) return Edge.None;
        int t = (int)(6 * S);
        if (!Rectangle.Inflate(sel, t, t).Contains(p)) return Edge.None;

        var e = Edge.None;
        if (Math.Abs(p.X - sel.Left) <= t) e |= Edge.L;
        else if (Math.Abs(p.X - sel.Right) <= t) e |= Edge.R;
        if (Math.Abs(p.Y - sel.Top) <= t) e |= Edge.T;
        else if (Math.Abs(p.Y - sel.Bottom) <= t) e |= Edge.B;
        if (e == Edge.None && sel.Contains(p)) e = Edge.Inside;
        return e;
    }

    static Cursor CursorFor(Edge e) => e switch
    {
        Edge.L | Edge.T or Edge.R | Edge.B => Cursors.SizeNWSE,
        Edge.R | Edge.T or Edge.L | Edge.B => Cursors.SizeNESW,
        Edge.L or Edge.R => Cursors.SizeWE,
        Edge.T or Edge.B => Cursors.SizeNS,
        Edge.Inside => Cursors.SizeAll,
        _ => Cursors.Cross,
    };

    Rectangle FromPoints(Point a, Point b)
    {
        int l = Math.Clamp(Math.Min(a.X, b.X), 0, screen.Width), r = Math.Clamp(Math.Max(a.X, b.X), 0, screen.Width);
        int t = Math.Clamp(Math.Min(a.Y, b.Y), 0, screen.Height), btm = Math.Clamp(Math.Max(a.Y, b.Y), 0, screen.Height);
        return Rectangle.FromLTRB(l, t, r, btm);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            if (HasSel) { sel = Rectangle.Empty; mode = Mode.Idle; Invalidate(); }
            else Close();
            return;
        }
        if (e.Button != MouseButtons.Left) return;

        if (mode == Mode.Idle && HasSel && bar.Contains(e.Location))
        {
            tools.FirstOrDefault(t => t.Bounds.Contains(e.Location))?.Run();
            return;
        }

        var hit = HitTest(e.Location);
        anchor = e.Location;
        selAtDown = sel;
        if (hit == Edge.Inside) mode = Mode.Moving;
        else if (hit != Edge.None) { mode = Mode.Resizing; resizing = hit; }
        else { mode = Mode.Creating; sel = new Rectangle(e.Location, Size.Empty); }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = e.Location;
        switch (mode)
        {
            case Mode.Creating:
                sel = FromPoints(anchor, p);
                break;

            case Mode.Moving:
                var r = selAtDown;
                r.Offset(p.X - anchor.X, p.Y - anchor.Y);
                r.X = Math.Clamp(r.X, 0, screen.Width - r.Width);
                r.Y = Math.Clamp(r.Y, 0, screen.Height - r.Height);
                sel = r;
                break;

            case Mode.Resizing:
                int l = selAtDown.Left, t = selAtDown.Top, rt = selAtDown.Right, b = selAtDown.Bottom;
                if (resizing.HasFlag(Edge.L)) l = p.X;
                if (resizing.HasFlag(Edge.R)) rt = p.X;
                if (resizing.HasFlag(Edge.T)) t = p.Y;
                if (resizing.HasFlag(Edge.B)) b = p.Y;
                sel = FromPoints(new Point(l, t), new Point(rt, b));
                break;

            case Mode.Idle:
                if (!HasSel)
                {
                    Cursor = Cursors.Cross;
                    // 鼠标换到另一块屏时，提示跟过去。
                    float s = Dpi.ScaleAt(ToScreen(p));
                    if (!MonitorAt(p).Contains(hintBox.Location) || s != S) { S = s; Invalidate(); }
                    return;
                }
                int h = bar.Contains(p) ? tools.FindIndex(x => x.Bounds.Contains(p)) : -1;
                Cursor = h >= 0 ? Cursors.Hand : bar.Contains(p) ? Cursors.Default : CursorFor(HitTest(p));
                if (h != hover) { hover = h; Invalidate(bar); }
                return;
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || mode == Mode.Idle) return;
        if (!HasSel) sel = Rectangle.Empty;
        mode = Mode.Idle;
        if (HasSel) LayoutToolbar();
        Invalidate();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left) return;
        if (!HasSel) SelectAll();
        else if (sel.Contains(e.Location) && !bar.Contains(e.Location)) Copy();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyData)
        {
            case Keys.Escape: Close(); break;
            case Keys.Enter: if (HasSel) Copy(); else SelectAll(); break;
            case Keys.Control | Keys.C: if (HasSel) Copy(); break;
            case Keys.Control | Keys.S: if (HasSel) Save(); break;
            case Keys.Control | Keys.P: if (HasSel) EmitPin(); break;
        }
    }

    /// <summary>“整屏”指鼠标所在的那一块屏。</summary>
    void SelectAll()
    {
        sel = MonitorAt(PointToClient(Cursor.Position));
        mode = Mode.Idle;
        LayoutToolbar();
        Invalidate();
    }

    // ───────────── 动作 ─────────────

    Bitmap Crop() => shot.Clone(sel, PixelFormat.Format32bppArgb);

    void Copy()
    {
        using var img = Crop();
        if (!Clip.SetImage(img))
        {
            MessageBox.Show(this, L.T("剪贴板被别的程序占着，没复制上。再试一次？", "The clipboard is busy (locked by another app). Try again?"),
                "ClairSnap", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Close();
    }

    void Save()
    {
        using var img = Crop();
        if (ImageFile.SaveWithDialog(this, img, settings)) Close();
    }

    void EmitPin()
    {
        var img = Crop();
        var onScreen = sel;
        onScreen.Offset(screen.Location);
        Hide();
        Pin?.Invoke(img, onScreen);
        Close();
    }

    void Emit(bool translate)
    {
        var img = Crop();
        var onScreen = sel;
        onScreen.Offset(screen.Location);
        Hide();
        Extract?.Invoke(img, onScreen, translate);
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            shot.Dispose();
            dim.Dispose();
            font?.Dispose();
        }
        base.Dispose(disposing);
    }
}
