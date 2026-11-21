using System;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Forms
{
    public class RecorderHotkeysForm : Form
    {
        private Button? _activeCaptureButton = null;

        private Button _btnRecKey;
        private Button _btnPauseKey;
        private Button _btnStopKey;
        private Button _btnTopKey;

        private Button _btnSave;
        private Button _btnReset;
        private Button _btnClose;

        public RecorderHotkeysForm()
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
            this.ClientSize = new Size(380, 280);
            this.Text = "Configurar Teclas de Atalho";
            this.BackColor = bg;
            this.ForeColor = fg;
            this.KeyPreview = true;

            var lblTitle = new Label
            {
                Location = new Point(16, 14),
                Size = new Size(348, 24),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Text = "Teclas de Atalho do Gravador",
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

            // 1. Rec
            var lblRec = new Label { Location = new Point(16, 68), Size = new Size(160, 24), Text = "Iniciar Gravação:", TextAlign = ContentAlignment.MiddleLeft };
            _btnRecKey = CreateKeyButton(JsonConfigService.Settings.HotkeyRec, 180, 68, btnBg, fg);

            // 2. Pause
            var lblPause = new Label { Location = new Point(16, 102), Size = new Size(160, 24), Text = "Pausar / Retomar:", TextAlign = ContentAlignment.MiddleLeft };
            _btnPauseKey = CreateKeyButton(JsonConfigService.Settings.HotkeyPause, 180, 102, btnBg, fg);

            // 3. Stop
            var lblStop = new Label { Location = new Point(16, 136), Size = new Size(160, 24), Text = "Parar Gravação:", TextAlign = ContentAlignment.MiddleLeft };
            _btnStopKey = CreateKeyButton(JsonConfigService.Settings.HotkeyStop, 180, 136, btnBg, fg);

            // 4. Always on Top
            var lblTop = new Label { Location = new Point(16, 170), Size = new Size(160, 24), Text = "Always on Top:", TextAlign = ContentAlignment.MiddleLeft };
            _btnTopKey = CreateKeyButton(JsonConfigService.Settings.HotkeyAlwaysOnTop, 180, 170, btnBg, fg);

            // Bottom Buttons
            _btnReset = new Button
            {
                Location = new Point(16, 226),
                Size = new Size(110, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Padrões",
                Cursor = Cursors.Hand
            };
            _btnReset.Click += (s, e) =>
            {
                _btnRecKey.Text = "Alt + R";
                _btnPauseKey.Text = "Alt + P";
                _btnStopKey.Text = "Alt + S";
                _btnTopKey.Text = "Alt + T";
            };

            _btnSave = new Button
            {
                Location = new Point(164, 226),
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
                JsonConfigService.Settings.HotkeyRec = _btnRecKey.Text;
                JsonConfigService.Settings.HotkeyPause = _btnPauseKey.Text;
                JsonConfigService.Settings.HotkeyStop = _btnStopKey.Text;
                JsonConfigService.Settings.HotkeyAlwaysOnTop = _btnTopKey.Text;
                JsonConfigService.SaveSettings();
                MasterForm.FormMaster?.ReloadGlobalHotkeys();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            _btnClose = new Button
            {
                Location = new Point(272, 226),
                Size = new Size(92, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F),
                Text = "Cancelar",
                Cursor = Cursors.Hand
            };
            _btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblTip);
            this.Controls.Add(lblRec);
            this.Controls.Add(_btnRecKey);
            this.Controls.Add(lblPause);
            this.Controls.Add(_btnPauseKey);
            this.Controls.Add(lblStop);
            this.Controls.Add(_btnStopKey);
            this.Controls.Add(lblTop);
            this.Controls.Add(_btnTopKey);
            this.Controls.Add(_btnReset);
            this.Controls.Add(_btnSave);
            this.Controls.Add(_btnClose);

            this.KeyDown += RecorderHotkeysForm_KeyDown;

            this.ResumeLayout(false);
        }

        private Button CreateKeyButton(string initialText, int x, int y, Color bg, Color fg)
        {
            var btn = new Button
            {
                Location = new Point(x, y),
                Size = new Size(184, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = bg,
                ForeColor = fg,
                Text = initialText,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(100, 100, 100);
            btn.Click += (s, e) =>
            {
                _activeCaptureButton = btn;
                btn.Text = "Pressione as teclas...";
                btn.BackColor = Color.FromArgb(0, 120, 215);
                btn.ForeColor = Color.White;
            };
            return btn;
        }

        private void RecorderHotkeysForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (_activeCaptureButton == null) return;

            // Ignore standalone modifier presses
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
