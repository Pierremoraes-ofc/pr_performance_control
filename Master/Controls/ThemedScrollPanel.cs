namespace Master.Controls;

internal sealed class ThemedScrollPanel : Panel
{
    private readonly Panel _viewport = new() { Dock = DockStyle.Fill };
    private readonly Panel _track = new() { Dock = DockStyle.Right, Width = 8, Cursor = Cursors.Hand };
    private readonly Panel _thumb = new() { Width = 8, Cursor = Cursors.Hand };
    public Panel Content { get; } = new() { BackColor = Color.Transparent };
    private int _offset;
    private int _dragY;
    internal int ViewportWidth => _viewport.ClientSize.Width;

    public ThemedScrollPanel()
    {
        Dock = DockStyle.Fill;
        _viewport.Controls.Add(Content);
        _track.Controls.Add(_thumb);
        Controls.Add(_viewport);
        Controls.Add(_track);
        _track.BringToFront();
        Resize += (_, _) => RefreshScroll();
        Content.SizeChanged += (_, _) => RefreshScroll();
        WireWheel(_viewport);
        _track.MouseWheel += ScrollWheel;
        _thumb.MouseWheel += ScrollWheel;
        _track.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) ScrollToThumb(e.Y - _thumb.Height / 2); };
        _thumb.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            _dragY = e.Y;
            _thumb.Capture = true;
        };
        _thumb.MouseMove += (_, e) =>
        {
            if (_thumb.Capture && e.Button == MouseButtons.Left)
                ScrollToThumb(_track.PointToClient(Cursor.Position).Y - _dragY);
        };
        _thumb.MouseUp += (_, _) => _thumb.Capture = false;
        ApplyPalette();
    }

    private void WireWheel(Control control)
    {
        control.MouseWheel += ScrollWheel;
        control.ControlAdded += (_, e) => { if (e.Control != null) WireWheel(e.Control); };
        if (control.TabStop)
            control.Enter += (_, _) => EnsureControlInView(control);
        foreach (Control child in control.Controls) WireWheel(child);
    }

    private void EnsureControlInView(Control control)
    {
        if (!IsHandleCreated || Maximum == 0) return;
        int top = PointToClient(control.PointToScreen(Point.Empty)).Y;
        if (top < 0) SetOffset(_offset + top - 4);
        else if (top + control.Height > ClientSize.Height)
            SetOffset(_offset + top + control.Height - ClientSize.Height + 4);
    }

    private int Maximum => Math.Max(0, Content.Height - ClientSize.Height);

    private void ScrollWheel(object? sender, MouseEventArgs e)
    {
        if (Maximum == 0 || e is HandledMouseEventArgs { Handled: true }) return;
        if (sender is ComboBox or UpDownBase or TrackBar) return;
        SetOffset(_offset - Math.Sign(e.Delta) * 32);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
    }

    private void ScrollToThumb(int y)
    {
        int travel = _track.Height - _thumb.Height;
        if (travel > 0) SetOffset((int)Math.Round((double)y * Maximum / travel));
    }

    public void Reveal(Control section) => SetOffset(section.Top - 6);

    internal void EnsureRangeVisible(int top, int height)
    {
        if (top < _offset) SetOffset(top);
        else if (top + height > _offset + ClientSize.Height) SetOffset(top + height - ClientSize.Height);
    }

    public void SetOffset(int offset)
    {
        _offset = Math.Clamp(offset, 0, Maximum);
        RefreshScroll();
    }

    public void RefreshScroll()
    {
        int height = ClientSize.Height;
        bool scroll = Maximum > 0 && height > 0;
        _track.Visible = scroll;
        _offset = Math.Clamp(_offset, 0, Maximum);
        Content.Top = -_offset;
        if (!scroll) return;
        int thumbHeight = Math.Clamp((int)((double)height * height / Content.Height), Math.Min(24, height), height);
        _thumb.SetBounds(0, (int)((double)_offset / Maximum * (height - thumbHeight)), 8, thumbHeight);
    }

    public void ApplyPalette() => ApplyPalette(PanelTheme.Surface,
        PanelTheme.Mix(PanelTheme.Form, PanelTheme.On(PanelTheme.Form), .08f), PanelTheme.Scrollbar);

    internal void ApplyPalette(Color surface, Color track, Color thumb)
    {
        BackColor = surface;
        _viewport.BackColor = surface;
        _track.BackColor = track;
        _thumb.BackColor = thumb;
        _track.Tag = _thumb.Tag = "theme-fixed";
    }
}
