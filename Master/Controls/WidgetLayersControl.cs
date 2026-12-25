using Master.Models;
using Master.Services;

namespace Master.Controls;

internal sealed class WidgetLayersControl : UserControl
{
    private readonly ListBox _list = new()
    {
        Dock = DockStyle.Fill, IntegralHeight = false, SelectionMode = SelectionMode.MultiExtended,
        ItemHeight = 28, DrawMode = DrawMode.OwnerDrawFixed, AccessibleName = "Camadas de widgets"
    };
    internal WidgetLayersControl()
    {
        var header = new Label
        {
            Text = "Arraste para ordenar. A primeira camada fica na frente.\nWidgets marcados como Topo ficam acima dos demais.",
            Dock = DockStyle.Top, Height = 48, Padding = new Padding(8, 4, 4, 0)
        };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(5, 3, 0, 0) };
        AddButton("↑ Frente", () => DesktopHudManager.MoveWidgetLayers(SelectedIds(), -1));
        AddButton("↓ Trás", () => DesktopHudManager.MoveWidgetLayers(SelectedIds(), 1));
        AddButton("Alternar Topo", () => DesktopHudManager.SetSelectedWidgetsTopMost(SelectedIds()));
        AddButton("Selecionar todos", () => SelectAll(true));
        AddButton("Limpar seleção", () => SelectAll(false));
        Controls.Add(_list);
        Controls.Add(header);
        Controls.Add(actions);

        _list.DrawItem += DrawLayer;
        _list.KeyDown += (_, e) =>
        {
            if (!e.Control || e.KeyCode != Keys.A) return;
            SelectAll(true);
            e.SuppressKeyPress = true;
        };
        WidgetLayerDrag.UseSource(_list, point =>
        {
            int i = _list.IndexFromPoint(point);
            if (i < 0) return [];
            return _list.GetSelected(i) ? SelectedIds() : [((HudWidgetConfig)_list.Items[i]).Id];
        });
        WidgetLayerDrag.UseTarget(_list, point =>
        {
            int i = _list.IndexFromPoint(point);
            if (i < 0) return null;
            var bounds = _list.GetItemRectangle(i);
            return (((HudWidgetConfig)_list.Items[i]).Id, point.Y >= bounds.Y + bounds.Height / 2);
        });

        DesktopHudManager.WidgetLayersChanged += Reload;
        DesktopHudManager.WidgetSelectionChanged += UpdateSelection;

        void AddButton(string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(76, 27) };
            button.Click += (_, _) => action();
            actions.Controls.Add(button);
        }
    }

    internal void Reload()
    {
        _list.BeginUpdate();
        try
        {
            int top = _list.TopIndex;
            var selected = SelectedIds().ToHashSet();
            _list.Items.Clear();
            _list.Items.AddRange(DesktopHudManager.GetWidgetLayers().Cast<object>().ToArray());
            MatchSelection(id => selected.Contains(id) || DesktopHudManager.IsWidgetSelected(id));
            if (_list.Items.Count > 0) _list.TopIndex = Math.Min(top, _list.Items.Count - 1);
        }
        finally
        {
            _list.EndUpdate();
        }
    }

    internal void ApplyTheme()
    {
        PanelTheme.Apply(this);
        _list.BackColor = PanelTheme.Input;
        _list.ForeColor = PanelTheme.Text;
        _list.Invalidate();
    }

    private string[] SelectedIds() => _list.SelectedItems.Cast<HudWidgetConfig>().Select(widget => widget.Id).ToArray();

    private void SelectAll(bool selected)
    {
        for (int i = 0; i < _list.Items.Count; i++) _list.SetSelected(i, selected);
    }

    private void UpdateSelection()
    {
        if (Visible) MatchSelection(DesktopHudManager.IsWidgetSelected);
    }

    private void MatchSelection(Func<string, bool> isSelected)
    {
        for (int i = 0; i < _list.Items.Count; i++)
            _list.SetSelected(i, isSelected(((HudWidgetConfig)_list.Items[i]).Id));
    }

    private void DrawLayer(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var widget = (HudWidgetConfig)_list.Items[e.Index];
        bool selected = (e.State & DrawItemState.Selected) != 0;
        var background = selected ? PanelTheme.Accent : PanelTheme.Input;
        using var brush = new SolidBrush(background);
        e.Graphics.FillRectangle(brush, e.Bounds);
        var bounds = e.Bounds;
        bounds.Inflate(-8, 0);
        string state = widget.IsEnabled ? (widget.IsTopMost ? " · Topo" : "") : " · Oculto";
        TextRenderer.DrawText(e.Graphics, $"{widget.Title}  ·  {widget.Category}{state}", _list.Font, bounds,
            PanelTheme.On(background), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        e.DrawFocusRectangle();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DesktopHudManager.WidgetLayersChanged -= Reload;
            DesktopHudManager.WidgetSelectionChanged -= UpdateSelection;
        }
        base.Dispose(disposing);
    }
}
