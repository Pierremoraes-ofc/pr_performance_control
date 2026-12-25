using System.Drawing.Drawing2D;
using BrainerStorm.codes;
using Master.Models;

namespace Master.Forms;

public partial class DesktopHudWidgetForm
{
    private bool IsDecorativePanel => _config.GraphStyle == HudGraphStyle.DecorativePanel;
    private bool HasShapedSurface => !UsesTransparentDesign && (_config.HasRoundedCorners || HasCustomPanelShape);
    private bool HasCustomPanelShape => IsDecorativePanel && (_config.PanelShape != HudPanelShape.Rectangle || _config.PanelShapeRotation != 0);

    private GraphicsPath CreateSurfacePath(RectangleF bounds, float cornerInset = 0)
    {
        if (HasCustomPanelShape)
            return CreatePanelShape(bounds, _config.PanelShape, _config.PanelShapeRotation, _config.PanelTaperPercent);
        var (tl, tr, br, bl) = _config.GetCornerRadii();
        return CreateRoundedRectanglePath(bounds, Math.Max(0, tl - cornerInset), Math.Max(0, tr - cornerInset),
            Math.Max(0, br - cornerInset), Math.Max(0, bl - cornerInset));
    }

    internal static GraphicsPath CreatePanelShape(RectangleF bounds, HudPanelShape shape, int rotation, int taper)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0) return path;
        switch (shape)
        {
            case HudPanelShape.Ellipse:
                path.AddEllipse(bounds);
                break;
            case HudPanelShape.Square:
                float side = Math.Min(bounds.Width, bounds.Height);
                path.AddRectangle(new RectangleF(bounds.X + (bounds.Width - side) / 2, bounds.Y + (bounds.Height - side) / 2, side, side));
                break;
            default:
                float slope = Math.Clamp(taper, 0, 48) / 100f;
                PointF[] points = shape switch
                {
                    HudPanelShape.Triangle => [new(.5f, 0), new(1, 1), new(0, 1)],
                    HudPanelShape.Trapezoid => [new(slope, 0), new(1 - slope, 0), new(1, 1), new(0, 1)],
                    HudPanelShape.Diamond => [new(.5f, 0), new(1, .5f), new(.5f, 1), new(0, .5f)],
                    _ => [new(0, 0), new(1, 0), new(1, 1), new(0, 1)]
                };
                path.AddPolygon(points.Select(point => new PointF(bounds.X + point.X * bounds.Width,
                    bounds.Y + point.Y * bounds.Height)).ToArray());
                break;
        }

        if (rotation % 360 != 0)
        {
            var center = new PointF(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
            using var transform = new Matrix();
            transform.RotateAt(rotation % 360, center);
            var rotated = path.GetBounds(transform);
            float scale = Math.Min(1f, Math.Min(bounds.Width / rotated.Width, bounds.Height / rotated.Height));
            transform.Translate(-rotated.X - rotated.Width / 2, -rotated.Y - rotated.Height / 2, MatrixOrder.Append);
            transform.Scale(scale, scale, MatrixOrder.Append);
            transform.Translate(center.X, center.Y, MatrixOrder.Append);
            path.Transform(transform);
        }
        return path;
    }

    private LinearGradientBrush CreateSurfaceGradient(RectangleF bounds, Color start, Color end, int alphaStart, int alphaEnd)
    {
        if (!IsDecorativePanel) return new LinearGradientBrush(bounds, start, end, LinearGradientMode.Vertical);
        var colors = new Color[_config.GradientColorCount];
        for (int i = 0; i < colors.Length; i++)
        {
            int alpha = alphaStart + (alphaEnd - alphaStart) * i / (colors.Length - 1);
            colors[i] = ChartColor(Color.FromArgb(alpha, _config.GetPanelColor(i)));
        }
        return GradientPanel.CreateGradient(bounds, colors, Math.Clamp(_config.PanelGradientAngle, 0, 359));
    }

    private void RenderAnalogClock(Graphics g, int width, int height, DateTime time)
    {
        bool showTitle = _config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title);
        int top = showTitle && height >= 75 ? 21 : 0;
        float radius = Math.Min(width, height - top) / 2f - 5f;
        if (radius <= 4f) return;
        var center = new PointF(width / 2f, top + (height - top) / 2f);
        var dial = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        using var face = new Pen(ChartColor(HudColorRole.ClockFace, Color.Gainsboro), Math.Max(1f, radius / 42f));
        using var marks = new Pen(ChartColor(HudColorRole.ClockMarks, Color.Gainsboro));
        using var numbers = new SolidBrush(TextColor(HudColorRole.ClockMarks, Color.Gainsboro));
        using var font = new Font("Segoe UI", Math.Max(6f, radius * .17f), FontStyle.Regular, GraphicsUnit.Pixel);
        using var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawEllipse(face, dial);
        if (top != 0)
        {
            using var title = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
            g.DrawString(_config.Title, SystemFonts.MessageBoxFont!, title, new RectangleF(4, 1, width - 8, top), centered);
        }

        for (int minute = 0; minute < 60; minute++)
        {
            bool hour = minute % 5 == 0;
            if (!hour && !_config.ClockShowMinuteMarks) continue;
            marks.Width = hour ? Math.Max(1.4f, radius / 42f) : 1f;
            g.DrawLine(marks, Project(minute / 60d, hour ? .86f : .92f), Project(minute / 60d, .97f));
            if (hour && _config.ClockShowNumbers && radius >= 22f)
                g.DrawString(minute == 0 ? "12" : (minute / 5).ToString(), font, numbers, Project(minute / 60d, .72f), centered);
        }

        double seconds = time.Second;
        double minutes = time.Minute + seconds / 60d;
        double hours = (time.Hour % 12) + minutes / 60d;
        Hand(hours / 12d, .49f, .055f, HudColorRole.ClockHoursHand, Color.WhiteSmoke);
        Hand(minutes / 60d, .72f, .039f, HudColorRole.ClockMinutesHand, Color.WhiteSmoke);
        if (_config.DateTimeShowSeconds)
            Hand(seconds / 60d, .82f, .021f, HudColorRole.ClockSecondsHand, Color.OrangeRed);
        float pin = Math.Max(2f, radius * .055f);
        using var hub = new SolidBrush(ChartColor(HudColorRole.ClockFace, Color.Gainsboro));
        g.FillEllipse(hub, center.X - pin, center.Y - pin, pin * 2f, pin * 2f);

        PointF Project(double fraction, float length)
        {
            double angle = fraction * Math.Tau;
            return new PointF(center.X + (float)Math.Sin(angle) * radius * length, center.Y - (float)Math.Cos(angle) * radius * length);
        }

        void Hand(double fraction, float length, float thickness, HudColorRole role, Color fallback)
        {
            using var pen = new Pen(ChartColor(role, fallback), Math.Max(1f, radius * thickness))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(pen, Project(fraction, -.10f), Project(fraction, length));
        }
    }
}
