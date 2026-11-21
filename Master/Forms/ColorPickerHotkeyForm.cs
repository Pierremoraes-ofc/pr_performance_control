using System;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class ColorPickerHotkeyForm : Form
    {
        private Button? _activeCaptureButton = null;
        private Button _btnKey;
        private Button _btnSave;
        private Button _btnReset;
        private Button _btnClose;

        public ColorPickerHotkeyForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            bool isDark = Master.biblioteca.DayNight == 1;
            Color bg = isDark ? Color.FromArgb(32, 34, 40) : Color.FromArgb(240, 242, 245);
            Color fg = isDark ? Color.White : Color.Black;
            Color btnBg = isDark ? Color.FromArgb(48, 52, 60) : Color.FromArgb(220, 224, 230);

            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(380, 200);
            this.Text = "Atalho do Color Picker";
            this.BackColor = bg;
            this.ForeColor = fg;
            this.KeyPreview = true;

            var lblTitle = new Label
            {
                Location = new Point(16, 14),
                Size = new Size(348, 24),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Text = "Atalho de Captura de Cores",
                TextAlign = ContentAlignment.MiddleLeft
            };

            var lblTip = new Label
            {
                Location = new Point(16, 38),
                Size = new Size(348, 20),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                Text = "Clique no botão e pressione a combinação de teclas desejada:"
            };

            var lblKeyName = new Label
            {
                Location = new Point(16, 76),
                Size = new Size(150, 26),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Text = "Capturar Cor:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            string currentKey = JsonConfigService.Settings.HotkeyColorPicker;
            if (string.IsNullOrWhiteSpace(currentKey)) currentKey = "Ctrl + X";

            _btnKey = new Button
            {
                Location = new Point(170, 76),
                Size = new Size(194, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = btnBg,
                ForeColor = fg,
                Text = currentKey,
                Cursor = Cursors.Hand
            };
            _btnKey.FlatAppearance.BorderColor = Color.FromArgb(100, 100, 100);
            _btnKey.Click += (s, e) =>
            {
                _activeCaptureButton = _btnKey;
                _btnKey.Text = "Pressione as teclas...";
                _btnKey.BackColor = Color.FromArgb(0, 120, 215);
                _btnKey.ForeColor = Color.White;
            };

            _btnReset = new Button
            {
                Location = new Point(16, 146),
                Size = new Size(100, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Padrão",
                Cursor = Cursors.Hand
            };
            _btnReset.Click += (s, e) =>
            {
                _btnKey.Text = "Ctrl + X";
            };

            _btnSave = new Button
            {
                Location = new Point(164, 146),
                Size = new Size(100, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 180, 90),
                ForeColor = Color.White,
                Text = "Salvar",
                Cursor = Cursors.Hand
            };
            _btnSave.Click += (s, e) =>
            {
                if (_btnKey.Text != "Pressione as teclas..." && !string.IsNullOrWhiteSpace(_btnKey.Text))
                {
                    JsonConfigService.Settings.HotkeyColorPicker = _btnKey.Text;
                    JsonConfigService.SaveSettings();
                    ProfileManagerService.SaveCurrentToActiveProfile();
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            _btnClose = new Button
            {
                Location = new Point(272, 146),
                Size = new Size(92, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Cancelar",
                Cursor = Cursors.Hand
            };
            _btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblTip);
            this.Controls.Add(lblKeyName);
            this.Controls.Add(_btnKey);
            this.Controls.Add(_btnReset);
            this.Controls.Add(_btnSave);
            this.Controls.Add(_btnClose);

            this.KeyDown += ColorPickerHotkeyForm_KeyDown;

            this.ResumeLayout(false);
        }

        private void ColorPickerHotkeyForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (_activeCaptureButton == null) return;

            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey ||
                e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
            {
                return;
            }

            string combo = "";
            if (e.Control) combo += "Ctrl + ";
            if (e.Alt) combo += "Alt + ";
            if (e.Shift) combo += "Shift + ";

            combo += e.KeyCode.ToString();

            _activeCaptureButton.Text = combo;
            _activeCaptureButton.BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(48, 52, 60) : Color.FromArgb(220, 224, 230);
            _activeCaptureButton.ForeColor = Master.biblioteca.DayNight == 1 ? Color.White : Color.Black;
            _activeCaptureButton = null;

            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }
}