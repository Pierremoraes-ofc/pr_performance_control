using System.IO;
using System.Text.Json;
using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarEditor
{
    private static ShortcutBarItem? EditLink(IWin32Window owner, ShortcutBarItem current)
    {
        using var dialog = Child("Atalho do menu", 574, 219);
        var name = new TextBox { Text = current.Name, MaxLength = 70 };
        var target = new TextBox { Text = current.Target, MaxLength = 2048 };
        Field(dialog, "Nome", name, 12, 12, 543);
        Field(dialog, "Destino", target, 12, 66, 543);
        Button(dialog, "Aplicativos instalados", 12, 124, 159, () =>
        {
            if (PickApp(dialog) is { } app) { name.Text = app.Name; target.Text = app.Target; }
        });
        Button(dialog, "Arquivo…", 180, 124, 108, () =>
        {
            using var picker = new OpenFileDialog { Filter = "Programas e atalhos|*.exe;*.lnk;*.url;*.appref-ms",
                CheckFileExists = true, DereferenceLinks = false };
            if (picker.ShowDialog(dialog) != DialogResult.OK) return;
            target.Text = picker.FileName;
            if (name.TextLength == 0) name.Text = Path.GetFileNameWithoutExtension(picker.FileName);
        });
        Button(dialog, "Pasta…", 297, 124, 100, () =>
        {
            using var picker = new FolderBrowserDialog { ShowNewFolderButton = false };
            if (picker.ShowDialog(dialog) != DialogResult.OK) return;
            target.Text = picker.SelectedPath;
            if (name.TextLength == 0) name.Text = new DirectoryInfo(picker.SelectedPath).Name;
        });
        ShortcutBarItem? link = null;
        Footer(dialog, () =>
        {
            string address = target.Text.Trim().Trim('"');
            if (!AuxiliaryTaskbarApps.IsLaunchable(address))
            {
                MessageBox.Show(dialog, "Informe um destino válido.", "Atalho");
                return;
            }
            string fallback = ShortcutTargets.IsWebAddress(address) ? new Uri(address).Host : Path.GetFileNameWithoutExtension(address);
            link = new ShortcutBarItem { Name = string.IsNullOrWhiteSpace(name.Text) ? fallback : name.Text.Trim(), Target = address };
            dialog.DialogResult = DialogResult.OK;
        });
        PanelTheme.Apply(dialog);
        return dialog.ShowDialog(owner) == DialogResult.OK ? link : null;
    }

    private static ShortcutBarItem? PickApp(Form owner)
    {
        IReadOnlyList<ShortcutBarItem> apps;
        try { apps = WindowsInstalledApps.List(); }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        { MessageBox.Show(owner, "O Windows não retornou os aplicativos.", "Aplicativos"); return null; }
        using var picker = Child("Aplicativos instalados", 426, 420);
        var query = new TextBox { Bounds = new Rectangle(12, 12, 402, 26), PlaceholderText = "Buscar aplicativo" };
        var list = new ListBox { Bounds = new Rectangle(12, 45, 402, 322), IntegralHeight = false };
        picker.Controls.AddRange([query, list]);
        Footer(picker, () => { if (list.SelectedIndex >= 0) picker.DialogResult = DialogResult.OK; }, "Selecionar");
        query.TextChanged += (_, _) => Filter();
        list.DoubleClick += (_, _) => { if (list.SelectedIndex >= 0) picker.DialogResult = DialogResult.OK; };
        PanelTheme.Apply(picker);
        StyleList(list);
        Filter();
        return picker.ShowDialog(owner) == DialogResult.OK ? list.SelectedItem as ShortcutBarItem : null;

        void Filter() => RefreshList(list, apps.Where(app => app.Name.Contains(query.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)), 0);
    }

    private static bool ChooseIcon(IWin32Window owner, AuxiliaryTaskbarItem item)
    {
        using var picker = new OpenFileDialog { Filter = "Imagens|*.png;*.ico;*.jpg;*.jpeg;*.bmp", CheckFileExists = true };
        if (picker.ShowDialog(owner) != DialogResult.OK) return false;
        try
        {
            item.IconPng = ShortcutTargets.ImportImage(picker.FileName);
            item.BuiltInIcon = null;
            return true;
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex) || ex is System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show(owner, ex.Message, "Ícone", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private static void RefreshList<T>(ListBox list, IEnumerable<T> entries, int selected)
    {
        list.Items.Clear();
        list.Items.AddRange(entries.Cast<object>().ToArray());
        if (list.Items.Count > 0) list.SelectedIndex = Math.Clamp(selected, 0, list.Items.Count - 1);
    }

    private static void UpdateList<T>(ListBox control, List<T> items, int move)
    {
        int index = control.SelectedIndex;
        if (index < 0) return;
        if (move == -2) items.RemoveAt(index);
        else
        {
            int next = Math.Clamp(index + move, 0, items.Count - 1);
            (items[index], items[next]) = (items[next], items[index]);
            index = next;
        }
        RefreshList(control, items, index);
    }

    private static T Clone<T>(T config) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(config))!;
    private static Form Child(string title, int width, int height) => new()
    {
        Text = title, ClientSize = new Size(width, height), StartPosition = FormStartPosition.CenterParent,
        ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false
    };

    private static Button Footer(Form child, Action save, string text = "Aplicar")
    {
        int y = child.ClientSize.Height - 43;
        var apply = Button(child, text, child.ClientSize.Width - 137, y, 123, save);
        apply.Tag = "theme-primary";
        child.AcceptButton = apply;
        child.CancelButton = Button(child, "Cancelar", 12, y, 105, () => child.DialogResult = DialogResult.Cancel);
        return apply;
    }

    private static void StyleList(ListBox list) { list.BackColor = PanelTheme.Input; list.ForeColor = PanelTheme.On(PanelTheme.Input); }

    private static void Field(Control page, string label, Control field, int x, int y, int width)
    {
        page.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(x, y) });
        field.SetBounds(x, y + 22, width, 26);
        field.AccessibleName = label;
        page.Controls.Add(field);
    }

    private static ComboBox Drop<T>(Control page, string label, int x, int y, IEnumerable<Choice<T>> entries,
        T selected, Action<T> change, int width = 273)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        var values = entries.ToList();
        combo.Items.AddRange(values.Cast<object>().ToArray());
        if (values.Count > 0) combo.SelectedIndex = Math.Max(0, values.FindIndex(option => EqualityComparer<T>.Default.Equals(option.Value, selected)));
        combo.SelectedIndexChanged += (_, _) => { if (combo.SelectedItem is Choice<T> value) change(value.Value); };
        Field(page, label, combo, x, y, width);
        return combo;
    }

    private static void Number(Control page, string label, int x, int y, int min, int max, int initial, Action<int> change)
    {
        var input = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Clamp(initial, min, max) };
        input.ValueChanged += (_, _) => change((int)input.Value);
        Field(page, label, input, x, y, 140);
    }

    private static void Check(Control page, string text, int x, int y, bool selected, Action<bool> change, int width = 400)
    {
        var check = new ThemedCheckBox { Text = text, AutoSize = false, Bounds = new Rectangle(x, y, width, 24), Checked = selected };
        check.CheckedChanged += (_, _) => change(check.Checked);
        page.Controls.Add(check);
    }

    private static Button Button(Control page, string text, int x, int y, int width, Action? run = null)
    {
        var button = new Button { Text = text, Bounds = new Rectangle(x, y, width, 28), FlatStyle = FlatStyle.Flat };
        if (run != null) button.Click += (_, _) => run();
        page.Controls.Add(button);
        return button;
    }

    private static void ColorButton(Control page, string name, int x, int y, int width, string? hex, Action<string> change)
    {
        Color color;
        try { color = string.IsNullOrEmpty(hex) ? PanelTheme.Button : ColorTranslator.FromHtml(hex); }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { color = PanelTheme.Form; }
        var swatch = Button(page, name, x, y, width, () => { });
        swatch.Tag = "theme-fixed";
        Paint();
        swatch.Click += (_, _) =>
        {
            using var picker = new ColorDialog { Color = color, FullOpen = true };
            if (picker.ShowDialog(page) != DialogResult.OK) return;
            color = picker.Color;
            change($"#{color.R:X2}{color.G:X2}{color.B:X2}");
            Paint();
        };
        void Paint() { swatch.BackColor = color; swatch.ForeColor = PanelTheme.On(color); }
    }
}
