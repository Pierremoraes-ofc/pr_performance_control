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
        private int _scrollOffset = 0;
        private bool _isDraggingThumb = false;
        private int _dragStartY;
        private int _dragStartThumbY;

        public Image? LogoImage => pictureBox1.Image;

        #region CONFIGURAÇÕES DO FORM MENU

        public FormMenu()
        {
            InitializeComponent();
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
                icon_profile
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

            icon_setting.Dock = DockStyle.None;
            icon_setting.Location = new Point(0, this.Height - 35);
            icon_setting.Size = new Size(this.Width, 35);
            icon_setting.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            panelLogo.BringToFront();
            icon_setting.BringToFront();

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

        private void ApplyMenuPaddings(bool collapsed)
        {
            var allButtons = new Control[]
            {
                icon_home,
                icon_system,
                icon_system_info,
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

            Padding pad = collapsed ? new Padding(0) : new Padding(0, 0, 18, 0);
            foreach (var b in allButtons)
            {
                if (b != null)
                {
                    b.Padding = pad;
                }
            }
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
                icon_setting.Width = this.Width;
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

            if (Master.biblioteca.DayNight == 0)
            {
                //  Tema Claro/Day
                if (_logoDark != null) pictureBox1.Image = _logoDark;

                Color bgLight = Color.FromArgb(224, 224, 224);
                Color fgLight = Color.Black;

                icon_home.IconColor = fgLight;
                icon_home.ForeColor = fgLight;
                icon_home.BackColor = bgLight;

                icon_system.IconColor = fgLight;
                icon_system.ForeColor = fgLight;
                icon_system.BackColor = bgLight;

                panel_menu_system.BackColor = Color.Silver;

                icon_system_info.IconColor = fgLight;
                icon_system_info.ForeColor = fgLight;
                icon_system_info.BackColor = Color.Silver;

                icon_tools.IconColor = fgLight;
                icon_tools.ForeColor = fgLight;
                icon_tools.BackColor = bgLight;

                panel_menu_tools.BackColor = Color.Silver;

                icon_tools_colorpicker.IconColor = fgLight;
                icon_tools_colorpicker.ForeColor = fgLight;
                icon_tools_colorpicker.BackColor = Color.Silver;

                icon_tools_screenrecorder.IconColor = fgLight;
                icon_tools_screenrecorder.ForeColor = fgLight;
                icon_tools_screenrecorder.BackColor = Color.Silver;

                icon_desktop.IconColor = fgLight;
                icon_desktop.ForeColor = fgLight;
                icon_desktop.BackColor = bgLight;

                panel_menu_desktop.BackColor = Color.Silver;

                var desktopBtnsLight = new[] { icon_desktop_cpu, icon_desktop_gpu, icon_desktop_ram, icon_desktop_network, icon_desktop_disks, icon_desktop_usb, icon_desktop_motherboard, icon_desktop_extras };
                foreach (var b in desktopBtnsLight)
                {
                    b.IconColor = fgLight;
                    b.ForeColor = fgLight;
                    b.BackColor = Color.Silver;
                }

                icon_profile.IconColor = fgLight;
                icon_profile.ForeColor = fgLight;
                icon_profile.BackColor = bgLight;

                icon_setting.IconColor = fgLight;
                icon_setting.ForeColor = fgLight;
                icon_setting.BackColor = bgLight;

                panel1.BackColor = Color.FromArgb(224, 224, 224);
                panelLogo.BackColor = Color.FromArgb(224, 224, 224);
                if (lblTitle != null) lblTitle.ForeColor = Color.Black;
                if (_pnlScrollTrack != null) _pnlScrollTrack.BackColor = Color.FromArgb(215, 215, 215);
                if (_pnlScrollThumb != null) _pnlScrollThumb.BackColor = Color.FromArgb(170, 170, 170);
            }
            if (Master.biblioteca.DayNight == 1)
            {
                //  Tema Escuro/Night
                if (_logoWhite != null) pictureBox1.Image = _logoWhite;

                Color bgDark = Color.FromArgb(40, 40, 40);
                Color fgDark = Color.White;

                if (lblTitle != null) lblTitle.ForeColor = Color.White;

                icon_home.IconColor = fgDark;
                icon_home.ForeColor = fgDark;
                icon_home.BackColor = bgDark;

                icon_system.IconColor = fgDark;
                icon_system.ForeColor = fgDark;
                icon_system.BackColor = bgDark;

                panel_menu_system.BackColor = Color.FromArgb(50, 50, 50);

                icon_system_info.IconColor = fgDark;
                icon_system_info.ForeColor = fgDark;
                icon_system_info.BackColor = Color.FromArgb(50, 50, 50);

                icon_tools.IconColor = fgDark;
                icon_tools.ForeColor = fgDark;
                icon_tools.BackColor = bgDark;

                panel_menu_tools.BackColor = Color.FromArgb(50, 50, 50);

                icon_tools_colorpicker.IconColor = fgDark;
                icon_tools_colorpicker.ForeColor = fgDark;
                icon_tools_colorpicker.BackColor = Color.FromArgb(50, 50, 50);

                icon_tools_screenrecorder.IconColor = fgDark;
                icon_tools_screenrecorder.ForeColor = fgDark;
                icon_tools_screenrecorder.BackColor = Color.FromArgb(50, 50, 50);

                icon_desktop.IconColor = fgDark;
                icon_desktop.ForeColor = fgDark;
                icon_desktop.BackColor = bgDark;

                panel_menu_desktop.BackColor = Color.FromArgb(50, 50, 50);

                var desktopBtnsDark = new[] { icon_desktop_cpu, icon_desktop_gpu, icon_desktop_ram, icon_desktop_network, icon_desktop_disks, icon_desktop_usb, icon_desktop_motherboard, icon_desktop_extras };
                foreach (var b in desktopBtnsDark)
                {
                    b.IconColor = fgDark;
                    b.ForeColor = fgDark;
                    b.BackColor = Color.FromArgb(50, 50, 50);
                }

                icon_profile.IconColor = fgDark;
                icon_profile.ForeColor = fgDark;
                icon_profile.BackColor = bgDark;

                icon_setting.IconColor = fgDark;
                icon_setting.ForeColor = fgDark;
                icon_setting.BackColor = bgDark;

                panel1.BackColor = Color.FromArgb(40, 40, 40);
                panelLogo.BackColor = Color.FromArgb(40, 40, 40);
                if (_pnlScrollTrack != null) _pnlScrollTrack.BackColor = Color.FromArgb(32, 32, 32);
                if (_pnlScrollThumb != null) _pnlScrollThumb.BackColor = Color.FromArgb(70, 70, 70);

            }
        }

        #endregion

        public void ShowToolsPopup()
        {
            if (_toolsPopup == null || _toolsPopup.IsDisposed)
            {
                _toolsPopup = new Master.Forms.ToolsSubmenuPopup();
                _toolsPopup.SetAnchorControl(icon_tools);
            }

            Point pt = icon_tools.PointToScreen(new Point(icon_tools.Width + 2, 0));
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

            Point pt = icon_system.PointToScreen(new Point(icon_system.Width + 2, 0));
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

            Point pt = icon_desktop.PointToScreen(new Point(icon_desktop.Width + 2, 0));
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
