using Master.Models;

namespace Master.Services;

public static partial class DesktopHudManager
{
    internal static event Action? WidgetLayersChanged;
    internal static event Action? WidgetSelectionChanged;

    internal static IReadOnlyList<HudWidgetConfig> GetWidgetLayers() =>
        JsonConfigService.Settings.HudWidgets.OrderByDescending(widget => widget.IsTopMost).ToArray();

    internal static void ApplyWidgetLayers()
    {
        var ordered = GetWidgetLayers();
        var visible = _openForms.Where(form => !form.IsDisposed && form.Visible && form.IsHandleCreated)
            .ToDictionary(form => form.Config.Id);
        foreach (var widget in ordered.Where(widget => !widget.IsTopMost)
            .Concat(ordered.Where(widget => widget.IsTopMost).Reverse()))
        {
            if (visible.TryGetValue(widget.Id, out var form)) form.PositionInWidgetLayer();
        }
    }

    private static readonly HashSet<string> HighlightedLayerIds = new();

    internal static bool IsWidgetHighlighted(string id) => IsWidgetSelected(id) || HighlightedLayerIds.Contains(id);

    internal static void HighlightWidgetLayers(IEnumerable<string> ids)
    {
        var changed = HighlightedLayerIds.ToHashSet();
        HighlightedLayerIds.Clear();
        HighlightedLayerIds.UnionWith(ids);
        changed.SymmetricExceptWith(HighlightedLayerIds);
        foreach (var form in _openForms)
            if (changed.Contains(form.Config.Id)) form.Invalidate();
    }

    internal static void SetSelectedWidgetsTopMost(IEnumerable<string> ids)
    {
        var selected = ids.ToHashSet();
        var ordered = GetWidgetLayers();
        var widgets = ordered.Where(widget => selected.Contains(widget.Id)).ToArray();
        if (widgets.Length == 0) return;
        bool topMost = widgets.Any(widget => !widget.IsTopMost);
        foreach (var widget in widgets)
        {
            widget.IsTopMost = topMost;
            UpdateWidgetTopMost(widget.Id, topMost);
        }
        SaveWidgetLayers(GetWidgetLayers().ToList());
    }

    internal static void MoveWidgetLayers(IEnumerable<string> ids, int direction)
    {
        if (direction is not (-1 or 1)) return;
        var selected = ids.ToHashSet();
        var ordered = GetWidgetLayers().ToList();
        bool changed = false;
        int start = direction < 0 ? 1 : ordered.Count - 2;
        for (int i = start; i >= 0 && i < ordered.Count; i -= direction)
        {
            int neighbor = i + direction;
            if (ordered[i].IsTopMost != ordered[neighbor].IsTopMost ||
                !selected.Contains(ordered[i].Id) || selected.Contains(ordered[neighbor].Id)) continue;
            (ordered[i], ordered[neighbor]) = (ordered[neighbor], ordered[i]);
            changed = true;
        }
        if (changed) SaveWidgetLayers(ordered);
    }

    internal static bool CanPlaceWidgetLayers(IEnumerable<string> ids, string targetId)
    {
        var ordered = GetWidgetLayers();
        var selected = ids.ToHashSet();
        var target = ordered.FirstOrDefault(widget => widget.Id == targetId);
        return target != null && !selected.Contains(target.Id) &&
            ordered.Any(widget => selected.Contains(widget.Id)) &&
            ordered.Where(widget => selected.Contains(widget.Id)).All(widget => widget.IsTopMost == target.IsTopMost);
    }

    internal static void PlaceWidgetLayers(IEnumerable<string> ids, string targetId, bool after)
    {
        var selected = ids.ToHashSet();
        if (!CanPlaceWidgetLayers(selected, targetId)) return;
        var ordered = GetWidgetLayers().ToList();
        var moving = ordered.Where(widget => selected.Contains(widget.Id)).ToList();
        ordered.RemoveAll(widget => selected.Contains(widget.Id));
        int index = ordered.FindIndex(widget => widget.Id == targetId);
        ordered.InsertRange(index + (after ? 1 : 0), moving);
        SaveWidgetLayers(ordered);
    }

    private static void SaveWidgetLayers(List<HudWidgetConfig> ordered)
    {
        var widgets = JsonConfigService.Settings.HudWidgets;
        widgets.Clear();
        widgets.AddRange(ordered);
        JsonConfigService.SaveSettings();
        ProfileManagerService.SaveCurrentToActiveProfile();
        ApplyWidgetLayers();
        WidgetLayersChanged?.Invoke();
    }
}
