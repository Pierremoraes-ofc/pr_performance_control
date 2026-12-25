using Master.Models;
using Master.Services;

namespace Master.Forms;

public partial class DesktopHudWidgetForm
{
    private Form? _noteEditor;
    private bool IsEditableNote => !_isInteractiveOverlay &&
        _config.GraphStyle == HudGraphStyle.NotesCheatSheet && _config.NotesDisplayMode is 1 or 2;

    private void OpenNoteEditor()
    {
        if (_noteEditor is { IsDisposed: false })
        {
            _noteEditor.Activate();
            return;
        }

        var workingArea = Screen.FromControl(this).WorkingArea;
        int width = Math.Min(workingArea.Width, Math.Max(Width, 260));
        int height = Math.Min(workingArea.Height, Math.Max(Height, 142));
        var font = new Font(string.IsNullOrWhiteSpace(_config.TextFontFamily) ? "Consolas" : _config.TextFontFamily,
            Math.Clamp(_config.TextFontSize, 7, 72), _config.TextFontStyleBold ? FontStyle.Bold : FontStyle.Regular);
        Color background = _config.GetBackgroundColor();
        Color foreground = _config.NotesDisplayMode == 2 ? _config.GetNotesRightColor() : _config.GetNotesLeftColor();
        var editor = new Form
        {
            Text = _config.Title,
            FormBorderStyle = IsTerminalNote ? FormBorderStyle.None : FormBorderStyle.FixedToolWindow,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(Math.Clamp(Left, workingArea.Left, workingArea.Right - width),
                Math.Clamp(Top, workingArea.Top, workingArea.Bottom - height), width, height),
            Padding = IsTerminalNote ? new Padding(8) : Padding.Empty,
            Font = font,
            BackColor = background,
            ForeColor = foreground
        };
        var text = new TextBox
        {
            Text = _config.NotesRawText,
            Multiline = true,
            ScrollBars = IsTerminalNote ? ScrollBars.None : ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            AcceptsReturn = true,
            BorderStyle = BorderStyle.None,
            BackColor = background,
            ForeColor = foreground,
            AccessibleName = "Conteúdo da nota"
        };
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var save = new Button { Text = "Salvar", AutoSize = true, FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "Cancelar", AutoSize = true, FlatStyle = FlatStyle.Flat };
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        editor.Controls.Add(text);
        editor.Controls.Add(actions);

        var settings = JsonConfigService.Settings;
        string id = _config.Id;
        save.Click += (_, _) =>
        {
            var saved = ReferenceEquals(settings, JsonConfigService.Settings)
                ? settings.HudWidgets.FirstOrDefault(widget => widget.Id == id) : null;
            if (saved != null && IsEditableNote)
            {
                saved.NotesRawText = text.Text;
                _config.NotesRawText = text.Text;
                _terminalScroll = 0;
                JsonConfigService.SaveSettings();
                ProfileManagerService.SaveCurrentToActiveProfile();
                RenderToScreen();
            }
            editor.Close();
        };
        cancel.Click += (_, _) => editor.Close();
        text.KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode is Keys.S or Keys.Enter) save.PerformClick();
            else if (e.KeyCode == Keys.Escape) cancel.PerformClick();
            else return;
            e.SuppressKeyPress = true;
        };
        editor.Disposed += (_, _) =>
        {
            font.Dispose();
            _noteEditor = null;
        };
        _noteEditor = editor;
        editor.Show(this);
        text.Focus();
        text.SelectionStart = text.TextLength;
    }
}
