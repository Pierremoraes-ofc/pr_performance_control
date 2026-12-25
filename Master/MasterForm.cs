using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Master.Models;
using Master.Services;
using static Master.biblioteca;
using static System.Windows.Forms.DataFormats;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Master
{
    public partial class MasterForm : Form
    {
        #region VARIAVEIS

        public static MasterForm FormMaster { get; private set; }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID_GLOBAL_REC = 9101;
        private const int HOTKEY_ID_GLOBAL_TOP = 9102;
        private const int WM_HOTKEY = 0x0312;
        private const int MOD_NONE = 0x0000;
        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;

        //  Controle do form
        private bool _dragging = false;
        private Point _dragCursor;
        private Point _dragForm;
        private int total;
        private Master.Forms.AuxiliaryTaskbarEditor? _taskbarEditor;
        private string? _taskbarEditorId;

        #endregion


        #region Config do FORM

        private void MasterForm_Paint(object sender, PaintEventArgs e)
        {
            var corners = Master.biblioteca.GetSelectedCorners(Master.biblioteca.MasterTopLeft, Master.biblioteca.MasterTopRight, Master.biblioteca.MasterBottomRight, Master.biblioteca.MasterBottomLeft);

            Master.biblioteca.FormRegionAndBorder(
                this,
                Master.biblioteca.MasterBorderRadius,
                e.Graphics,
                Master.biblioteca.borderColor,
                Master.biblioteca.MasterBorderSize,
                corners
            );

            //Master.biblioteca.FormRegionAndBorder(this, Master.biblioteca.MasterBorderRadius, e.Graphics, borderColor, Master.biblioteca.MasterBorderSize, RoundedCorners.TopRight | RoundedCorners.BottomLeft);
        }
        public MasterForm()
        {
            InitializeComponent();
            FormMaster = this;
            this.FormBorderStyle = FormBorderStyle.None;
            this.Padding = new Padding(Master.biblioteca.MasterBorderSize);

            this.SetStyle(ControlStyles.ResizeRedraw, true);
            this.DoubleBuffered = true;
        }
        private void MasterForm_Load(object sender, EventArgs e)
        {
            //  Configurações de idioma e carregamento de JSON
            AppPaths.EnsureDirectories();

            JsonConfigService.LoadAll();
            if (!string.IsNullOrWhiteSpace(JsonConfigService.Settings.Language))
            {
                Master.biblioteca.InputLanguage = JsonConfigService.Settings.Language;
            }
            if (JsonConfigService.Settings.DayNight >= 0)
            {
                Master.biblioteca.DayNight = JsonConfigService.Settings.DayNight;
            }
            if (JsonConfigService.Settings.Opacity > 0)
            {
                Master.biblioteca.MasterOpacity = JsonConfigService.Settings.Opacity;
            }
            if (JsonConfigService.Settings.SystemOpacity > 0)
            {
                Master.biblioteca.SystemOpacity = JsonConfigService.Settings.SystemOpacity;
            }
            if (JsonConfigService.Settings.BorderSize > 0)
            {
                Master.biblioteca.MasterBorderSize = JsonConfigService.Settings.BorderSize;
            }
            if (JsonConfigService.Settings.BorderRadius > 0)
            {
                Master.biblioteca.MasterBorderRadius = JsonConfigService.Settings.BorderRadius;
            }
            if (!string.IsNullOrEmpty(JsonConfigService.Settings.BorderColorHex))
            {
                try { Master.biblioteca.borderColor = ColorTranslator.FromHtml(JsonConfigService.Settings.BorderColorHex); } catch { }
            }
            if (!string.IsNullOrEmpty(JsonConfigService.Settings.BackgroundColorHex))
            {
                try { Master.biblioteca.BackgroundColor = ColorTranslator.FromHtml(JsonConfigService.Settings.BackgroundColorHex); } catch { }
            }
            Master.biblioteca.MasterTopLeft = JsonConfigService.Settings.TopLeft;
            Master.biblioteca.MasterTopRight = JsonConfigService.Settings.TopRight;
            Master.biblioteca.MasterBottomLeft = JsonConfigService.Settings.BottomLeft;
            Master.biblioteca.MasterBottomRight = JsonConfigService.Settings.BottomRight;
            LanguageManager.Load(Master.biblioteca.InputLanguage);

            Cfg_load();
            DockManager.SetMaster(this);
            int gap = 12;
            int menuW = Master.biblioteca.MenuSistema ? 35 : 234;
            int offsetSistemas = gap + menuW + gap;
            Master.biblioteca._formMenu = DockManager.Show<FormMenu>(gap, gap);
            Master.biblioteca._formSystem = DockManager.Show<Sistemas>(offsetSistemas, gap);
            SizeForm(Master.biblioteca.MenuSistema);

            ApplyLanguageAll();
            SetupTrayIcon();
            SetupTrayContextMenu();

            // Toast de boas-vindas no idioma ativo
            try
            {
                string welcomeTitle = LanguageManager.Get("rato.welcome.title");
                string welcomeMsg = LanguageManager.Get("rato.welcome.message");
                if (string.IsNullOrWhiteSpace(welcomeTitle) || welcomeTitle.StartsWith("rato.")) welcomeTitle = "Bem-vindo!";
                if (string.IsNullOrWhiteSpace(welcomeMsg) || welcomeMsg.StartsWith("rato.")) welcomeMsg = "Bem-vindo ao PR Performance Control!";
                Master.biblioteca.Notification("info", welcomeTitle, welcomeMsg);
            }
            catch { }

            if (JsonConfigService.Settings.EnableMouseRadar)
            {
                Master.Services.MouseRadarService.Start();
            }

            ReloadGlobalHotkeys();
        }

        public void ReloadGlobalHotkeys()
        {
            try
            {
                UnregisterHotKey(this.Handle, HOTKEY_ID_GLOBAL_REC);
                UnregisterHotKey(this.Handle, HOTKEY_ID_GLOBAL_TOP);

                ParseAndRegister(HOTKEY_ID_GLOBAL_REC, JsonConfigService.Settings.HotkeyRec);
                ParseAndRegister(HOTKEY_ID_GLOBAL_TOP, JsonConfigService.Settings.HotkeyAlwaysOnTop);
            }
            catch { }
        }

        private void ParseAndRegister(int id, string combo)
        {
            if (string.IsNullOrWhiteSpace(combo)) return;
            try
            {
                int mod = MOD_NONE;
                string[] parts = combo.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                string keyStr = parts[^1];

                for (int i = 0; i < parts.Length - 1; i++)
                {
                    string p = parts[i].ToLowerInvariant();
                    if (p.Contains("ctrl")) mod |= MOD_CONTROL;
                    else if (p.Contains("alt")) mod |= MOD_ALT;
                    else if (p.Contains("shift")) mod |= MOD_SHIFT;
                }

                if (Enum.TryParse<Keys>(keyStr, true, out var key))
                {
                    RegisterHotKey(this.Handle, id, mod, (int)key);
                }
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ID_GLOBAL_REC)
                {
                    Master.biblioteca._formSystem?.TriggerRecordingHotKey();
                }
                else if (id == HOTKEY_ID_GLOBAL_TOP)
                {
                    Master.biblioteca._formSystem?.TriggerTopHotKey();
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel) return;
            Master.biblioteca._formSystem?.ShutdownGameMonitor();
            DesktopWidgetVisibility.SetEnabled(false);
            try
            {
                UnregisterHotKey(this.Handle, HOTKEY_ID_GLOBAL_REC);
                UnregisterHotKey(this.Handle, HOTKEY_ID_GLOBAL_TOP);
            }
            catch { }
            Master.Services.MouseRadarService.Stop();
        }

        //  Movimentação do Form
        private void MasterForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            _dragging = true;
            _dragCursor = Cursor.Position;
            _dragForm = DockManager.Master.Location;
        }
        private void MasterForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;

            Point diff = Point.Subtract(Cursor.Position, new Size(_dragCursor));
            DockManager.Master.Location = Point.Add(_dragForm, new Size(diff));
        }
        private void MasterForm_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }
        private void MasterForm_LocationChanged(object sender, EventArgs e)
        {
            DockManager.SyncAll();
        }
        private void MasterForm_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Normal) DockManager.QueueForegroundGroup();
        }
        #endregion


        #region FUNÇÕES

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            DockManager.SyncAll();
        }
        public void RestaurarForm()
        {
            // Master

            this.WindowState = FormWindowState.Normal;
            this.Show();

            DockManager.ShowAll();
            if (_taskbarEditor != null)
            {
                DockManager.Hide<Master.Forms.DesktopHudEditorForm>();
                DockManager.Hide<Master.Forms.ScreenRecorderPreviewForm>();
            }

            Activate();
            DockManager.QueueForegroundGroup();
            notifyIcon1.Visible = false;
        }
        public void OcultarParaTray()
        {
            // Oculta o master
            DockManager.HideAll();
            this.Hide();


            notifyIcon1.Visible = true;
        }
        public void SizeForm(bool collapsed)
        {
            Master.biblioteca.MenuSistema = collapsed;
            bool previewOpen = Master.biblioteca.DockManager.IsVisible<Master.Forms.ScreenRecorderPreviewForm>();
            bool editorOpen = Master.biblioteca.DockManager.IsVisible<Master.Forms.DesktopHudEditorForm>() || _taskbarEditor != null;
            int gap = 12;
            int menuW = collapsed ? 35 : 234;
            int sistemasW = 520;
            int sideW = editorOpen ? 480 : 450;

            int offsetMenu = gap;
            int offsetSistemas = offsetMenu + menuW + gap;
            int offsetSide = offsetSistemas + sistemasW + gap;

            bool sideOpen = previewOpen || editorOpen;
            int totalW = sideOpen 
                ? (offsetSide + sideW + gap)
                : (offsetSistemas + sistemasW + gap);

            this.Width = totalW;
            this.Height = gap + 430 + gap; // 454

            Master.biblioteca._formMenu?.SizeMenu(collapsed);

            DockManager.UpdateOffset<FormMenu>(offsetMenu, gap);
            DockManager.UpdateOffset<Sistemas>(offsetSistemas, gap);

            if (previewOpen)
            {
                DockManager.UpdateOffset<Master.Forms.ScreenRecorderPreviewForm>(offsetSide, gap);
            }
            if (editorOpen)
            {
                DockManager.UpdateOffset<Master.Forms.DesktopHudEditorForm>(offsetSide, gap);
            }
            _taskbarEditor?.SetBounds(offsetSide, gap, Master.Forms.AuxiliaryTaskbarEditor.SideWidth, 430);

            SyncDesin();
            this.Invalidate();
        }

        public void SetPreviewVisible(bool visible)
        {
            if (visible) RemoveAuxiliaryTaskbarEditor();
            bool collapsed = Master.biblioteca.MenuSistema;
            int gap = 12;
            int menuW = collapsed ? 35 : 234;
            int sistemasW = 520;
            int previewW = 420;

            int offsetMenu = gap;
            int offsetSistemas = offsetMenu + menuW + gap;
            int offsetPreview = offsetSistemas + sistemasW + gap;

            DockManager.UpdateOffset<FormMenu>(offsetMenu, gap);
            DockManager.UpdateOffset<Sistemas>(offsetSistemas, gap);

            if (visible)
            {
                // Se o editor de HUD estiver aberto, fecha antes de abrir o preview
                if (Master.biblioteca.DockManager.IsVisible<Master.Forms.DesktopHudEditorForm>())
                {
                    DockManager.Hide<Master.Forms.DesktopHudEditorForm>();
                }

                var prevForm = DockManager.Show<Master.Forms.ScreenRecorderPreviewForm>(offsetPreview, gap);
                DockManager.UpdateOffset<Master.Forms.ScreenRecorderPreviewForm>(offsetPreview, gap);
                prevForm.OnCloseRequested = () =>
                {
                    SetPreviewVisible(false);
                    Master.biblioteca._formSystem?.SyncPreviewToggle(false);
                };
                prevForm.Cfg_Style();
                this.Width = offsetPreview + previewW + gap;
            }
            else
            {
                DockManager.Hide<Master.Forms.ScreenRecorderPreviewForm>();
                this.Width = _taskbarEditor == null ? offsetSistemas + sistemasW + gap :
                    offsetPreview + Master.Forms.AuxiliaryTaskbarEditor.SideWidth + gap;
            }

            this.Height = gap + 430 + gap; // 454
            SyncDesin();
            this.Invalidate();
        }

        public void SetWidgetEditorVisible(bool visible, HudWidgetConfig? config = null, Action? onSaved = null) =>
            SetHudEditorVisible(visible && config != null ? editor => editor.LoadConfig(config, onSaved ?? (() => { })) : null);

        internal void EditShortcutBarAppearance(ShortcutBarConfig bar, Action<ShortcutBarConfig> onSaved) =>
            SetHudEditorVisible(editor => editor.LoadShortcutBar(bar, onSaved));

        internal void EditDesktopCardAppearance(DesktopCardConfig card, Action<HudWidgetConfig> onSaved) =>
            SetHudEditorVisible(editor => editor.LoadDesktopCard(card, onSaved));

        internal void EditAuxiliaryTaskbar(AuxiliaryTaskbarConfig bar, Action<AuxiliaryTaskbarConfig> save)
        {
            if (!Visible || WindowState == FormWindowState.Minimized) RestaurarForm();
            if (_taskbarEditorId == bar.Id && _taskbarEditor != null)
            {
                Activate();
                _taskbarEditor.Focus();
                return;
            }
            RemoveAuxiliaryTaskbarEditor();
            DockManager.Hide<Master.Forms.DesktopHudEditorForm>();
            DockManager.Hide<Master.Forms.ScreenRecorderPreviewForm>();
            Master.biblioteca._formSystem?.SyncPreviewToggle(false);
            var editor = new Master.Forms.AuxiliaryTaskbarEditor(bar, draft =>
            {
                CloseAuxiliaryTaskbarEditor();
                save(draft);
            }, () => CloseAuxiliaryTaskbarEditor());
            _taskbarEditor = editor;
            _taskbarEditorId = bar.Id;
            Controls.Add(editor);
            SizeForm(Master.biblioteca.MenuSistema);
            var area = Screen.FromControl(this).WorkingArea;
            if (Right > area.Right) Left = Math.Max(area.Left, area.Right - Width);
            editor.BringToFront();
            Activate();
        }

        internal void CloseAuxiliaryTaskbarEditor(string? id = null)
        {
            if (_taskbarEditor == null || id != null && id != _taskbarEditorId) return;
            RemoveAuxiliaryTaskbarEditor();
            SizeForm(Master.biblioteca.MenuSistema);
        }

        private void RemoveAuxiliaryTaskbarEditor()
        {
            _taskbarEditor?.Dispose();
            _taskbarEditor = null;
            _taskbarEditorId = null;
        }

        private void SetHudEditorVisible(Action<Master.Forms.DesktopHudEditorForm>? configure)
        {
            RemoveAuxiliaryTaskbarEditor();
            bool collapsed = Master.biblioteca.MenuSistema;
            int gap = 12;
            int menuW = collapsed ? 35 : 234;
            int sistemasW = 520;
            int editorW = 480;

            int offsetMenu = gap;
            int offsetSistemas = offsetMenu + menuW + gap;
            int offsetEditor = offsetSistemas + sistemasW + gap;

            DockManager.UpdateOffset<FormMenu>(offsetMenu, gap);
            DockManager.UpdateOffset<Sistemas>(offsetSistemas, gap);

            if (configure != null)
            {
                // Se a pré-visualização de gravação estiver aberta, fecha
                if (Master.biblioteca.DockManager.IsVisible<Master.Forms.ScreenRecorderPreviewForm>())
                {
                    SetPreviewVisible(false);
                }

                var editorForm = DockManager.Show<Master.Forms.DesktopHudEditorForm>(offsetEditor, gap);
                DockManager.UpdateOffset<Master.Forms.DesktopHudEditorForm>(offsetEditor, gap);
                configure(editorForm);
                editorForm.OnCloseRequested = () =>
                {
                    SetWidgetEditorVisible(false);
                };
                editorForm.Cfg_Style();
                this.Width = offsetEditor + editorW + gap;
            }
            else
            {
                DockManager.Hide<Master.Forms.DesktopHudEditorForm>();
                this.Width = offsetSistemas + sistemasW + gap;
            }

            this.Height = gap + 430 + gap; // 454
            SyncDesin();
            this.Invalidate();
        }
        public void SyncDesin()
        {
            Language();
            this.Opacity = Master.biblioteca.MasterOpacity;
            this.BackColor = Master.biblioteca.BackgroundColor;
            this.Padding = new Padding(Master.biblioteca.MasterBorderSize); // importante!
            this.Invalidate();                      // 🔁 redesenha


            //  parametros de Menu
            if (Master.biblioteca._formMenu != null && !Master.biblioteca._formMenu.IsDisposed)
            {
                Master.biblioteca._formMenu.Opacity = Master.biblioteca.SystemOpacity;
                Master.biblioteca._formMenu?.Cfg_Style();
                Master.biblioteca._formMenu.Invalidate();
            }
            //  parametros de Sistemas
            if (Master.biblioteca._formSystem != null && !Master.biblioteca._formSystem.IsDisposed)
            {
                Master.biblioteca._formSystem.Opacity = Master.biblioteca.SystemOpacity;
                Master.biblioteca._formSystem?.Cfg_Style();
                Master.biblioteca._formSystem.Invalidate();
            }
            //  parametros de Preview
            var prevForm = Master.biblioteca.DockManager.Get<Master.Forms.ScreenRecorderPreviewForm>();
            if (prevForm != null && !prevForm.IsDisposed && prevForm.Visible)
            {
                prevForm.Opacity = Master.biblioteca.SystemOpacity;
                prevForm.Cfg_Style();
                prevForm.Invalidate();
            }

            var editor = Master.biblioteca.DockManager.Get<Master.Forms.DesktopHudEditorForm>();
            if (editor is { IsDisposed: false })
                editor.Cfg_Style();
            _taskbarEditor?.ApplyTheme();

            RefreshTrayMenu();
        }

        #endregion


        #region LOADS

        private void Cfg_load()
        {
            this.Text = Master.biblioteca.ProjectName;
            notifyIcon1.Text = Master.biblioteca.ProjectName;
        }
        #endregion


        #region SISTEMA DE IDIOMA

        public void ApplyLanguageAll()
        {
            Language();
            RefreshTrayMenu();

            Master.biblioteca._formMenu?.Language();
            Master.biblioteca._formSystem?.Language();
        }
        private void Language()
        {
            LanguageManager.Load(Master.biblioteca.InputLanguage);
            fecharToolStripMenuItem.Text = "  " + LanguageManager.Get("rato.context.fecharToolStripMenuItem");
            abrirToolStripMenuItem.Text = "  " + LanguageManager.Get("rato.context.abrirToolStripMenuItem");
        }

        #endregion


        #region OPÇOES DO MENU STRIP 
        //  MenuStrip Menu simples que fica quando o Form fica oculto no Tray!

        private ToolStripMenuItem ferramentasToolStripMenuItem = new ToolStripMenuItem();
        private ToolStripMenuItem colorPickerMenuItem = new ToolStripMenuItem();
        private ToolStripMenuItem itemColorPickerAtivar = new ToolStripMenuItem();
        private ToolStripMenuItem itemColorPickerDesativar = new ToolStripMenuItem();

        private ToolStripMenuItem gravadorMenuItem = new ToolStripMenuItem();
        private ToolStripMenuItem itemGravadorIniciar = new ToolStripMenuItem();
        private ToolStripMenuItem itemGravadorPausar = new ToolStripMenuItem();
        private ToolStripMenuItem itemGravadorPlay = new ToolStripMenuItem();
        private ToolStripMenuItem itemGravadorStop = new ToolStripMenuItem();

        private ToolStripMenuItem idiomaToolStripMenuItem = new ToolStripMenuItem();
        private ToolStripSeparator separatorTray = new ToolStripSeparator();

        private void SetupTrayIcon()
        {
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "app.ico");
                if (File.Exists(iconPath))
                {
                    var customIcon = new Icon(iconPath);
                    notifyIcon1.Icon = customIcon;
                    this.Icon = customIcon;
                }
                else if (Master.biblioteca._formMenu?.LogoImage is Bitmap bmp)
                {
                    IntPtr hIcon = bmp.GetHicon();
                    var customIcon = Icon.FromHandle(hIcon);
                    notifyIcon1.Icon = customIcon;
                    this.Icon = customIcon;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SetupTrayIcon] Erro ao carregar ícone: {ex.Message}");
            }
        }

        private void SetupTrayContextMenu()
        {
            // Eventos do Color Picker
            itemColorPickerAtivar.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.StartColorPicker();
                RefreshTrayMenu();
            };
            itemColorPickerDesativar.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.StopColorPicker();
                RefreshTrayMenu();
            };

            // Eventos do Gravador
            itemGravadorIniciar.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.StartRecording();
                RefreshTrayMenu();
            };
            itemGravadorPausar.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.PauseRecording();
                RefreshTrayMenu();
            };
            itemGravadorPlay.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.ResumeRecording();
                RefreshTrayMenu();
            };
            itemGravadorStop.Click += (s, e) =>
            {
                Master.biblioteca._formSystem?.StopRecording();
                RefreshTrayMenu();
            };

            SetupTrayActions();
            contextMenuStrip1.Opening += (s, e) => RefreshTrayMenu();
            RefreshTrayMenu();
        }

        public void RefreshTrayMenu()
        {
            Language();

            // 1. Ferramentas
            ferramentasToolStripMenuItem.Text = "  " + (LanguageManager.Get("rato.menu.tools") ?? "Ferramentas");

            // Submenu Color Picker
            bool isPickerActive = Master.biblioteca._formSystem?.IsColorPickerActive ?? false;
            string hotkeyCP = JsonConfigService.Settings.HotkeyColorPicker;
            if (string.IsNullOrWhiteSpace(hotkeyCP)) hotkeyCP = "Ctrl + X";

            colorPickerMenuItem.Text = isPickerActive ? "  Color Picker [Ativo]" : "  Color Picker";
            itemColorPickerAtivar.Text = isPickerActive ? "  ✓ Captura Ativa" : $"  Ativar Captura ({hotkeyCP})";
            itemColorPickerAtivar.Enabled = !isPickerActive;
            itemColorPickerDesativar.Text = "  Desativar Captura";
            itemColorPickerDesativar.Enabled = isPickerActive;

            colorPickerMenuItem.DropDownItems.Clear();
            colorPickerMenuItem.DropDownItems.Add(itemColorPickerAtivar);
            colorPickerMenuItem.DropDownItems.Add(itemColorPickerDesativar);

            // Submenu Gravador de Tela
            bool isRec = Master.biblioteca._formSystem?.IsRecording ?? false;
            bool isPaused = Master.biblioteca._formSystem?.IsRecordingPaused ?? false;
            string hotkeyRec = JsonConfigService.Settings.HotkeyRec;
            if (string.IsNullOrWhiteSpace(hotkeyRec)) hotkeyRec = "F7";
            string hotkeyStop = JsonConfigService.Settings.HotkeyStop;
            if (string.IsNullOrWhiteSpace(hotkeyStop)) hotkeyStop = "F8";

            itemGravadorIniciar.Text = $"  Iniciar Gravação ({hotkeyRec})";
            itemGravadorPausar.Text = "  Pausar Gravação";
            itemGravadorPlay.Text = "  Continuar Gravação (Play)";
            itemGravadorStop.Text = $"  Parar Gravação ({hotkeyStop})";

            if (!isRec)
            {
                gravadorMenuItem.Text = "  " + (LanguageManager.Get("rato.menu.screenrecorder") ?? "Gravador de Tela");
                itemGravadorIniciar.Enabled = true;
                itemGravadorPausar.Enabled = false;
                itemGravadorPlay.Enabled = false;
                itemGravadorStop.Enabled = false;
            }
            else if (isPaused)
            {
                gravadorMenuItem.Text = "  Gravador de Tela [Pausado]";
                itemGravadorIniciar.Enabled = false;
                itemGravadorPausar.Enabled = false;
                itemGravadorPlay.Enabled = true;
                itemGravadorStop.Enabled = true;
            }
            else
            {
                gravadorMenuItem.Text = "  Gravador de Tela [Gravando...]";
                itemGravadorIniciar.Enabled = false;
                itemGravadorPausar.Enabled = true;
                itemGravadorPlay.Enabled = false;
                itemGravadorStop.Enabled = true;
            }

            gravadorMenuItem.DropDownItems.Clear();
            gravadorMenuItem.DropDownItems.Add(itemGravadorIniciar);
            gravadorMenuItem.DropDownItems.Add(itemGravadorPausar);
            gravadorMenuItem.DropDownItems.Add(itemGravadorPlay);
            gravadorMenuItem.DropDownItems.Add(itemGravadorStop);

            ferramentasToolStripMenuItem.DropDownItems.Clear();
            ferramentasToolStripMenuItem.DropDownItems.Add(colorPickerMenuItem);
            ferramentasToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            ferramentasToolStripMenuItem.DropDownItems.Add(gravadorMenuItem);
            RefreshTrayActions();
            ferramentasToolStripMenuItem.DropDownItems.Add(_trayGame);

            // 2. Idioma
            idiomaToolStripMenuItem.Text = "  " + LanguageManager.Get("rato.context.language");

            idiomaToolStripMenuItem.DropDownItems.Clear();
            string[] langs = { "Portugues-BR", "English-USA", "Espanol-ES", "Francais-FR" };
            foreach (var lang in langs)
            {
                var item = new ToolStripMenuItem(lang)
                {
                    Checked = Master.biblioteca.InputLanguage.StartsWith(lang.Substring(0, 7), StringComparison.OrdinalIgnoreCase) ||
                              Master.biblioteca.InputLanguage.Equals(lang, StringComparison.OrdinalIgnoreCase)
                };
                string l = lang;
                item.Click += (s, e) =>
                {
                    Master.biblioteca.InputLanguage = l;
                    LanguageManager.Load(l);
                    JsonConfigService.Settings.Language = l;
                    JsonConfigService.SaveSettings();
                    ApplyLanguageAll();
                };
                idiomaToolStripMenuItem.DropDownItems.Add(item);
            }

            // 3. Montagem da raiz do Menu
            contextMenuStrip1.Items.Clear();
            contextMenuStrip1.Items.Add(ferramentasToolStripMenuItem);
            contextMenuStrip1.Items.Add(_trayProfiles);
            contextMenuStrip1.Items.Add(idiomaToolStripMenuItem);
            contextMenuStrip1.Items.Add(separatorTray);
            contextMenuStrip1.Items.Add(abrirToolStripMenuItem);
            contextMenuStrip1.Items.Add(fecharToolStripMenuItem);

            // 4. Renderizador temático unificado para eliminar fundo branco nos submenus
            bool isDark = Master.biblioteca.DayNight == 1;
            DarkMenuRenderer.ApplyTheme(contextMenuStrip1, isDark);
        }

        private void abrirToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RestaurarForm();
        }
        private void fecharToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        #endregion


    }
}
