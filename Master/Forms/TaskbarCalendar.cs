using System.Globalization;

namespace Master.Forms;

internal sealed class TaskbarCalendar : Control
{
    private static readonly CultureInfo Locale = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly string[] Weekdays = ["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"];
    private readonly Color _accent;
    private readonly System.Windows.Forms.Timer _clock = new() { Interval = 1000 };
    private DateTime _month = MonthOf(DateTime.Today);
    private int Cell => Math.Max(27, Font.Height + 8);
    internal int ContentHeight => 2 * Cell + 7 * (Cell - 4) + 4;

    internal TaskbarCalendar(Color surface, Color ink, Color accent)
    {
        _accent = accent;
        BackColor = surface;
        ForeColor = ink;
        AccessibleName = "Calendário. Setas mudam o mês, Home volta para hoje.";
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.Selectable, true);
        _clock.Tick += (_, _) => Invalidate(new Rectangle(0, 0, Width, Cell));
        _clock.Start();
    }

    private static DateTime MonthOf(DateTime date) => new(date.Year, date.Month, 1);
    private Rectangle Arrow(bool next) => new(next ? Math.Max(0, Width - 30) : 4, Cell + 2, 26, Cell - 4);

    private void Navigate(int step)
    {
        _month = step == 0 ? MonthOf(DateTime.Today) : _month.AddMonths(step);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = Arrow(false).Contains(e.Location) || Arrow(true).Contains(e.Location) || e.Y < Cell
            ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (Arrow(false).Contains(e.Location)) Navigate(-1);
        else if (Arrow(true).Contains(e.Location)) Navigate(1);
        else if (e.Y < Cell) Navigate(0);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Home || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Left: Navigate(-1); break;
            case Keys.Right: Navigate(1); break;
            case Keys.Home: Navigate(0); break;
            default: return;
        }
        e.SuppressKeyPress = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int cell = Cell;
        int gridWidth = Math.Max(1, Width - 12);
        int gridTop = cell * 2;
        var now = DateTime.Now;
        var first = _month.AddDays(-(int)_month.DayOfWeek);
        Color muted = Tint(BackColor, ForeColor, .63f);
        using var bold = new Font(Font, FontStyle.Bold);
        using var tray = new SolidBrush(Tint(BackColor, ForeColor, .07f));
        using var today = new SolidBrush(_accent);
        e.Graphics.FillRectangle(tray, 3, gridTop, Math.Max(1, Width - 6), 7 * (cell - 4) + 1);
        Center(now.ToString("HH:mm:ss", Locale), new Rectangle(0, 2, Width, cell - 3), bold, _accent);
        Center(_month.ToString("MMMM yyyy", Locale), new Rectangle(34, cell, Math.Max(1, Width - 68), cell), bold, ForeColor);
        foreach (bool next in new[] { false, true })
        {
            Rectangle arrow = Arrow(next);
            e.Graphics.FillRectangle(tray, arrow);
            Center(next ? "›" : "‹", arrow, bold, _accent);
        }
        for (int col = 0; col < 7; col++)
        {
            Center(Weekdays[col], GridCell(col, 0), Font, muted);
            for (int row = 0; row < 6; row++)
            {
                DateTime date = first.AddDays(row * 7 + col);
                var box = GridCell(col, row + 1);
                bool current = date.Date == now.Date;
                if (current)
                {
                    var marker = Rectangle.Inflate(box, -2, -2);
                    e.Graphics.FillRectangle(today, marker);
                }
                Center(date.Day.ToString(Locale), box, current ? bold : Font,
                    current ? Master.Controls.PanelTheme.On(_accent) : date.Month == _month.Month ? ForeColor : Tint(BackColor, ForeColor, .44f));
            }
        }

        Rectangle GridCell(int col, int row)
        {
            int left = 6 + col * gridWidth / 7;
            return new Rectangle(left, gridTop + row * Math.Max(20, cell - 4),
                Math.Max(1, 6 + (col + 1) * gridWidth / 7 - left), Math.Max(20, cell - 4));
        }
        void Center(string value, Rectangle bounds, Font font, Color color) =>
            TextRenderer.DrawText(e.Graphics, value, font, bounds, color, TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private static Color Tint(Color a, Color b, float factor) =>
        Color.FromArgb((int)(a.R + (b.R - a.R) * factor), (int)(a.G + (b.G - a.G) * factor), (int)(a.B + (b.B - a.B) * factor));

    protected override void Dispose(bool disposing)
    {
        if (disposing) _clock.Dispose();
        base.Dispose(disposing);
    }
}
