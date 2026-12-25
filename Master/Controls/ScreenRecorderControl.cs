using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Forms;
using Master.Services;
using Path = System.IO.Path;
using File = System.IO.File;

namespace Master.Controls
{
    public partial class ScreenRecorderControl : UserControl
    {
        // Top Header
        private IconPictureBox _picHeaderIcon;
        private Label _lblHeaderTitle;

        // Top Buttons
        private IconButton _btnRec;
        private IconButton _btnAlwaysOnTop;
        private IconButton _btnPreviewToggle;
        private IconButton _btnHotkeys;

        // General Options Group
        private GroupBox _grpGeneral;
        private Label _lblFolder;
        private TextBox _txtFolder;
        private IconButton _btnBrowseFolder;
        private Label _lblFileName;
        private TextBox _txtFileName;
        private Label _lblExtAvi;

        // Audio Options Group
        private GroupBox _grpAudio;
        private CheckBox _chkAudioLoopback;
        private Label _lblAudioMic;
        private ComboBox _cmbAudioMic;
        private IconButton _btnRefreshAudio;
        private CheckBox _chkSeparateAudio;
        private Button _btnAudioTracks;
        private IconButton _btnVolumeMixer;
        private IconButton _btnAudioDevices;

        // Video Options Group
        private GroupBox _grpVideo;
        private Label _lblCaptureSource;
        private ComboBox _cmbCaptureSource;
        private Label _lblTargetWindow;
        private ComboBox _cmbTargetWindow;
        private IconButton _btnRefreshWindows;

        private Label _lblResolution;
        private ComboBox _cmbResolution;
        private Label _lblQuality;
        private ComboBox _cmbQuality;

        private Label _lblLocation;
        private NumericUpDown _numX;
        private NumericUpDown _numY;
        private Label _lblSize;
        private NumericUpDown _numWidth;
        private NumericUpDown _numHeight;
        private CheckBox _chkHideTaskbar;

        private CheckBox _chkCaptureCursor;
        private CheckBox _chkShowHud;
        private CheckBox _chkMouseRadar;
        private CheckBox _chkMuteNotifications;
        private Label _lblVideoHint;

        // Preview Timer
        private System.Windows.Forms.Timer _previewTimer;

        // Backend State
        private Recorder? _recorder;
        private AreaForm? _areaForm;
        private StopForm? _stopForm;
        private bool _isRecording = false;
        private bool _isAlwaysOnTop = false;
        private IntPtr _selectedWindowHandle = IntPtr.Zero;

        #region Win32 P/Invoke
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }

        public class SourceItem
        {
            public string Name { get; set; } = "";
            public SourceKind Kind { get; set; }
            public Screen? ScreenRef { get; set; }

            public override string ToString() => Name;
        }

        public enum SourceKind
        {
            Screen,
            Everything,
            SpecificWindow,
            CustomArea
        }

        public class WindowItem
        {
            public IntPtr Handle { get; set; }
            public string ProcessName { get; set; } = "";
            public string Title { get; set; } = "";
            public Rectangle Bounds { get; set; }

            public override string ToString()
            {
                if (!string.IsNullOrWhiteSpace(Title) && !Title.Equals(ProcessName, StringComparison.OrdinalIgnoreCase))
                {
                    return $"{Title} ({ProcessName}.exe)";
                }
                return $"{ProcessName} ({Bounds.Width}x{Bounds.Height})";
            }
        }
        #endregion

        public ScreenRecorderControl()
        {
            InitializeComponents();
            RefreshCaptureSources();
            RefreshAudioDevices();
            SetupPreview();
            ApplySettings();
        }

        private void InitializeComponents()
        {
            this.SuspendLayout();
            this.Size = new Size(520, 394);

            // 1. Header
            _picHeaderIcon = new IconPictureBox
            {
                Location = new Point(8, 12),
                Size = new Size(20, 20),
                IconChar = IconChar.DotCircle,
                IconSize = 18,
                IconColor = Color.FromArgb(0, 200, 255),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage
            };

            _lblHeaderTitle = new Label
            {
                Location = new Point(32, 12),
                Size = new Size(240, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "Gravador de Tela & Jogos",
                TextAlign = ContentAlignment.MiddleLeft
            };

            // 2. Top Action Buttons (alinhados e distribuídos em 504px de X=8 a X=512)
            _btnRec = new IconButton
            {
                Location = new Point(8, 40),
                Size = new Size(114, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                IconChar = IconChar.Circle,
                IconSize = 13,
                IconColor = Color.Red,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = $"● REC ({JsonConfigService.Settings.HotkeyRec})"
            };
            _btnRec.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnRec.Click += (s, e) => ToggleRecording();

            _btnAlwaysOnTop = new IconButton
            {
                Location = new Point(128, 40),
                Size = new Size(138, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                IconChar = IconChar.Thumbtack,
                IconSize = 12,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = $"Fixar Topo ({JsonConfigService.Settings.HotkeyAlwaysOnTop})"
            };
            _btnAlwaysOnTop.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnAlwaysOnTop.Click += (s, e) => ToggleAlwaysOnTop();

            _btnPreviewToggle = new IconButton
            {
                Location = new Point(272, 40),
                Size = new Size(114, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                IconChar = IconChar.Eye,
                IconSize = 13,
                IconColor = Color.FromArgb(0, 200, 255),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Preview"
            };
            _btnPreviewToggle.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnPreviewToggle.Click += (s, e) => TogglePreview();

            _btnHotkeys = new IconButton
            {
                Location = new Point(392, 40),
                Size = new Size(120, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                IconChar = IconChar.Keyboard,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Atalhos"
            };
            _btnHotkeys.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnHotkeys.Click += (s, e) => OpenHotkeysDialog();

            // 3. Group General Options
            _grpGeneral = new GroupBox
            {
                Location = new Point(8, 74),
                Size = new Size(504, 62),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Text = "Opções Gerais"
            };

            _lblFolder = new Label
            {
                Location = new Point(8, 14),
                Size = new Size(45, 18),
                Text = "Pasta:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtFolder = new TextBox
            {
                Location = new Point(54, 13),
                Size = new Size(414, 20),
                Font = new Font("Segoe UI", 8F),
                Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            };

            _btnBrowseFolder = new IconButton
            {
                Location = new Point(472, 12),
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.FolderOpen,
                IconSize = 13,
                IconColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnBrowseFolder.FlatAppearance.BorderSize = 0;
            _btnBrowseFolder.Click += (s, e) => BrowseFolder();

            _lblFileName = new Label
            {
                Location = new Point(8, 36),
                Size = new Size(82, 18),
                Text = "Nome Arquivo:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtFileName = new TextBox
            {
                Location = new Point(92, 35),
                Size = new Size(376, 20),
                Font = new Font("Segoe UI", 8F),
                Text = "PR Video " + DateTime.Now.ToString("yyyyMMdd_HHmmss")
            };

            _lblExtAvi = new Label
            {
                Location = new Point(472, 35),
                Size = new Size(26, 18),
                Text = ".avi",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _grpGeneral.Controls.Add(_lblFolder);
            _grpGeneral.Controls.Add(_txtFolder);
            _grpGeneral.Controls.Add(_btnBrowseFolder);
            _grpGeneral.Controls.Add(_lblFileName);
            _grpGeneral.Controls.Add(_txtFileName);
            _grpGeneral.Controls.Add(_lblExtAvi);

            // 4. Group Audio Options
            _grpAudio = new GroupBox
            {
                Location = new Point(8, 142),
                Size = new Size(504, 92),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Text = "Opções de Áudio (Mixagem Som Jogo/PC + Microfone)"
            };

            _chkAudioLoopback = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(8, 15),
                Size = new Size(215, 20),
                Font = new Font("Segoe UI", 7.8F, FontStyle.Bold),
                Text = "Som PC / Jogo (Loopback)",
                Checked = true,
                Cursor = Cursors.Hand
            };

            _btnVolumeMixer = new IconButton
            {
                Location = new Point(222, 13),
                Size = new Size(128, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.Sliders,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Text = "Mixer Volume",
                Cursor = Cursors.Hand
            };
            _btnVolumeMixer.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnVolumeMixer.Click += (s, e) =>
            {
                try
                {
                    var cplPath = Path.Combine(Environment.SystemDirectory, "sndvol.exe");
                    Process.Start(new ProcessStartInfo(cplPath) { UseShellExecute = true });
                }
                catch { }
            };

            _btnAudioDevices = new IconButton
            {
                Location = new Point(356, 13),
                Size = new Size(140, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.VolumeHigh,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Text = "Disp. de Áudio",
                Cursor = Cursors.Hand
            };
            _btnAudioDevices.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnAudioDevices.Click += (s, e) =>
            {
                try
                {
                    var cplPath = Path.Combine(Environment.SystemDirectory, "control.exe");
                    Process.Start(new ProcessStartInfo(cplPath, "/name Microsoft.Sound") { UseShellExecute = true });
                }
                catch { }
            };

            _lblAudioMic = new Label
            {
                Location = new Point(8, 41),
                Size = new Size(62, 18),
                Text = "Microfone:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbAudioMic = new ComboBox
            {
                Location = new Point(72, 40),
                Size = new Size(394, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F)
            };

            _btnRefreshAudio = new IconButton
            {
                Location = new Point(472, 39),
                Size = new Size(24, 23),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Rotate,
                IconSize = 12,
                IconColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnRefreshAudio.FlatAppearance.BorderSize = 0;
            _btnRefreshAudio.Click += (s, e) => RefreshAudioDevices();

            _chkSeparateAudio = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(8, 66),
                Size = new Size(205, 20),
                Font = new Font("Segoe UI", 7.5F),
                Text = "Gravar áudio separado (.wav)",
                Cursor = Cursors.Hand
            };

            _btnAudioTracks = new Button
            {
                Location = new Point(356, 64),
                Size = new Size(140, 23),
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                Text = "Faixas de áudio…",
                Cursor = Cursors.Hand
            };
            _btnAudioTracks.Click += (_, _) => ConfigureAudioTracks();

            _grpAudio.Controls.Add(_chkAudioLoopback);
            _grpAudio.Controls.Add(_btnVolumeMixer);
            _grpAudio.Controls.Add(_btnAudioDevices);
            _grpAudio.Controls.Add(_lblAudioMic);
            _grpAudio.Controls.Add(_cmbAudioMic);
            _grpAudio.Controls.Add(_btnRefreshAudio);
            _grpAudio.Controls.Add(_chkSeparateAudio);
            _grpAudio.Controls.Add(_btnAudioTracks);

            // 5. Group Video Options (Separated Source, Window, Resolution, Quality)
            _grpVideo = new GroupBox
            {
                Location = new Point(8, 240),
                Size = new Size(504, 142),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(200, 200, 200),
                Text = "Opções de Vídeo (Fonte / Resolução / Qualidade)"
            };

            // Linha 1: Fonte de Captura e Janela/Jogo
            _lblCaptureSource = new Label
            {
                Location = new Point(8, 15),
                Size = new Size(40, 18),
                Text = "Fonte:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbCaptureSource = new ComboBox
            {
                Location = new Point(48, 14),
                Size = new Size(138, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F)
            };
            _cmbCaptureSource.SelectedIndexChanged += (s, e) => OnCaptureSourceChanged();

            _lblTargetWindow = new Label
            {
                Location = new Point(190, 15),
                Size = new Size(44, 18),
                Text = "Janela:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbTargetWindow = new ComboBox
            {
                Location = new Point(236, 14),
                Size = new Size(230, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F),
                Enabled = false
            };
            _cmbTargetWindow.SelectedIndexChanged += (s, e) => OnTargetWindowChanged();

            _btnRefreshWindows = new IconButton
            {
                Location = new Point(472, 13),
                Size = new Size(24, 23),
                FlatStyle = FlatStyle.Flat,
                IconChar = IconChar.Rotate,
                IconSize = 12,
                IconColor = Color.White,
                Cursor = Cursors.Hand,
                Enabled = false
            };
            _btnRefreshWindows.FlatAppearance.BorderSize = 0;
            _btnRefreshWindows.Click += (s, e) => PopulateWindowsList();

            // Linha 2: Resolução de Saída e Qualidade
            _lblResolution = new Label
            {
                Location = new Point(8, 38),
                Size = new Size(64, 18),
                Text = "Resolução:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbResolution = new ComboBox
            {
                Location = new Point(74, 37),
                Size = new Size(140, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F)
            };
            _cmbResolution.Items.AddRange(new object[]
            {
                "Nativa da Fonte (Auto)",
                "1080p Full HD (1920x1080)",
                "720p HD (1280x720)",
                "2K QHD (2560x1440)",
                "4K UHD (3840x2160)",
                "Personalizada..."
            });
            _cmbResolution.SelectedIndex = 0;
            _cmbResolution.SelectedIndexChanged += (s, e) => OnResolutionChanged();

            _lblQuality = new Label
            {
                Location = new Point(220, 38),
                Size = new Size(52, 18),
                Text = "Qualidade:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _cmbQuality = new ComboBox
            {
                Location = new Point(274, 37),
                Size = new Size(222, 21),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F)
            };
            _cmbQuality.Items.AddRange(new object[]
            {
                "100% - Máxima (Motion JPEG)",
                "75% - Alta (Motion JPEG)",
                "50% - Média (Motion JPEG)",
                "25% - Baixa (Motion JPEG)",
                "Sem Compactação (Raw)"
            });
            _cmbQuality.SelectedIndex = 1;

            // Linha 3: Posição X, Y, Largura, Altura e Ocultar Barra
            _lblLocation = new Label
            {
                Location = new Point(8, 62),
                Size = new Size(46, 18),
                Text = "Posição:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _numX = new NumericUpDown
            {
                Location = new Point(56, 61),
                Size = new Size(46, 21),
                Minimum = -32768,
                Maximum = 32767,
                Value = 0,
                Font = new Font("Segoe UI", 7.8F)
            };
            _numX.ValueChanged += (s, e) =>
            {
                if (_areaForm != null && !_areaForm.IsDisposed && _numX.Enabled)
                    _areaForm.Left = (int)_numX.Value;
            };

            _numY = new NumericUpDown
            {
                Location = new Point(106, 61),
                Size = new Size(46, 21),
                Minimum = -32768,
                Maximum = 32767,
                Value = 0,
                Font = new Font("Segoe UI", 7.8F)
            };
            _numY.ValueChanged += (s, e) =>
            {
                if (_areaForm != null && !_areaForm.IsDisposed && _numY.Enabled)
                    _areaForm.Top = (int)_numY.Value;
            };

            _lblSize = new Label
            {
                Location = new Point(158, 62),
                Size = new Size(48, 18),
                Text = "Tamanho:",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _numWidth = new NumericUpDown
            {
                Location = new Point(208, 61),
                Size = new Size(50, 21),
                Minimum = 1,
                Maximum = 7680,
                Value = 1920,
                Font = new Font("Segoe UI", 7.8F)
            };
            _numWidth.ValueChanged += (s, e) =>
            {
                if (_areaForm != null && !_areaForm.IsDisposed && _numWidth.Enabled)
                    _areaForm.Width = (int)_numWidth.Value;
            };

            _numHeight = new NumericUpDown
            {
                Location = new Point(262, 61),
                Size = new Size(50, 21),
                Minimum = 1,
                Maximum = 7680,
                Value = 1080,
                Font = new Font("Segoe UI", 7.8F)
            };
            _numHeight.ValueChanged += (s, e) =>
            {
                if (_areaForm != null && !_areaForm.IsDisposed && _numHeight.Enabled)
                    _areaForm.Height = (int)_numHeight.Value;
            };

            _chkHideTaskbar = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(320, 62),
                Size = new Size(176, 20),
                Font = new Font("Segoe UI", 7.5F),
                Text = "Ocultar barra tarefas",
                Cursor = Cursors.Hand
            };
            _chkHideTaskbar.CheckedChanged += (s, e) => UpdateSourceBounds();

            // Linha 4: Checkboxes
            _chkCaptureCursor = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(8, 86),
                Size = new Size(106, 20),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Capturar cursor",
                Checked = JsonConfigService.Settings.RecorderCaptureCursor,
                Cursor = Cursors.Hand
            };
            _chkCaptureCursor.CheckedChanged += (s, e) =>
            {
                JsonConfigService.Settings.RecorderCaptureCursor = _chkCaptureCursor.Checked;
                JsonConfigService.SaveSettings();
            };

            _chkMouseRadar = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(116, 86),
                Size = new Size(122, 20),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Radar mouse (Ctrl)",
                Checked = JsonConfigService.Settings.EnableMouseRadar,
                Cursor = Cursors.Hand
            };
            var tipRadar = new ToolTip();
            tipRadar.SetToolTip(_chkMouseRadar, "Ao pressionar a tecla Ctrl durante uma gravação em andamento, exibe a animação de radar para localizar o cursor na tela");
            _chkMouseRadar.CheckedChanged += (s, e) =>
            {
                JsonConfigService.Settings.EnableMouseRadar = _chkMouseRadar.Checked;
                MouseRadarService.IsEnabled = _chkMouseRadar.Checked;
                JsonConfigService.SaveSettings();
            };

            _chkShowHud = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(242, 86),
                Size = new Size(105, 20),
                Font = new Font("Segoe UI", 7.8F),
                Text = "HUD flutuante",
                Checked = JsonConfigService.Settings.ShowRecordingHud,
                Cursor = Cursors.Hand
            };
            _chkShowHud.CheckedChanged += (s, e) =>
            {
                JsonConfigService.Settings.ShowRecordingHud = _chkShowHud.Checked;
                JsonConfigService.SaveSettings();
            };

            _chkMuteNotifications = new Master.Controls.ThemedCheckBox
            {
                Location = new Point(352, 86),
                Size = new Size(144, 20),
                Font = new Font("Segoe UI", 7.8F),
                Text = "Silenciar avisos",
                Checked = JsonConfigService.Settings.MuteNotifications,
                Cursor = Cursors.Hand
            };
            _chkMuteNotifications.CheckedChanged += (s, e) =>
            {
                JsonConfigService.Settings.MuteNotifications = _chkMuteNotifications.Checked;
                JsonConfigService.SaveSettings();
            };

            // Linha 5: Dica de Compatibilidade
            _lblVideoHint = new Label
            {
                Location = new Point(8, 112),
                Size = new Size(488, 18),
                Font = new Font("Segoe UI", 7.5F),
                ForeColor = Color.FromArgb(0, 210, 140),
                Text = "✔ Suporta gravação nativa de jogos DirectX 11/12, Vulkan e janelas em 1080p, 2K ou 4K",
                TextAlign = ContentAlignment.MiddleLeft
            };

            _grpVideo.Controls.Add(_lblCaptureSource);
            _grpVideo.Controls.Add(_cmbCaptureSource);
            _grpVideo.Controls.Add(_lblTargetWindow);
            _grpVideo.Controls.Add(_cmbTargetWindow);
            _grpVideo.Controls.Add(_btnRefreshWindows);

            _grpVideo.Controls.Add(_lblResolution);
            _grpVideo.Controls.Add(_cmbResolution);
            _grpVideo.Controls.Add(_lblQuality);
            _grpVideo.Controls.Add(_cmbQuality);

            _grpVideo.Controls.Add(_lblLocation);
            _grpVideo.Controls.Add(_numX);
            _grpVideo.Controls.Add(_numY);
            _grpVideo.Controls.Add(_lblSize);
            _grpVideo.Controls.Add(_numWidth);
            _grpVideo.Controls.Add(_numHeight);
            _grpVideo.Controls.Add(_chkHideTaskbar);

            _grpVideo.Controls.Add(_chkCaptureCursor);
            _grpVideo.Controls.Add(_chkMouseRadar);
            _grpVideo.Controls.Add(_chkShowHud);
            _grpVideo.Controls.Add(_chkMuteNotifications);
            _grpVideo.Controls.Add(_lblVideoHint);

            // Container Controls
            this.Controls.Add(_picHeaderIcon);
            this.Controls.Add(_lblHeaderTitle);
            this.Controls.Add(_btnRec);
            this.Controls.Add(_btnAlwaysOnTop);
            this.Controls.Add(_btnPreviewToggle);
            this.Controls.Add(_btnHotkeys);
            this.Controls.Add(_grpGeneral);
            this.Controls.Add(_grpAudio);
            this.Controls.Add(_grpVideo);

            this.ResumeLayout(false);
        }

        private void SetupPreview()
        {
            _previewTimer = new System.Windows.Forms.Timer { Interval = 100 };
            _previewTimer.Tick += (s, e) =>
            {
                if (!Master.biblioteca.DockManager.IsVisible<ScreenRecorderPreviewForm>())
                    return;

                var previewForm = Master.biblioteca.DockManager.Get<ScreenRecorderPreviewForm>();
                if (previewForm == null || previewForm.IsDisposed) return;

                try
                {
                    int capX = (int)_numX.Value;
                    int capY = (int)_numY.Value;
                    int capW = (int)_numWidth.Value;
                    int capH = (int)_numHeight.Value;

                    if (_selectedWindowHandle != IntPtr.Zero && IsWindow(_selectedWindowHandle))
                    {
                        if (IsIconic(_selectedWindowHandle))
                        {
                            return;
                        }
                        if (DwmGetWindowAttribute(_selectedWindowHandle, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT wr, Marshal.SizeOf(typeof(RECT))) != 0 || wr.Left <= -30000)
                        {
                            GetWindowRect(_selectedWindowHandle, out wr);
                        }
                        if (wr.Left <= -30000 || wr.Top <= -30000 || wr.Width < 20 || wr.Height < 20) return;
                        capX = wr.Left;
                        capY = wr.Top;
                        capW = Math.Max(1, wr.Width);
                        capH = Math.Max(1, wr.Height);
                    }

                    if (capW <= 0 || capH <= 0) return;

                    int thumbW = 400;
                    int thumbH = (int)((double)capH / capW * thumbW);
                    if (thumbH <= 0 || thumbH > 350) thumbH = 225;

                    using var srcBmp = new Bitmap(capW, capH);
                    using (var g = Graphics.FromImage(srcBmp))
                    {
                        g.CopyFromScreen(capX, capY, 0, 0, new Size(capW, capH), CopyPixelOperation.SourceCopy);
                    }

                    var thumbBmp = new Bitmap(thumbW, thumbH);
                    using (var gThumb = Graphics.FromImage(thumbBmp))
                    {
                        gThumb.InterpolationMode = InterpolationMode.Bilinear;
                        gThumb.DrawImage(srcBmp, 0, 0, thumbW, thumbH);
                    }

                    string info = $"{capW}x{capH}";
                    if (_cmbResolution.SelectedIndex > 0)
                    {
                        info += $" -> {_cmbResolution.Text}";
                    }
                    previewForm.SetPreviewImage(thumbBmp, info);
                }
                catch { }
            };
            _previewTimer.Start();
        }

        private void TogglePreview()
        {
            bool isVis = Master.biblioteca.DockManager.IsVisible<ScreenRecorderPreviewForm>();
            bool newVal = !isVis;
            JsonConfigService.Settings.ShowPreviewWindow = newVal;
            JsonConfigService.SaveSettings();
            MasterForm.FormMaster?.SetPreviewVisible(newVal);
            UpdatePreviewButtonState(newVal);
        }

        public void UpdatePreviewButtonState(bool isVisible)
        {
            _btnPreviewToggle.IconColor = isVisible ? PanelTheme.Accent : PanelTheme.Icon;
            _btnPreviewToggle.Text = isVisible ? "Preview [ON]" : "Preview [OFF]";
        }

        private void OpenHotkeysDialog()
        {
            using var dlg = new RecorderHotkeysForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                ApplySettings();
            }
        }

        public void ApplySettings()
        {
            _btnRec.Text = _isRecording ? "■ STOP" : $"● REC ({JsonConfigService.Settings.HotkeyRec})";
            _btnAlwaysOnTop.Text = _isAlwaysOnTop ? $"📌 Fixado ({JsonConfigService.Settings.HotkeyAlwaysOnTop})" : $"Fixar Topo ({JsonConfigService.Settings.HotkeyAlwaysOnTop})";
            _chkMouseRadar.Checked = JsonConfigService.Settings.EnableMouseRadar;
            _chkShowHud.Checked = JsonConfigService.Settings.ShowRecordingHud;
            if (_chkMuteNotifications != null)
                _chkMuteNotifications.Checked = JsonConfigService.Settings.MuteNotifications;
            if (_chkCaptureCursor != null)
                _chkCaptureCursor.Checked = JsonConfigService.Settings.RecorderCaptureCursor;
            if (_chkHideTaskbar != null)
                _chkHideTaskbar.Checked = JsonConfigService.Settings.RecorderHideTaskbar;
            if (_chkAudioLoopback != null)
                _chkAudioLoopback.Checked = JsonConfigService.Settings.RecorderEnableLoopback;
            if (_chkSeparateAudio != null)
                _chkSeparateAudio.Checked = JsonConfigService.Settings.RecorderSeparateAudio;
            SelectConfiguredMicrophone();

            if (!string.IsNullOrEmpty(JsonConfigService.Settings.RecorderOutputFolder))
                _txtFolder.Text = JsonConfigService.Settings.RecorderOutputFolder;

            if (!string.IsNullOrEmpty(JsonConfigService.Settings.RecorderResolutionPreset))
            {
                for (int i = 0; i < _cmbResolution.Items.Count; i++)
                {
                    if (_cmbResolution.Items[i].ToString()?.StartsWith(JsonConfigService.Settings.RecorderResolutionPreset) == true)
                    {
                        _cmbResolution.SelectedIndex = i;
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(JsonConfigService.Settings.RecorderQuality))
            {
                for (int i = 0; i < _cmbQuality.Items.Count; i++)
                {
                    if (_cmbQuality.Items[i].ToString()?.StartsWith(JsonConfigService.Settings.RecorderQuality) == true)
                    {
                        _cmbQuality.SelectedIndex = i;
                        break;
                    }
                }
            }

            UpdatePreviewButtonState(JsonConfigService.Settings.ShowPreviewWindow);
        }

        private void BrowseFolder()
        {
            using var dlg = new FolderBrowserDialog();
            dlg.SelectedPath = _txtFolder.Text;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _txtFolder.Text = dlg.SelectedPath;
            }
        }

        public void RefreshCaptureSources()
        {
            _cmbCaptureSource.Items.Clear();

            // Telas físicas
            for (int i = 0; i < Screen.AllScreens.Length; i++)
            {
                var sc = Screen.AllScreens[i];
                string title = sc.Primary
                    ? $"Tela Principal ({sc.Bounds.Width}x{sc.Bounds.Height})"
                    : $"Tela {i + 1} ({sc.Bounds.Width}x{sc.Bounds.Height})";

                _cmbCaptureSource.Items.Add(new SourceItem
                {
                    Name = title,
                    Kind = SourceKind.Screen,
                    ScreenRef = sc
                });
            }

            if (Screen.AllScreens.Length > 1)
            {
                _cmbCaptureSource.Items.Add(new SourceItem
                {
                    Name = "Tudo (Todos os Monitores)",
                    Kind = SourceKind.Everything
                });
            }

            _cmbCaptureSource.Items.Add(new SourceItem
            {
                Name = "Jogo / Janela Específica",
                Kind = SourceKind.SpecificWindow
            });

            _cmbCaptureSource.Items.Add(new SourceItem
            {
                Name = "Área Personalizada (Região)",
                Kind = SourceKind.CustomArea
            });

            _cmbCaptureSource.SelectedIndex = 0;
            PopulateWindowsList();
        }

        public void PopulateWindowsList()
        {
            _cmbTargetWindow.Items.Clear();
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            var list = new List<WindowItem>();

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;

                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid == myPid) return true;

                string procName = "";
                try
                {
                    using var p = Process.GetProcessById((int)pid);
                    procName = p.ProcessName;
                }
                catch { }

                string pLower = procName.ToLowerInvariant();
                // Filtro rígido de janelas invisíveis e overlays de sistema do Windows
                if (pLower is "textinputhost" or "shellexperiencehost" or "startmenuexperiencehost"
                    or "searchhost" or "searchapp" or "lockapp" or "dwm" or "taskhostw" or "idle"
                    or "system" or "applicationframehost")
                {
                    return true;
                }

                if (pLower == "explorer")
                {
                    int tLen = GetWindowTextLength(hWnd);
                    if (tLen <= 0) return true;
                    var sbExp = new StringBuilder(tLen + 1);
                    GetWindowText(hWnd, sbExp, sbExp.Capacity);
                    string expTitle = sbExp.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(expTitle) || expTitle == "Program Manager") return true;
                }

                if (GetWindowRect(hWnd, out RECT rect))
                {
                    if (rect.Left <= -30000 || rect.Top <= -30000) return true;
                    int w = rect.Width;
                    int h = rect.Height;
                    if (w < 120 || h < 120) return true;

                    int len = GetWindowTextLength(hWnd);
                    string winTitle = "";
                    if (len > 0)
                    {
                        var sb = new StringBuilder(len + 1);
                        GetWindowText(hWnd, sb, sb.Capacity);
                        winTitle = sb.ToString().Trim();
                    }

                    if (winTitle is "Default IME" or "MSCTFIME UI" or "Experiência de Entrada do Windows" or "Windows Input Experience")
                    {
                        return true;
                    }

                    // Se o título estiver vazio mas for um processo com janela (ex: DeathStranding), aceita com o nome do processo!
                    if (string.IsNullOrWhiteSpace(winTitle))
                    {
                        if (string.IsNullOrWhiteSpace(procName)) return true;
                        winTitle = procName;
                    }

                    list.Add(new WindowItem
                    {
                        Handle = hWnd,
                        ProcessName = procName,
                        Title = winTitle,
                        Bounds = new Rectangle(rect.Left, rect.Top, w, h)
                    });
                }
                return true;
            }, IntPtr.Zero);

            foreach (var item in list.OrderBy(x => x.ToString()))
            {
                _cmbTargetWindow.Items.Add(item);
            }

            if (_cmbTargetWindow.Items.Count > 0)
            {
                // Pré-seleciona jogo detectado (ex: DeathStranding) se existir, ou o primeiro
                int match = -1;
                for (int i = 0; i < _cmbTargetWindow.Items.Count; i++)
                {
                    if (_cmbTargetWindow.Items[i] is WindowItem wi && wi.ProcessName.ToLowerInvariant().Contains("death"))
                    {
                        match = i;
                        break;
                    }
                }
                _cmbTargetWindow.SelectedIndex = match >= 0 ? match : 0;
            }
        }

        private void OnCaptureSourceChanged()
        {
            if (_cmbCaptureSource.SelectedItem is not SourceItem src) return;

            bool isSpecificWindow = src.Kind == SourceKind.SpecificWindow;
            _lblTargetWindow.Enabled = true;
            _cmbTargetWindow.Enabled = isSpecificWindow;
            _btnRefreshWindows.Enabled = isSpecificWindow;
            UpdateDynamicControlColors();

            if (isSpecificWindow)
            {
                _areaForm?.Hide();
                OnTargetWindowChanged();
            }
            else if (src.Kind == SourceKind.CustomArea)
            {
                _selectedWindowHandle = IntPtr.Zero;
                _numX.Enabled = true;
                _numY.Enabled = true;
                _numWidth.Enabled = true;
                _numHeight.Enabled = true;
                _chkHideTaskbar.AutoCheck = false;
                UpdateDynamicControlColors();

                if (_areaForm == null || _areaForm.IsDisposed)
                {
                    _areaForm = new AreaForm();
                    _areaForm.Location = new Point((int)_numX.Value, (int)_numY.Value);
                    _areaForm.Size = new Size((int)_numWidth.Value, (int)_numHeight.Value);
                    _areaForm.OnAreaResized = (w, h) =>
                    {
                        if (!_numWidth.Enabled) return;
                        _numWidth.Value = w;
                        _numHeight.Value = h;
                    };
                    _areaForm.OnAreaMoved = (nx, ny) =>
                    {
                        if (!_numX.Enabled) return;
                        _numX.Value = nx;
                        _numY.Value = ny;
                    };
                }
                _areaForm.Show();
            }
            else
            {
                _areaForm?.Hide();
                _selectedWindowHandle = IntPtr.Zero;
                UpdateSourceBounds();
            }
        }

        public void OnNavigatedTo()
        {
            UpdateSourceBounds();
            UpdatePreviewButtonState(true);
        }

        private void OnTargetWindowChanged()
        {
            if (_cmbTargetWindow.SelectedItem is not WindowItem winItem) return;

            _selectedWindowHandle = winItem.Handle;
            _chkHideTaskbar.AutoCheck = false;
            UpdateDynamicControlColors();

            if (DwmGetWindowAttribute(winItem.Handle, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT r, Marshal.SizeOf(typeof(RECT))) != 0 || r.Left <= -30000)
            {
                GetWindowRect(winItem.Handle, out r);
            }

            int safeX = Math.Clamp(r.Left, -7680, 7680);
            int safeY = Math.Clamp(r.Top, -7680, 7680);
            int safeW = Math.Clamp(r.Width, 100, 7680);
            int safeH = Math.Clamp(r.Height, 100, 7680);

            _numX.Value = safeX;
            _numY.Value = safeY;
            _numX.Enabled = false;
            _numY.Enabled = false;

            // Se a resolução estiver no modo "Nativa da Fonte", ajusta automaticamente
            if (_cmbResolution.SelectedIndex == 0)
            {
                _numWidth.Value = safeW;
                _numHeight.Value = safeH;
            }
        }

        private void OnResolutionChanged()
        {
            switch (_cmbResolution.SelectedIndex)
            {
                case 0: // Nativa da Fonte (Auto)
                    UpdateSourceBounds();
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                    break;
                case 1: // 1080p
                    _numWidth.Value = 1920;
                    _numHeight.Value = 1080;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                    break;
                case 2: // 720p
                    _numWidth.Value = 1280;
                    _numHeight.Value = 720;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                    break;
                case 3: // 2K QHD
                    _numWidth.Value = 2560;
                    _numHeight.Value = 1440;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                    break;
                case 4: // 4K UHD
                    _numWidth.Value = 3840;
                    _numHeight.Value = 2160;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                    break;
                case 5: // Personalizada
                    _numWidth.Enabled = true;
                    _numHeight.Enabled = true;
                    break;
            }
        }

        private void UpdateSourceBounds()
        {
            if (_cmbCaptureSource.SelectedItem is not SourceItem src) return;

            if (src.Kind == SourceKind.Screen && src.ScreenRef != null)
            {
                var sc = src.ScreenRef;
                var b = _chkHideTaskbar.Checked ? sc.WorkingArea : sc.Bounds;
                _numX.Value = b.Left;
                _numY.Value = b.Top;
                _numX.Enabled = false;
                _numY.Enabled = false;

                if (_cmbResolution.SelectedIndex == 0)
                {
                    _numWidth.Value = b.Width;
                    _numHeight.Value = b.Height;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                }
            }
            else if (src.Kind == SourceKind.Everything)
            {
                var vs = SystemInformation.VirtualScreen;
                _numX.Value = vs.Left;
                _numY.Value = vs.Top;
                _numX.Enabled = false;
                _numY.Enabled = false;

                if (_cmbResolution.SelectedIndex == 0)
                {
                    _numWidth.Value = vs.Width;
                    _numHeight.Value = vs.Height;
                    _numWidth.Enabled = false;
                    _numHeight.Enabled = false;
                }
            }
            else if (src.Kind == SourceKind.SpecificWindow)
            {
                OnTargetWindowChanged();
            }

            UpdateDynamicControlColors();
        }

        private void UpdateDynamicControlColors()
        {
            bool isDark = Master.biblioteca.DayNight == 1;
            Color fgActive = isDark ? Color.White : Color.Black;
            Color fgMuted = isDark ? Color.FromArgb(160, 165, 175) : Color.FromArgb(120, 125, 135);

            bool isSpecificWindow = _cmbCaptureSource.SelectedItem is SourceItem src && src.Kind == SourceKind.SpecificWindow;
            _lblTargetWindow.ForeColor = isSpecificWindow ? fgActive : fgMuted;

            bool isScreen = _cmbCaptureSource.SelectedItem is SourceItem s && s.Kind == SourceKind.Screen;
            _chkHideTaskbar.ForeColor = isScreen ? fgActive : fgMuted;
            _chkHideTaskbar.AutoCheck = isScreen;
        }

        public void RefreshAudioDevices() => RefreshMicrophones();

        public void ToggleAlwaysOnTop()
        {
            _isAlwaysOnTop = !_isAlwaysOnTop;
            if (Form.ActiveForm != null)
            {
                Form.ActiveForm.TopMost = _isAlwaysOnTop;
            }
            if (MasterForm.FormMaster != null)
            {
                MasterForm.FormMaster.TopMost = _isAlwaysOnTop;
            }
            PanelTheme.StyleButton(_btnAlwaysOnTop, _isAlwaysOnTop);
            _btnAlwaysOnTop.Text = _isAlwaysOnTop ? $"📌 Fixado ({JsonConfigService.Settings.HotkeyAlwaysOnTop})" : $"Fixar Topo ({JsonConfigService.Settings.HotkeyAlwaysOnTop})";
        }

        public bool IsRecording => _isRecording;
        public bool IsPaused => _recorder?.IsPaused ?? false;

        public void ToggleRecording()
        {
            if (_isRecording)
            {
                StopRecording();
            }
            else
            {
                StartRecording();
            }
        }

        public async void StartRecording()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(StartRecording));
                return;
            }

            if (_isRecording || _startingRecording) return;
            _startingRecording = true;
            _btnRec.Enabled = false;
            try
            {
                string folder = _txtFolder.Text.Trim();
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                {
                    folder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    _txtFolder.Text = folder;
                }

                // Salva definições atuais nas configurações e no perfil ativo
                JsonConfigService.Settings.RecorderOutputFolder = folder;
                JsonConfigService.Settings.RecorderCaptureSource = _cmbCaptureSource.Text;
                JsonConfigService.Settings.RecorderResolutionPreset = _cmbResolution.Text;
                JsonConfigService.Settings.RecorderQuality = _cmbQuality.Text;
                JsonConfigService.Settings.RecorderEnableLoopback = _chkAudioLoopback.Checked;
                JsonConfigService.Settings.RecorderMicDevice = (_cmbAudioMic.SelectedItem as AudioEndpointItem)?.Name ?? _cmbAudioMic.Text;
                JsonConfigService.Settings.RecorderMicId = (_cmbAudioMic.SelectedItem as AudioEndpointItem)?.Id ?? "";
                JsonConfigService.Settings.RecorderSeparateAudio = _chkSeparateAudio.Checked;
                JsonConfigService.Settings.RecorderHideTaskbar = _chkHideTaskbar.Checked;
                JsonConfigService.Settings.RecorderCaptureCursor = _chkCaptureCursor.Checked;
                JsonConfigService.Settings.EnableMouseRadar = _chkMouseRadar.Checked;
                JsonConfigService.Settings.ShowRecordingHud = _chkShowHud.Checked;
                JsonConfigService.Settings.MuteNotifications = _chkMuteNotifications.Checked;
                JsonConfigService.SaveSettings();
                ProfileManagerService.SaveCurrentToActiveProfile();

                string fileName = _txtFileName.Text.Trim();
                if (string.IsNullOrEmpty(fileName))
                {
                    fileName = "PR Video " + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    _txtFileName.Text = fileName;
                }

                string filePath = Path.Combine(folder, fileName + ".avi");
                var audio = ResolveRecordingAudio();
                var existing = audio.OutputFiles(filePath).Where(File.Exists).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (existing.Count > 0)
                {
                    var res = MessageBox.Show(
                        $"Arquivos existentes:\n{string.Join("\n", existing.Select(path => Path.GetFileName(path)))}\n\nDeseja sobrescrever e iniciar a gravação?",
                        "Aviso",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );
                    if (res != DialogResult.Yes) return;
                }

                int quality = 0;
                string qText = _cmbQuality.Text;
                if (!qText.Contains("Sem Compactação", StringComparison.OrdinalIgnoreCase))
                {
                    int.TryParse(string.Concat(qText.Where(char.IsDigit)), out quality);
                }


                int outputW = (int)_numWidth.Value;
                int outputH = (int)_numHeight.Value;
                int x = (int)_numX.Value;
                int y = (int)_numY.Value;

                var recorder = await Recorder.CreateAsync(
                    filePath: filePath,
                    quality: quality,
                    x: x, y: y,
                    width: outputW, height: outputH,
                    captureCursor: _chkCaptureCursor.Checked,
                    audio: audio,
                    targetWindowHandle: _selectedWindowHandle,
                    overwrite: existing
                );
                if (IsDisposed || Disposing) { recorder.Dispose(); return; }
                _recorder = recorder;

                _recorder.OnPeakVolumeChanged += (s, e) =>
                {
                    _stopForm?.UpdateVolumeBar(e.Volume);
                };

                _isRecording = true;
                MouseRadarService.IsRecordingActive = true;
                _btnRec.Text = $"■ STOP ({JsonConfigService.Settings.HotkeyStop})";
                _btnRec.IconColor = Color.White;
                _btnRec.BackColor = Color.FromArgb(180, 40, 50);

                _areaForm?.Hide();

                string videoStr = $"{outputW}x{outputH} ({(quality == 0 ? "Raw" : quality + "%")}{(_chkCaptureCursor.Checked ? ", Cursor" : "")})";
                string audioStr = string.Join(" + ", audio.Sources().Select(source => source switch
                {
                    RecorderAudioSource.Desktop => "PC",
                    RecorderAudioSource.Microphone => "Microfone",
                    _ => "Aplicativo"
                }));
                if (string.IsNullOrEmpty(audioStr)) audioStr = "Mudo / Desativado";

                bool isDark = Master.biblioteca.DayNight == 1;

                if (_chkShowHud.Checked)
                {
                    _stopForm = new StopForm(DateTime.Now, isDark, videoStr, audioStr);
                    _stopForm.OnStopRequested = () => StopRecording();
                    _stopForm.OnPauseToggled = (paused) =>
                    {
                        if (_recorder != null)
                        {
                            if (paused) _recorder.Pause();
                            else _recorder.Resume();
                        }
                    };
                    _stopForm.OnMuteToggled = (mute) =>
                    {
                        if (_recorder != null) _recorder.Mute = mute;
                    };
                    _stopForm.Show();
                }

                Master.biblioteca.Notification("info", "Gravação Iniciada", $"{fileName}.avi");
            }
            catch (Exception ex)
            {
                if (_isRecording) StopRecording();
                Master.biblioteca.Notification("error", "Erro ao iniciar gravação", ex.Message);
            }
            finally
            {
                _startingRecording = false;
                if (!IsDisposed) _btnRec.Enabled = true;
            }
        }

        public void PauseRecording()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(PauseRecording));
                return;
            }

            try
            {
                if (!_isRecording || _recorder == null) return;
                if (_recorder.IsPaused) return;

                if (_stopForm != null && !_stopForm.IsDisposed)
                {
                    if (!_stopForm.IsPaused)
                    {
                        _stopForm.TogglePause();
                    }
                }
                else
                {
                    _recorder.Pause();
                }

                Master.biblioteca.Notification("warning", "Gravação Pausada", "A gravação de vídeo foi pausada.");
            }
            catch (Exception ex)
            {
                Master.biblioteca.Notification("error", "Erro ao Pausar Gravação", ex.Message);
            }
        }

        public void ResumeRecording()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ResumeRecording));
                return;
            }

            try
            {
                if (!_isRecording || _recorder == null) return;
                if (!_recorder.IsPaused) return;

                if (_stopForm != null && !_stopForm.IsDisposed)
                {
                    if (_stopForm.IsPaused)
                    {
                        _stopForm.TogglePause();
                    }
                }
                else
                {
                    _recorder.Resume();
                }

                Master.biblioteca.Notification("info", "Gravação Retomada", "A gravação de vídeo foi retomada.");
            }
            catch (Exception ex)
            {
                Master.biblioteca.Notification("error", "Erro ao Retomar Gravação", ex.Message);
            }
        }

        public void StopRecording()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(StopRecording));
                return;
            }

            if (!_isRecording) return;
            var recorder = _recorder;
            _recorder = null;
            _isRecording = false;
            MouseRadarService.IsRecordingActive = false;
            try
            {
                recorder?.Dispose();
                if (recorder?.Failure is { } failure)
                    Master.biblioteca.Notification("error", "Gravação interrompida", failure.Message);
                else if (recorder?.AudioWarnings is { Length: > 0 } warnings)
                    Master.biblioteca.Notification("warning", "Gravação salva com aviso de áudio", string.Join("\n", warnings));
                else
                    Master.biblioteca.Notification("success", "Gravação concluída",
                        recorder?.WritesSeparateAudio == true ? "AVI e faixas WAV salvos." : "AVI salvo.");
            }
            catch (Exception ex)
            {
                Master.biblioteca.Notification("error", "Erro ao finalizar gravação", ex.Message);
            }
            finally
            {

                _stopForm?.Close();
                _stopForm = null;

                _btnRec.Text = $"● REC ({JsonConfigService.Settings.HotkeyRec})";
                _btnRec.IconColor = Color.Red;
                _btnRec.BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(32, 34, 40) : Color.FromArgb(240, 240, 240);

                if (_cmbCaptureSource.SelectedItem is SourceItem src && src.Kind == SourceKind.CustomArea)
                {
                    _areaForm?.Show();
                }
            }
        }

        public void ApplyLanguage()
        {
            _lblHeaderTitle.Text = LanguageManager.Get("rato.screenrecorder.title");
            _btnRec.Text = _isRecording ? "■ STOP" : $"● REC ({JsonConfigService.Settings.HotkeyRec})";
            _btnAlwaysOnTop.Text = _isAlwaysOnTop ? $"📌 Fixado ({JsonConfigService.Settings.HotkeyAlwaysOnTop})" : $"Fixar Topo ({JsonConfigService.Settings.HotkeyAlwaysOnTop})";
            _grpGeneral.Text = LanguageManager.Get("rato.screenrecorder.group_general");
            _lblFolder.Text = LanguageManager.Get("rato.screenrecorder.folder");
            _lblFileName.Text = LanguageManager.Get("rato.screenrecorder.filename");
            _grpAudio.Text = LanguageManager.Get("rato.screenrecorder.group_audio");
            _chkAudioLoopback.Text = "Gravar som do PC / Jogo (Loopback)";
            _lblAudioMic.Text = "Microfone:";
            _chkSeparateAudio.Text = LanguageManager.Get("rato.screenrecorder.separate_audio");
            _btnAudioTracks.Text = LanguageManager.Get("rato.screenrecorder.audio_tracks");
            _btnVolumeMixer.Text = "Mixer de volume";
            _btnAudioDevices.Text = "Disp. de Áudio";
            _grpVideo.Text = LanguageManager.Get("rato.screenrecorder.group_video");
            _lblQuality.Text = LanguageManager.Get("rato.screenrecorder.quality");
            _lblLocation.Text = LanguageManager.Get("rato.screenrecorder.location");
            _lblSize.Text = LanguageManager.Get("rato.screenrecorder.size");
            _chkHideTaskbar.Text = "Ocultar barra tarefas";
            _chkCaptureCursor.Text = LanguageManager.Get("rato.screenrecorder.capture_cursor");
            _chkMouseRadar.Text = "Radar mouse (Ctrl)";
            _chkShowHud.Text = "Mostrar HUD flutuante";
            if (_chkMuteNotifications != null)
                _chkMuteNotifications.Text = "Silenciar avisos";
        }

        public void ApplyTheme(bool isDark)
        {
            Color bg = PanelTheme.Form;
            Color fg = PanelTheme.Text;
            Color boxBg = PanelTheme.Input;
            Color themeBorder = PanelTheme.Text;
            Color btnGlassBg = PanelTheme.Button;
            Color btnGlassBorder = PanelTheme.Outline;

            this.BackColor = bg;
            _lblHeaderTitle.ForeColor = themeBorder;

            if (!_isRecording)
            {
                _btnRec.BackColor = btnGlassBg;
                _btnRec.ForeColor = fg;
            }
            _btnRec.FlatAppearance.BorderColor = btnGlassBorder;

            _btnAlwaysOnTop.BackColor = _isAlwaysOnTop ? PanelTheme.Accent : btnGlassBg;
            _btnAlwaysOnTop.ForeColor = PanelTheme.On(_btnAlwaysOnTop.BackColor);
            _btnAlwaysOnTop.FlatAppearance.BorderColor = _isAlwaysOnTop ? PanelTheme.Outline : btnGlassBorder;

            _btnPreviewToggle.BackColor = btnGlassBg;
            _btnPreviewToggle.ForeColor = fg;
            _btnPreviewToggle.FlatAppearance.BorderColor = btnGlassBorder;
            _btnHotkeys.BackColor = btnGlassBg;
            _btnHotkeys.ForeColor = fg;
            _btnHotkeys.FlatAppearance.BorderColor = btnGlassBorder;

            _grpGeneral.ForeColor = themeBorder;
            _lblFolder.ForeColor = fg;
            _txtFolder.BackColor = boxBg;
            _txtFolder.ForeColor = fg;
            _btnBrowseFolder.BackColor = btnGlassBg;
            _btnBrowseFolder.IconColor = PanelTheme.Icon;
            _btnBrowseFolder.FlatAppearance.BorderColor = btnGlassBorder;
            _lblFileName.ForeColor = fg;
            _txtFileName.BackColor = boxBg;
            _txtFileName.ForeColor = fg;
            _lblExtAvi.ForeColor = fg;

            _grpAudio.ForeColor = themeBorder;
            _chkAudioLoopback.ForeColor = fg;
            _lblAudioMic.ForeColor = fg;
            _cmbAudioMic.BackColor = boxBg;
            _cmbAudioMic.ForeColor = fg;
            _btnRefreshAudio.BackColor = btnGlassBg;
            _btnRefreshAudio.IconColor = PanelTheme.Icon;
            _btnRefreshAudio.FlatAppearance.BorderColor = btnGlassBorder;
            _chkSeparateAudio.ForeColor = fg;
            PanelTheme.StyleButton(_btnAudioTracks);
            _btnVolumeMixer.BackColor = btnGlassBg;
            _btnVolumeMixer.ForeColor = fg;
            _btnVolumeMixer.IconColor = PanelTheme.Icon;
            _btnVolumeMixer.FlatAppearance.BorderColor = btnGlassBorder;
            _btnAudioDevices.BackColor = btnGlassBg;
            _btnAudioDevices.ForeColor = fg;
            _btnAudioDevices.IconColor = PanelTheme.Icon;
            _btnAudioDevices.FlatAppearance.BorderColor = btnGlassBorder;

            _grpVideo.ForeColor = themeBorder;
            _lblCaptureSource.ForeColor = fg;
            _cmbCaptureSource.BackColor = boxBg;
            _cmbCaptureSource.ForeColor = fg;
            _cmbTargetWindow.BackColor = boxBg;
            _cmbTargetWindow.ForeColor = fg;
            _btnRefreshWindows.BackColor = btnGlassBg;
            _btnRefreshWindows.IconColor = PanelTheme.Icon;
            _btnRefreshWindows.FlatAppearance.BorderColor = btnGlassBorder;

            _lblResolution.ForeColor = fg;
            _cmbResolution.BackColor = boxBg;
            _cmbResolution.ForeColor = fg;
            _lblQuality.ForeColor = fg;
            _cmbQuality.BackColor = boxBg;
            _cmbQuality.ForeColor = fg;

            _lblLocation.ForeColor = fg;
            _numX.BackColor = boxBg;
            _numX.ForeColor = fg;
            _numY.BackColor = boxBg;
            _numY.ForeColor = fg;
            _lblSize.ForeColor = fg;
            _numWidth.BackColor = boxBg;
            _numWidth.ForeColor = fg;
            _numHeight.BackColor = boxBg;
            _numHeight.ForeColor = fg;
            _chkCaptureCursor.ForeColor = fg;
            _chkMouseRadar.ForeColor = fg;
            _chkShowHud.ForeColor = fg;
            if (_chkMuteNotifications != null)
                _chkMuteNotifications.ForeColor = fg;

            UpdateDynamicControlColors();
        }
    }
}
