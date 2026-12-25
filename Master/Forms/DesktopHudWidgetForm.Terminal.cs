using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using Master.Controls;
using Master.Models;

namespace Master.Forms;

public partial class DesktopHudWidgetForm
{
    private const int TerminalHeaderHeight = 29;
    private const int TerminalPadding = 8;
    private const int TerminalScrollbarWidth = 7;
    private readonly record struct TerminalLayoutKey(Size Size, float Dpi, string Family, float FontSize,
        FontStyle Style, int Spacing, string Prompt, string Text);
    private sealed record TerminalLayout(TerminalLayoutKey Key, Rectangle Body, Rectangle Track, string[] Lines,
        float LineHeight, float PromptWidth, RectangleF Caret, float MaxScroll);

    private TerminalLayout? _terminalLayout;
    private System.Windows.Forms.Timer? _terminalTimer;
    private float _terminalScroll;
    private int? _terminalDragOffset;
    private long _terminalHoverStart;
    private bool _terminalManualScroll;
    private bool _terminalCaretVisible = true;
    private bool IsTerminalNote => _config.GraphStyle == HudGraphStyle.NotesCheatSheet && _config.NotesDisplayMode == 2;

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Point point);

    private void DrawTerminalNote(Graphics g, int width, int height, Font font)
    {
        Color background = _config.GetBackgroundColor();
        Color promptColor = ApplyTextGlow(_config.GetNotesLeftColor());
        Color foreground = ApplyTextGlow(_config.GetNotesRightColor());
        DrawTerminalHeader(g, width, background, promptColor, foreground);

        string title = string.IsNullOrWhiteSpace(_config.Title) ? "Nota de terminal" : _config.Title.Trim();
        string text = _config.NotesRawText ?? "";
        if (_config.TextForceUpperCase)
        {
            title = title.ToUpperInvariant();
            text = text.ToUpperInvariant();
        }
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        var key = new TerminalLayoutKey(new Size(width, height), g.DpiY, font.Name, font.Size, font.Style,
            _config.TextLineSpacing, $"{title}:~$ ", text);
        if (_terminalLayout?.Key != key)
            _terminalLayout = MeasureTerminal(g, font, format, key);

        var layout = _terminalLayout;
        _terminalScroll = Math.Clamp(_terminalScroll, 0, layout.MaxScroll);
        if (layout.Body.Width <= 0 || layout.Body.Height <= 0) return;

        using var promptBrush = new SolidBrush(promptColor);
        using var textBrush = new SolidBrush(foreground);
        var clipState = g.Save();
        g.SetClip(layout.Body, CombineMode.Intersect);
        float y = layout.Body.Top - _terminalScroll;
        g.DrawString(key.Prompt, font, promptBrush, layout.Body.Left, y, format);
        int first = Math.Clamp((int)(_terminalScroll / layout.LineHeight), 0, layout.Lines.Length);
        for (int index = first; index < layout.Lines.Length; index++)
        {
            float rowTop = y + index * layout.LineHeight;
            if (rowTop >= layout.Body.Bottom) break;
            float x = layout.Body.Left + (index == 0 ? layout.PromptWidth : 0);
            g.DrawString(layout.Lines[index], font, textBrush, x, rowTop, format);
        }
        if (_isPreview || _terminalCaretVisible)
        {
            var caret = layout.Caret;
            caret.Offset(layout.Body.Left, y);
            g.FillRectangle(promptBrush, caret);
        }
        g.Restore(clipState);

        if (layout.Track.IsEmpty) return;
        using var rail = new SolidBrush(PanelTheme.Mix(background, foreground, .12f));
        using var thumb = new SolidBrush(PanelTheme.Mix(background, foreground, _terminalDragOffset.HasValue ? .68f : .43f));
        g.FillRectangle(rail, layout.Track);
        g.FillRectangle(thumb, TerminalThumb(layout));
    }

    private static TerminalLayout MeasureTerminal(Graphics g, Font font, StringFormat format, TerminalLayoutKey key)
    {
        var body = new Rectangle(TerminalPadding, TerminalHeaderHeight + 6,
            Math.Max(0, key.Size.Width - TerminalPadding * 2), Math.Max(0, key.Size.Height - TerminalHeaderHeight - 14));
        float glyphHeight = font.GetHeight(g);
        float lineHeight = Math.Max(1, glyphHeight + key.Spacing);
        float promptWidth = WidthOf(key.Prompt);
        float cursorWidth = Math.Max(4, WidthOf("0"));
        string[] paragraphs = key.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var layout = Fit(body, Rectangle.Empty);
        if (layout.MaxScroll <= 0 || body.Width <= TerminalScrollbarWidth + 5 || body.Height <= 0) return layout;
        var track = new Rectangle(body.Right - TerminalScrollbarWidth, body.Top, TerminalScrollbarWidth, body.Height);
        body.Width -= TerminalScrollbarWidth + 5;
        return Fit(body, track);

        float WidthOf(string value) => g.MeasureString(value, font, int.MaxValue, format).Width;

        TerminalLayout Fit(Rectangle viewport, Rectangle track)
        {
            if (viewport.IsEmpty || viewport.Width <= 0 || viewport.Height <= 0)
                return new TerminalLayout(key, viewport, track, [], lineHeight, promptWidth, RectangleF.Empty, 0);
            var lines = new List<string>();
            foreach (string paragraph in paragraphs)
            {
                if (paragraph.Length == 0)
                {
                    lines.Add("");
                    continue;
                }
                int start = 0;
                while (start < paragraph.Length)
                {
                    bool firstLine = lines.Count == 0;
                    float available = viewport.Width - (firstLine ? promptWidth : 0);
                    var remaining = paragraph.AsSpan(start);
                    int fitted = 0;
                    if (available > 0)
                        g.MeasureString(remaining, font, new SizeF(available, glyphHeight + 1), format, out fitted, out _);
                    if (fitted == 0 && firstLine)
                    {
                        lines.Add("");
                        continue;
                    }
                    if (fitted == 0)
                        fitted = StringInfo.GetNextTextElementLength(remaining);
                    else if (fitted < remaining.Length && char.IsHighSurrogate(remaining[fitted - 1]))
                        fitted += 1;
                    lines.Add(remaining[..fitted].ToString());
                    start += fitted;
                }
            }
            float end = (lines.Count == 1 ? promptWidth : 0) + WidthOf(lines[^1]);
            if (end + cursorWidth > viewport.Width)
            {
                lines.Add("");
                end = 0;
            }
            float scroll = Math.Max(0, (lines.Count - 1) * lineHeight + glyphHeight - viewport.Height);
            return new TerminalLayout(key, viewport, track, lines.ToArray(), lineHeight, promptWidth,
                new RectangleF(end, (lines.Count - 1) * lineHeight, cursorWidth, glyphHeight), scroll);
        }
    }

    private static void DrawTerminalHeader(Graphics g, int width, Color background, Color accent, Color foreground)
    {
        using var header = new SolidBrush(PanelTheme.Mix(background, Color.Black, .37f));
        g.FillRectangle(header, 0, 0, width, TerminalHeaderHeight);
        using var badge = new SolidBrush(PanelTheme.Mix(background, accent, .26f));
        g.FillRectangle(badge, 8, 6, 20, 17);
        using var code = new Pen(accent, 1.2f);
        g.DrawLines(code, [new Point(12, 10), new Point(16, 14), new Point(12, 18)]);
        g.DrawLine(code, 18, 18, 23, 18);
        if (width < 83) return;
        using var chrome = new Pen(PanelTheme.Mix(background, foreground, .69f), 1f);
        g.DrawLine(chrome, width - 61, 16, width - 53, 16);
        g.DrawRectangle(chrome, width - 39, 11, 8, 7);
        g.DrawLine(chrome, width - 17, 11, width - 10, 18);
        g.DrawLine(chrome, width - 17, 18, width - 10, 11);
    }

    private Rectangle TerminalThumb(TerminalLayout layout)
    {
        var track = layout.Track;
        float ratio = track.Height / (track.Height + layout.MaxScroll);
        int thumbHeight = Math.Clamp((int)(track.Height * ratio), Math.Min(15, track.Height), track.Height);
        int offset = (int)Math.Round((track.Height - thumbHeight) * _terminalScroll / Math.Max(1, layout.MaxScroll));
        return new Rectangle(track.X, track.Y + offset, track.Width, thumbHeight);
    }

    private void ScrollTerminalTo(float value)
    {
        float scroll = Math.Clamp(value, 0, _terminalLayout?.MaxScroll ?? 0);
        if (_terminalScroll == scroll) return;
        _terminalScroll = scroll;
        RenderToScreen();
    }

    private void SyncTerminalAnimation()
    {
        if (_isPreview || !IsTerminalNote || !Visible)
        {
            _terminalTimer?.Stop();
            _terminalHoverStart = 0;
            _terminalManualScroll = false;
            return;
        }
        if (_terminalTimer == null)
        {
            _terminalTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _terminalTimer.Tick += (_, _) => UpdateTerminalAnimation();
        }
        _terminalTimer.Start();
    }

    private void UpdateTerminalAnimation()
    {
        if (_terminalLayout is not { } layout || !Visible || !IsHandleCreated || _noteEditor is { Visible: true }) return;
        long now = Environment.TickCount64;
        float previousScroll = _terminalScroll;
        if (layout.MaxScroll > 0 && !_terminalDragOffset.HasValue)
        {
            Point cursor = Cursor.Position;
            Point position = PointToClient(cursor);
            bool inside = ClientRectangle.Contains(position) && WindowFromPoint(cursor) == Handle;
            if (inside && !layout.Track.Contains(position))
            {
                if (_terminalHoverStart == 0) _terminalHoverStart = now;
                if (!_terminalManualScroll && now - _terminalHoverStart >= 700)
                    _terminalScroll = Math.Min(layout.MaxScroll, _terminalScroll + 1.6f);
            }
            else
            {
                _terminalHoverStart = 0;
                // Crossing from the scrollbar back into the text keeps manual control.
                if (!inside) _terminalManualScroll = false;
            }
        }
        bool showCaret = (now / 525 & 1) == 0;
        bool repaintCaret = _terminalCaretVisible != showCaret &&
            layout.Caret.Top - _terminalScroll < layout.Body.Height &&
            layout.Caret.Bottom > _terminalScroll;
        _terminalCaretVisible = showCaret;
        if (_terminalScroll != previousScroll || repaintCaret) RenderToScreen();
    }

    private bool IsTerminalChrome(Point point) =>
        IsTerminalNote && Width >= 83 && point.X >= Width - 68 && point.Y < TerminalHeaderHeight;

    private bool OnTerminalScrollTrack(Point point) =>
        IsTerminalNote && _terminalLayout is { Track.IsEmpty: false } layout && layout.Track.Contains(point);

    private bool StartTerminalScroll(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !OnTerminalScrollTrack(e.Location) || _terminalLayout is not { } layout) return false;
        _terminalManualScroll = true;
        var thumb = TerminalThumb(layout);
        if (thumb.Contains(e.Location))
        {
            _terminalDragOffset = e.Y - thumb.Top;
            Capture = true;
        }
        else
        {
            ScrollTerminalTo(_terminalScroll + (e.Y < thumb.Top ? -1 : 1) * layout.Body.Height);
        }
        return true;
    }

    private bool MoveTerminalScroll(MouseEventArgs e)
    {
        if (_terminalDragOffset is not int offset || _terminalLayout is not { } layout) return false;
        int travel = layout.Track.Height - TerminalThumb(layout).Height;
        if (travel > 0)
            ScrollTerminalTo((e.Y - offset - layout.Track.Top) * layout.MaxScroll / travel);
        return true;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) _terminalDragOffset = null;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (IsTerminalNote && _terminalLayout is { MaxScroll: > 0 } layout)
        {
            _terminalManualScroll = true;
            ScrollTerminalTo(_terminalScroll - e.Delta / 120f * layout.LineHeight * 3);
        }
        base.OnMouseWheel(e);
    }
}