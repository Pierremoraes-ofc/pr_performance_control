using FontAwesome.Sharp;
using Master.Models;
using Master.Services;

namespace Master.Controls;

internal static class PanelTheme
{
    public static bool IsDark => biblioteca.DayNight == 1;
    public static PanelThemeColors Custom => IsDark ? JsonConfigService.Settings.DarkPanelColors : JsonConfigService.Settings.LightPanelColors;
    public static Color Form => Get(Custom.Form, IsDark ? Color.FromArgb(36, 36, 38) : Color.FromArgb(241, 241, 243));
    public static Color Surface => Mix(Form, IsDark ? Color.White : Color.Black, .045f);
    public static Color Input => Mix(Form, IsDark ? Color.Black : Color.White, .42f);
    public static Color Button => Get(Custom.Button, Surface);
    public static Color Accent => Get(Custom.Accent, Color.Lime);
    public static Color Text => Get(Custom.Text, On(Form));
    public static Color Icon => Get(Custom.Icon, Text);
    public static Color Outline => Mix(Form, On(Form), .29f);
    public static Color Scrollbar => Get(Custom.Scrollbar, Mix(Form, On(Form), .38f));

    private static Color Get(string? hex, Color fallback) => HudWidgetConfig.ReadColor(hex, fallback);

    public static Color On(Color color) =>
        (color.R * .299 + color.G * .587 + color.B * .114) >= 143 ? Color.FromArgb(20, 20, 20) : Color.White;

    public static Color Mix(Color baseColor, Color overlay, float amount) => Color.FromArgb(
        (int)(baseColor.R + (overlay.R - baseColor.R) * amount),
        (int)(baseColor.G + (overlay.G - baseColor.G) * amount),
        (int)(baseColor.B + (overlay.B - baseColor.B) * amount));

    public static void StyleButton(Button button, bool active = false)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = active ? Accent : Button;
        button.ForeColor = On(button.BackColor);
        button.FlatAppearance.BorderColor = active ? Mix(Accent, button.ForeColor, .24f) : Outline;
        button.FlatAppearance.MouseOverBackColor = Mix(button.BackColor, button.ForeColor, .12f);
        button.FlatAppearance.MouseDownBackColor = Mix(button.BackColor, button.ForeColor, .22f);
        if (button is IconButton icon) icon.IconColor = active ? button.ForeColor : Icon;
    }

    // Tags are only used to preserve the visual role of controls with their own colors.
    public static void Apply(Control root)
    {
        if (root.Tag as string == "theme-fixed") return;
        switch (root)
        {
            case ThemedScrollPanel scroll:
                scroll.ApplyPalette();
                break;
            case System.Windows.Forms.Form form:
                form.BackColor = Form;
                form.ForeColor = Text;
                break;
            case GroupBox group:
                group.ForeColor = Text;
                break;
            case Panel panel when panel is not FlowLayoutPanel || panel.BackColor.A != 0:
                if (panel.BackColor.A != 0) panel.BackColor = Surface;
                panel.ForeColor = Text;
                break;
            case IconPictureBox icon:
                icon.IconColor = Icon;
                break;
            case Button button:
                StyleButton(button, button.Tag as string == "theme-primary");
                break;
            case ComboBox combo:
                root.BackColor = Input;
                root.ForeColor = On(Input);
                if (combo.DrawMode == DrawMode.Normal)
                {
                    combo.DrawMode = DrawMode.OwnerDrawFixed;
                    combo.DrawItem += DrawComboItem;
                }
                break;
            case TextBoxBase or UpDownBase:
                root.BackColor = Input;
                root.ForeColor = On(Input);
                break;
            case Label or CheckBox:
                root.ForeColor = Text;
                break;
            case TrackBar:
                root.BackColor = root.Parent?.BackColor is { A: 255 } back ? back : Surface;
                root.ForeColor = Text;
                break;
        }
        foreach (Control child in root.Controls) Apply(child);
        root.Invalidate();
    }

    private static void DrawComboItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox combo) return;
        bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        Color background = selected ? Accent : Input;
        using var brush = new SolidBrush(background);
        e.Graphics.FillRectangle(brush, e.Bounds);
        if (e.Index >= 0)
        {
            var bounds = e.Bounds;
            bounds.Inflate(-3, 0);
            TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font, bounds, On(background),
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform);
        }
        e.DrawFocusRectangle();
    }

}

internal sealed class ThemedCheckBox : CheckBox
{
    public ThemedCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        // Buffered child paints can copy stale pixels from a sibling inside a layered form.
        SetStyle(ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, false);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    private void PaintBackground(PaintEventArgs e)
    {
        // WinForms simulates transparency by asking the parent to paint through the
        // child's graphics. Fill this small surface directly so buffered paints
        // inside translucent windows cannot copy unrelated controls into it.
        Color background = BackColor;
        for (Control? control = Parent; background.A != 255 && control != null; control = control.Parent)
            background = control.BackColor;

        using var brush = new SolidBrush(background.A == 255 ? background : PanelTheme.Surface);
        e.Graphics.FillRectangle(brush, e.ClipRectangle);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Appearance == Appearance.Button)
        {
            base.OnPaint(e);
            return;
        }

        PaintBackground(e);

        const int size = 12;
        var box = new Rectangle(0, (Height - size) / 2, size, size);
        Color fill = Checked ? (Enabled ? PanelTheme.Accent : PanelTheme.Mix(PanelTheme.Accent, PanelTheme.Surface, .7f)) : PanelTheme.Input;
        using var brush = new SolidBrush(fill);
        using var outline = new Pen(Checked ? PanelTheme.Mix(fill, PanelTheme.On(fill), .25f) : PanelTheme.Outline);
        e.Graphics.FillRectangle(brush, box);
        e.Graphics.DrawRectangle(outline, box);
        if (Checked)
        {
            using var tick = new Pen(PanelTheme.On(fill), 1.5f);
            e.Graphics.DrawLines(tick, [new Point(2, box.Y + 6), new Point(5, box.Y + 9), new Point(10, box.Y + 3)]);
        }

        var label = new Rectangle(17, 0, Math.Max(0, Width - 17), Height);
        if (label.Width > 0 && Text.Length > 0)
        {
            using var textBrush = new SolidBrush(Enabled ? ForeColor : PanelTheme.Mix(ForeColor, PanelTheme.Form, .46f));
            using var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
                HotkeyPrefix = UseMnemonic
                    ? (ShowKeyboardCues ? System.Drawing.Text.HotkeyPrefix.Show : System.Drawing.Text.HotkeyPrefix.Hide)
                    : System.Drawing.Text.HotkeyPrefix.None
            };
            e.Graphics.DrawString(Text, Font, textBrush, label, format);
        }
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
    }
}

internal sealed class ThemedTrackBar : TrackBar
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr GetRect(IntPtr hwnd, int message, IntPtr unused, out NativeRect rectangle);

    public ThemedTrackBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, false);
    }

    protected override void OnValueChanged(EventArgs e)
    {
        base.OnValueChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Orientation != Orientation.Horizontal)
        {
            base.OnPaint(e);
            return;
        }
        GetRect(Handle, 0x0419, IntPtr.Zero, out var thumb);
        GetRect(Handle, 0x041A, IntPtr.Zero, out var channel);
        e.Graphics.Clear(BackColor);
        int centerY = (thumb.Top + thumb.Bottom) / 2;
        using var track = new Pen(PanelTheme.Outline, 3);
        using var active = new Pen(PanelTheme.Accent, 3);
        e.Graphics.DrawLine(track, channel.Left, centerY, channel.Right, centerY);
        e.Graphics.DrawLine(active, channel.Left, centerY, (thumb.Left + thumb.Right) / 2, centerY);
        using var handle = new SolidBrush(Enabled ? PanelTheme.Accent : PanelTheme.Scrollbar);
        e.Graphics.FillRectangle(handle, (thumb.Left + thumb.Right) / 2 - 5, centerY - 7, 10, 14);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
    }
}
