using Master.Services;

namespace Master.Controls;

internal static class WidgetLayerDrag
{
    private const string Format = "PRPerformance.WidgetLayers";

    internal static void UseSource(Control control, Func<Point, string[]> getIds)
    {
        Point start = Point.Empty;
        string[] ids = [];
        control.MouseDown += (_, e) =>
        {
            start = e.Location;
            ids = e.Button == MouseButtons.Left ? getIds(e.Location) : [];
            if (ids.Length > 0) DesktopHudManager.HighlightWidgetLayers(ids);
        };
        control.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ReleaseHighlight();
        };
        control.MouseCaptureChanged += (_, _) =>
        {
            if (!control.Capture && ids.Length > 0) ReleaseHighlight();
        };
        control.MouseMove += (_, e) =>
        {
            if (ids.Length == 0 || e.Button != MouseButtons.Left) return;
            var size = SystemInformation.DragSize;
            var deadZone = new Rectangle(start.X - size.Width / 2, start.Y - size.Height / 2, size.Width, size.Height);
            if (deadZone.Contains(e.Location)) return;

            var data = new DataObject(Format, string.Join("\n", ids));
            ids = [];
            try { control.DoDragDrop(data, DragDropEffects.Move); }
            finally { ReleaseHighlight(); }
        };

        void ReleaseHighlight()
        {
            ids = [];
            DesktopHudManager.HighlightWidgetLayers([]);
        }
    }

    internal static void UseTarget(Control control, Func<Point, (string Id, bool After)?> findTarget)
    {
        control.AllowDrop = true;
        control.DragEnter += Offer;
        control.DragOver += Offer;
        control.DragDrop += (_, e) =>
        {
            if (Resolve(e) is { } drop) DesktopHudManager.PlaceWidgetLayers(drop.Ids, drop.Id, drop.After);
        };

        void Offer(object? sender, DragEventArgs e) => e.Effect = Resolve(e) != null
            ? DragDropEffects.Move : DragDropEffects.None;

        (string[] Ids, string Id, bool After)? Resolve(DragEventArgs e)
        {
            if (e.Data?.GetData(Format, false) is not string data ||
                findTarget(control.PointToClient(new Point(e.X, e.Y))) is not { } target)
                return null;
            string[] ids = data.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            return DesktopHudManager.CanPlaceWidgetLayers(ids, target.Id) ? (ids, target.Id, target.After) : null;
        }
    }
}
