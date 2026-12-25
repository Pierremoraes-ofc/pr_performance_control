using Microsoft.Windows.Themes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using static Master.biblioteca;
using static Master.Sistemas;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Path = System.IO.Path;
using File = System.IO.File;
using MemoryStream = System.IO.MemoryStream;

namespace Master
{
    public partial class FormMenu : Form
    {
        private bool _dragging = false;
        private Point _dragCursor;
        private Point _dragForm;

        private Image? _logoWhite;
        private Image? _logoDark;
        private Master.Forms.ToolsSubmenuPopup? _toolsPopup;
        private Master.Forms.SystemSubmenuPopup? _systemPopup;
        private Master.Forms.DesktopSubmenuPopup? _desktopPopup;

        private Panel _panelMenuContainer = null!;
        private Panel _pnlScrollTrack = null!;
        private Panel _pnlScrollThumb = null!;
        private Control[] _menuItems = null!;
        private readonly FontAwesome.Sharp.IconButton _gameMonitorButton;
        private readonly Label _buildFooter = new() { TextAlign = ContentAlignment.MiddleCenter };
        private readonly Font _compactBuildFont = new("Source Code Pro", 6.5f);
        private static readonly string BuildVersion = typeof(FormMenu).Assembly.GetName().Version?.ToString() ?? Application.ProductVersion;
        private int _scrollOffset = 0;
        private bool _isDraggingThumb = false;
        private int _dragStartY;
        private int _dragStartThumbY;

        public Image? LogoImage => pictureBox1.Image;

        #region CONFIGURAÇÕES DO FORM MENU

        public FormMenu()
        {
            InitializeComponent();
            _gameMonitorButton = new FontAwesome.Sharp.IconButton
            {
                Dock = DockStyle.Top, Height = icon_system_info.Height, Text = "     MONITOR DE JOGO",
                FlatStyle = FlatStyle.Flat, IconChar = FontAwesome.Sharp.IconChar.ChartLine, IconSize = 20,
                ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleRight
            };
            _gameMonitorButton.FlatAppearance.BorderSize = 0;
            _gameMonitorButton.Click += (_, _) => Master.biblioteca._formSystem?.MenuSelect(
                SistemaMenu.GameMonitor, Master.Controls.GameMonitorControl.PageTitle);
            panel_menu_system.Controls.Add(_gameMonitorButton);
            panel_menu_system.Height += _gameMonitorButton.Height;
            var shortcuts = new FontAwesome.Sharp.IconButton
            {
                Dock = DockStyle.Top, Height = 30, Text = "TAREFAS E ATALHOS",
                IconChar = FontAwesome.Sharp.IconChar.ThLarge, IconSize = 20,
                ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 18, 0)
            };
            shortcuts.FlatAppearance.BorderSize = 0;
            shortcuts.Click += (_, _) => Master.biblioteca._formSystem?.MenuSelect(
                SistemaMenu.DesktopShortcuts, "Área de Trabalho - Tarefas e atalhos");
            panel_menu_desktop.Controls.Add(shortcuts);
            panel_menu_desktop.Controls.SetChildIndex(shortcuts,
                panel_menu_desktop.Controls.GetChildIndex(icon_desktop_extras) + 1);
            var layers = new FontAwesome.Sharp.IconButton
            {
                Dock = DockStyle.Top, Height = 30, Text = "CAMADAS",
                IconChar = FontAwesome.Sharp.IconChar.LayerGroup, IconSize = 20,
                ImageAlign = ContentAlignment.MiddleLeft, TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 18, 0)
            };
            layers.FlatAppearance.BorderSize = 0;
            layers.Click += (_, _) => Master.biblioteca._formSystem?.MenuSelect(
                SistemaMenu.DesktopLayers, "Área de Trabalho - Camadas");
            panel_menu_desktop.Controls.Add(layers);
            panel_menu_desktop.Controls.SetChildIndex(layers, panel_menu_desktop.Controls.GetChildIndex(icon_desktop_extras));
            panel_menu_desktop.Height += shortcuts.Height + layers.Height;
            EnsureLogosLoaded();
            if (Master.biblioteca.DayNight == 0 && _logoDark != null)
                pictureBox1.Image = _logoDark;
            else if (_logoWhite != null)
                pictureBox1.Image = _logoWhite;
        }

        private void EnsureLogosLoaded()
        {
            if (_logoWhite == null)
            {
                string[] whitePaths = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "logo_white.png"),
                    Path.Combine(Application.StartupPath, "Resources", "logo_white.png"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Resources", "logo_white.png")
                };

                foreach (var p in whitePaths)
                {
                    try
                    {
                        string fullPath = Path.GetFullPath(p);
                        if (File.Exists(fullPath))
                        {
                            byte[] bytes = File.ReadAllBytes(fullPath);
                            using var ms = new MemoryStream(bytes);
                            _logoWhite = new Bitmap(ms);
                            break;
                        }
                    }
                    catch { }
                }
            }

            if (_logoWhite == null && pictureBox1.Image != null)
            {
                _logoWhite = pictureBox1.Image;
            }

            if (_logoDark == null)
            {
                string[] possiblePaths = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "logo_dark.png"),
                    Path.Combine(Application.StartupPath, "Resources", "logo_dark.png"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Resources", "logo_dark.png")
                };

                foreach (var p in possiblePaths)
                {
                    try
                    {
                        string fullPath = Path.GetFullPath(p);
                        if (File.Exists(fullPath))
                        {
                            byte[] bytes = File.ReadAllBytes(fullPath);
                            using var ms = new MemoryStream(bytes);
                            _logoDark = new Bitmap(ms);
                            break;
                        }
                    }
                    catch { }
                }
            }
        }
        private void FormMenu_Load(object sender, EventArgs e)
        {
            _toolsPopup = new Master.Forms.ToolsSubmenuPopup();
            _toolsPopup.SetAnchorControl(icon_tools);
            icon_tools.MouseLeave += (s, ev) =>
            {
                if (Master.biblioteca.MenuSistema)
                    _toolsPopup?.StartCloseTimer();
            };

            _systemPopup = new Master.Forms.SystemSubmenuPopup();
            _systemPopup.SetAnchorControl(icon_system);
            icon_system.MouseLeave += (s, ev) =>
            {
                if (Master.biblioteca.MenuSistema)
                    _systemPopup?.StartCloseTimer();
            };

            _desktopPopup = new Master.Forms.DesktopSubmenuPopup();
            _desktopPopup.SetAnchorControl(icon_desktop);
            icon_desktop.MouseLeave += (s, ev) =>
            {
                if (Master.biblioteca.MenuSistema)
                    _desktopPopup?.StartCloseTimer();
            };

            InitializeMenuScroll();
            SizeMenu(Master.biblioteca.MenuSistema);
            this.ShowInTaskbar = false;
            this.Size = new Size(234, 430);

            Cfg_Style();                                        //  Atualiza paramatros de configuraçao
            Language();                                         //  Aplica o Idioma
        }
        private void FormMenu_Paint(object sender, PaintEventArgs e)
        {
            this.Region = null;
        }

        #endregion


        #region FUNÇÕES ESSENCIAIS

        private void InitializeMenuScroll()
        {
            _panelMenuContainer = new Panel
            {
                Location = new Point(0, 65),
                Size = new Size(this.Width, Math.Max(50, this.Height - 65 - 35)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.Transparent,
                AutoScroll = false
            };

            _pnlScrollTrack = new Panel
            {
                Width = 6,
                Height = _panelMenuContainer.Height,
                Location = new Point(_panelMenuContainer.Width - 6, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(32, 32, 32) : Color.FromArgb(215, 215, 215),
                Visible = false,
                Cursor = Cursors.Hand
            };

            _pnlScrollThumb = new Panel
            {
                Width = 6,
                Height = 35,
                Location = new Point(0, 0),
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(70, 70, 70) : Color.FromArgb(170, 170, 170),
                Cursor = Cursors.Hand
            };
            _pnlScrollTrack.Controls.Add(_pnlScrollThumb);

            if (panel1 != null) panel1.Visible = false;

            _menuItems = new Control[]
            {
                icon_home,
                icon_system,
                panel_menu_system,
                icon_tools,
                panel_menu_tools,
                icon_desktop,
                panel_menu_desktop,
                icon_profile,
                icon_setting
            };

            // Remove os botões de menu de this.Controls e transfere para _panelMenuContainer sem docking conflitante
            foreach (var c in _menuItems)
            {
                this.Controls.Remove(c);
                c.Dock = DockStyle.None;
                _panelMenuContainer.Controls.Add(c);
            }

            _panelMenuContainer.Controls.Add(_pnlScrollTrack);
            _pnlScrollTrack.BringToFront();

            this.Controls.Add(_panelMenuContainer);

            // Garante posicionamento exato de panelLogo e icon_setting
            panelLogo.Dock = DockStyle.None;
            panelLogo.Location = new Point(0, 0);
            panelLogo.Size = new Size(this.Width, 65);
            panelLogo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _buildFooter.AccessibleName = $"Build: {BuildVersion}";
            Controls.Add(_buildFooter);
            _buildFooter.BringToFront();
            Resize += (_, _) => LayoutBuildFooter();
            Disposed += (_, _) => _compactBuildFont.Dispose();
            LayoutBuildFooter();
            panelLogo.BringToFront();

            _panelMenuContainer.MouseWheel += OnMenuMouseWheel;
            AttachMouseWheelRecursive(_panelMenuContainer);

            WireScrollbarEvents();

            _panelMenuContainer.Resize += (s, e) => LayoutMenu();
            _panelMenuContainer.MouseDown += panelLogo_MouseDown;
            _panelMenuContainer.MouseMove += panelLogo_MouseMove;
            _panelMenuContainer.MouseUp += panelLogo_MouseUp;

            ApplyMenuPaddings(false);
            LayoutMenu();
        }

        private void LayoutBuildFooter()
        {
            if (_buildFooter.Parent == null) return;
            bool compact = Width <= 45;
            const int height = 35;
            _buildFooter.SetBounds(0, ClientSize.Height - height, ClientSize.Width, height);
            _buildFooter.Font = compact ? _compactBuildFont : Font;
            _buildFooter.Text = compact ? $"Build:\r\n{BuildVersion}" : $"Build: {BuildVersion}";
            _panelMenuContainer.Height = Math.Max(0, _buildFooter.Top - _panelMenuContainer.Top);
        }

        private void ApplyMenuPaddings(bool collapsed)
        {
            var allButtons = new Control[]
            {
                icon_home,
                icon_system,
                icon_system_info,
                _gameMonitorButton,
                icon_tools,
                icon_tools_colorpicker,
                icon_tools_screenrecorder,
                icon_desktop,
                icon_desktop_cpu,
                icon_desktop_gpu,
                icon_desktop_ram,
                icon_desktop_network,
                icon_desktop_disks,
                icon_desktop_usb,
                icon_desktop_motherboard,
                icon_desktop_extras,
                icon_profile,
                icon_setting
            };

            foreach (var b in allButtons)
            {
                int indent = b.Parent == panel_menu_system ? icon_system.IconSize + 1 :
                    b.Parent == panel_menu_tools ? icon_tools.IconSize + 1 :
                    b.Parent == panel_menu_desktop ? icon_desktop.IconSize + 1 : 0;
                b.Padding = collapsed ? Padding.Empty : new Padding(indent, 0, 18, 0);
            }
            foreach (Control item in panel_menu_desktop.Controls)
                item.Padding = collapsed ? Padding.Empty : new Padding(icon_desktop.IconSize + 1, 0, 18, 0);
        }

        private void AttachMouseWheelRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                c.MouseWheel -= OnMenuMouseWheel;
                c.MouseWheel += OnMenuMouseWheel;
                if (c.HasChildren)
                    AttachMouseWheelRecursive(c);
            }
        }

        private void WireScrollbarEvents()
        {
            _pnlScrollThumb.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _isDraggingThumb = true;
                    _dragStartY = Cursor.Position.Y;
                    _dragStartThumbY = _pnlScrollThumb.Top;
                }
            };

            _pnlScrollThumb.MouseMove += (s, e) =>
            {
                if (_isDraggingThumb && _menuItems != null)
                {
                    int diff = Cursor.Position.Y - _dragStartY;
                    int visibleH = _panelMenuContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int newThumbTop = Math.Clamp(_dragStartThumbY + diff, 0, maxThumbTop);

                    int totalH = 0;
                    foreach (var c in _menuItems)
                    {
                        if (c.Visible) totalH += c.Height;
                    }
                    int maxScroll = Math.Max(0, totalH - visibleH);

                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        LayoutMenu();
                    }
                }
            };

            _pnlScrollThumb.MouseUp += (s, e) => _isDraggingThumb = false;

            _pnlScrollTrack.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && _menuItems != null)
                {
                    int visibleH = _panelMenuContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int clickY = e.Y - (thumbH / 2);
                    int newThumbTop = Math.Clamp(clickY, 0, maxThumbTop);

                    int totalH = 0;
                    foreach (var c in _menuItems)
                    {
                        if (c.Visible) totalH += c.Height;
                    }
                    int maxScroll = Math.Max(0, totalH - visibleH);

                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        LayoutMenu();
                    }
                }
            };
        }

        private void OnMenuMouseWheel(object? sender, MouseEventArgs e)
        {
            if (_pnlScrollTrack == null || !_pnlScrollTrack.Visible || _menuItems == null) return;

            int visibleH = _panelMenuContainer.Height;
            int totalH = 0;
            foreach (var c in _menuItems)
            {
                if (c.Visible) totalH += c.Height;
            }

            int maxScroll = Math.Max(0, totalH - visibleH);
            if (maxScroll <= 0) return;

            int step = 35;
            if (e.Delta > 0)
                _scrollOffset = Math.Max(0, _scrollOffset - step);
            else
                _scrollOffset = Math.Min(maxScroll, _scrollOffset + step);

            LayoutMenu();
        }

        public void LayoutMenu()
        {
            if (_panelMenuContainer == null || _pnlScrollTrack == null || _menuItems == null) return;

            bool collapsed = Master.biblioteca.MenuSistema;
            int w = collapsed ? 35 : this.Width;
            int visibleH = _panelMenuContainer.Height;

            int totalH = 0;
            foreach (var c in _menuItems)
            {
                if (c.Visible)
                {
                    totalH += c.Height;
                }
            }

            int maxScroll = Math.Max(0, totalH - visibleH);
            if (collapsed || maxScroll <= 0)
            {
                _scrollOffset = 0;
                _pnlScrollTrack.Visible = false;
            }
            else
            {
                _scrollOffset = Math.Clamp(_scrollOffset, 0, maxScroll);
                _pnlScrollTrack.Visible = true;
                _pnlScrollTrack.Height = visibleH;
                _pnlScrollTrack.Left = _panelMenuContainer.Width - 6;

                int thumbH = Math.Max(28, (int)((float)visibleH / totalH * visibleH));
                _pnlScrollThumb.Height = thumbH;

                int maxThumbTop = visibleH - thumbH;
                if (maxThumbTop > 0 && maxScroll > 0)
                    _pnlScrollThumb.Top = (int)((float)_scrollOffset / maxScroll * maxThumbTop);
                else
                    _pnlScrollThumb.Top = 0;

                _pnlScrollTrack.BringToFront();
            }

            int y = -_scrollOffset;
            foreach (var c in _menuItems)
            {
                if (c.Visible)
                {
                    c.SetBounds(0, y, w, c.Height);
                    y += c.Height;
                }
                else
                {
                    c.SetBounds(0, -500, w, c.Height);
                }
            }
        }

        public void UpdateMenuScroll()
        {
            LayoutMenu();
        }

        public void hideSubmenu()
        {
            panel_menu_tools.Visible = false;
            panel_menu_system.Visible = false;
            panel_menu_desktop.Visible = false;
            LayoutMenu();
        }
        private void showSubmenu(Panel subMenu)
        {
            if (subMenu.Visible == false)
            {
                hideSubmenu();
                subMenu.Visible = true;
            }
            else
                subMenu.Visible = false;

            LayoutMenu();
        }
        public void SizeMenu(bool collapsed)
        {
            this.Width = collapsed ? 35 : 234;
            if (collapsed)
            {
                pictureBox1.Location = new Point(3, 18);
                pictureBox1.Size = new Size(28, 28);
                if (lblTitle != null) lblTitle.Visible = false;
                hideSubmenu();
            }
            else
            {
                pictureBox1.Location = new Point(6, 18);
                pictureBox1.Size = new Size(28, 28);
                if (lblTitle != null) lblTitle.Visible = true;
                HideToolsPopup();
                HideSystemPopup();
                HideDesktopPopup();
            }

            ApplyMenuPaddings(collapsed);

            if (_panelMenuContainer != null)
            {
                _panelMenuContainer.Width = this.Width;
                panelLogo.Width = this.Width;
                LayoutBuildFooter();
                LayoutMenu();
            }
        }

        #endregion

        #region     IDIOMA

        public void Language()
        {
            icon_home.Text = "     " + LanguageManager.Get("rato.menu.home").ToUpperInvariant();
            icon_system.Text = "     SISTEMA";
            icon_system_info.Text = "     INFORMAÇÕES";
            icon_tools.Text = "     " + LanguageManager.Get("rato.menu.tools").ToUpperInvariant();
            icon_tools_colorpicker.Text = "     " + LanguageManager.Get("rato.menu.colorpicker").ToUpperInvariant();
            icon_tools_screenrecorder.Text = "     " + LanguageManager.Get("rato.menu.screenrecorder").ToUpperInvariant();
            icon_desktop.Text = "     ÁREA DE TRABALHO";
            icon_desktop_cpu.Text = "     CPU";
            icon_desktop_gpu.Text = "     GPU";
            icon_desktop_ram.Text = "     RAM";
            icon_desktop_network.Text = "     REDE";
            icon_desktop_disks.Text = "     DISCOS";
            icon_desktop_usb.Text = "     USB";
            icon_desktop_motherboard.Text = "     MOTHERBOARD";
            icon_desktop_extras.Text = "     EXTRAS";
            icon_profile.Text = "     " + LanguageManager.Get("rato.menu.profile").ToUpperInvariant();
            icon_setting.Text = "     " + LanguageManager.Get("rato.menu.setting").ToUpperInvariant();
            ApplyMenuPaddings(this.Width <= 45);
            _toolsPopup?.ApplyLanguage();
            _systemPopup?.ApplyLanguage();
            _desktopPopup?.ApplyLanguage();
        }
        public void Cfg_Style()
        {
            EnsureLogosLoaded();

            if (_toolsPopup != null && !_toolsPopup.IsDisposed)
            {
                _toolsPopup.ApplyTheme(Master.biblioteca.DayNight == 1);
            }
            if (_systemPopup != null && !_systemPopup.IsDisposed)
            {
                _systemPopup.ApplyTheme(Master.biblioteca.DayNight == 1);
            }
            if (_desktopPopup != null && !_desktopPopup.IsDisposed)
            {
                _desktopPopup.ApplyTheme(Master.biblioteca.DayNight == 1);
            }

            var themedLogo = Master.Controls.PanelTheme.IsDark ? _logoWhite : _logoDark;
            if (themedLogo != null) pictureBox1.Image = themedLogo;
            Master.Controls.PanelTheme.Apply(this);
            if (_pnlScrollTrack != null) _pnlScrollTrack.BackColor = Master.Controls.PanelTheme.Surface;
            if (_pnlScrollThumb != null) _pnlScrollThumb.BackColor = Master.Controls.PanelTheme.Scrollbar;
        }

        #endregion

        public void ShowToolsPopup()
        {
            if (_toolsPopup == null || _toolsPopup.IsDisposed)
            {
                _toolsPopup = new Master.Forms.ToolsSubmenuPopup();
                _toolsPopup.SetAnchorControl(icon_tools);
            }

            Point pt = icon_tools.PointToScreen(new Point(icon_tools.Width + 1, 0));
            bool isDark = Master.biblioteca.DayNight == 1;
            _toolsPopup.ShowAt(pt, isDark, Master.biblioteca.borderColor);
        }

        public void HideToolsPopup()
        {
            _toolsPopup?.HidePopup();
        }

        public void ShowSystemPopup()
        {
            if (_systemPopup == null || _systemPopup.IsDisposed)
            {
                _systemPopup = new Master.Forms.SystemSubmenuPopup();
                _systemPopup.SetAnchorControl(icon_system);
            }

            Point pt = icon_system.PointToScreen(new Point(icon_system.Width + 1, 0));
            bool isDark = Master.biblioteca.DayNight == 1;
            _systemPopup.ShowAt(pt, isDark, Master.biblioteca.borderColor);
        }

        public void HideSystemPopup()
        {
            _systemPopup?.HidePopup();
        }

        public void ShowDesktopPopup()
        {
            if (_desktopPopup == null || _desktopPopup.IsDisposed)
            {
                _desktopPopup = new Master.Forms.DesktopSubmenuPopup();
                _desktopPopup.SetAnchorControl(icon_desktop);
            }

            Point pt = icon_desktop.PointToScreen(new Point(icon_desktop.Width + 1, 0));
            bool isDark = Master.biblioteca.DayNight == 1;
            _desktopPopup.ShowAt(pt, isDark, Master.biblioteca.borderColor);
        }

        public void HideDesktopPopup()
        {
            _desktopPopup?.HidePopup();
        }

        #region BOTOES DE MENU
        private void icon_home_Click(object sender, EventArgs e)
        {
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
            hideSubmenu();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.Dashboard, icon_home.Text);
        }
        private void icon_home_MouseHover(object sender, EventArgs e)
        {
            hideSubmenu();
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
        }
        private void icon_system_MouseHover(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                hideSubmenu();
                HideToolsPopup();
                HideDesktopPopup();
                ShowSystemPopup();
            }
            else
            {
                hideSubmenu();
                showSubmenu(panel_menu_system);
            }
        }
        private void icon_system_Click(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                HideToolsPopup();
                HideDesktopPopup();
                ShowSystemPopup();
            }
            else
            {
                showSubmenu(panel_menu_system);
            }
        }
        private void icon_system_info_Click(object sender, EventArgs e)
        {
            HideSystemPopup();
            HideToolsPopup();
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.SystemInfo, "INFORMAÇÕES DO SISTEMA");
        }
        private void icon_tools_MouseHover(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                hideSubmenu();
                HideSystemPopup();
                HideDesktopPopup();
                ShowToolsPopup();
            }
            else
            {
                hideSubmenu();
                showSubmenu(panel_menu_tools);
            }
        }
        private void icon_tools_Click(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                HideSystemPopup();
                HideDesktopPopup();
                ShowToolsPopup();
            }
            else
            {
                showSubmenu(panel_menu_tools);
            }
        }
        private void icon_tools_colorpicker_Click(object sender, EventArgs e)
        {
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.ColorPicker, "COLOR PICKER");
        }
        private void icon_tools_screenrecorder_Click(object sender, EventArgs e)
        {
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.ScreenRecorder, LanguageManager.Get("rato.screenrecorder.title").ToUpperInvariant());
        }

        private void icon_desktop_MouseHover(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                hideSubmenu();
                HideToolsPopup();
                HideSystemPopup();
                ShowDesktopPopup();
            }
            else
            {
                hideSubmenu();
                showSubmenu(panel_menu_desktop);
            }
        }

        private void icon_desktop_Click(object sender, EventArgs e)
        {
            if (Master.biblioteca.MenuSistema)
            {
                HideToolsPopup();
                HideSystemPopup();
                ShowDesktopPopup();
            }
            else
            {
                showSubmenu(panel_menu_desktop);
            }
        }

        private void icon_desktop_cpu_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopCpu, "ÁREA DE TRABALHO - CPU");
        }

        private void icon_desktop_gpu_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopGpu, "ÁREA DE TRABALHO - GPU");
        }

        private void icon_desktop_ram_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopRam, "ÁREA DE TRABALHO - RAM");
        }

        private void icon_desktop_network_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopNetwork, "ÁREA DE TRABALHO - REDE");
        }

        private void icon_desktop_disks_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopDisks, "ÁREA DE TRABALHO - DISCOS");
        }

        private void icon_desktop_usb_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopUsb, "ÁREA DE TRABALHO - USB");
        }

        private void icon_desktop_motherboard_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopMotherboard, "ÁREA DE TRABALHO - MOTHERBOARD");
        }

        private void icon_desktop_extras_Click(object sender, EventArgs e)
        {
            HideDesktopPopup();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.DesktopExtras, "ÁREA DE TRABALHO - EXTRAS");
        }

        private void icon_profile_MouseHover(object sender, EventArgs e)
        {
            hideSubmenu();
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
        }
        private void icon_profile_Click(object sender, EventArgs e)
        {
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
            hideSubmenu();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.Profile, icon_profile.Text);
        }
        private void icon_setting_Click(object sender, EventArgs e)
        {
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
            hideSubmenu();
            Master.biblioteca._formSystem?.MenuSelect(SistemaMenu.Settings, icon_setting.Text);
        }
        private void icon_setting_MouseHover(object sender, EventArgs e)
        {
            hideSubmenu();
            HideToolsPopup();
            HideSystemPopup();
            HideDesktopPopup();
        }

        #endregion

        private void panelLogo_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            _dragging = true;
            _dragCursor = Cursor.Position;
            _dragForm = DockManager.Master.Location;
        }

        private void panelLogo_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;

            Point diff = Point.Subtract(Cursor.Position, new Size(_dragCursor));
            DockManager.Master.Location = Point.Add(_dragForm, new Size(diff));
        }

        private void panelLogo_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }
    }
}
