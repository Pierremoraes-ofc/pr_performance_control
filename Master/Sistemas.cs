using Master.Actions;
using Master.Controls;
using Master.MouseSystem;
using Master.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using static Master.Actions.Ax;
using static Master.biblioteca;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Path = System.IO.Path;
using File = System.IO.File;
using Directory = System.IO.Directory;

namespace Master
{
    public partial class Sistemas : Form
    {
        #region VARIAVEIS

        //  Controle do form
        private bool _dragging = false;
        private Point _dragCursor;
        private Point _dragForm;

        Color BorderColor;
        Color BackgroundColor;

        private KeyCombinationNew currentCombination = new();
        private bool capturing = false;

        private ColorPickerControl? _colorPickerControl;
        private Panel? panel_ColorPicker;

        private ScreenRecorderControl? _screenRecorderControl;
        private Panel? panel_ScreenRecorder;

        private SystemInfoControl? _systemInfoControl;
        private Panel? panel_SystemInfo;

        private DesktopCategoryControl? _desktopCategoryControl;
        private Panel? panel_DesktopCategory;

        private ProfileControl? _profileControl;


        #endregion



        #region CONFIG DO FORM

        public Sistemas()
        {
            InitializeComponent();
        }
        private void Sistemas_Paint(object sender, PaintEventArgs e)
        {
            this.Region = null;
        }
        private void Sistemas_Load(object sender, EventArgs e)
        {
            panel_ColorPicker = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false
            };
            _colorPickerControl = new ColorPickerControl
            {
                Dock = DockStyle.Fill
            };
            panel_ColorPicker.Controls.Add(_colorPickerControl);
            this.Controls.Add(panel_ColorPicker);

            panel_ScreenRecorder = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false
            };
            _screenRecorderControl = new ScreenRecorderControl
            {
                Dock = DockStyle.Fill
            };
            panel_ScreenRecorder.Controls.Add(_screenRecorderControl);
            this.Controls.Add(panel_ScreenRecorder);

            panel_SystemInfo = new Panel
            {
                Location = new Point(0, 36),
                Size = new Size(520, 394),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Visible = false
            };
            _systemInfoControl = new SystemInfoControl
            {
                Dock = DockStyle.Fill
            };
            panel_SystemInfo.Controls.Add(_systemInfoControl);
            this.Controls.Add(panel_SystemInfo);

            panel_DesktopCategory = new Panel
            {
                Location = new Point(0, 36),
                Size = new Size(520, 394),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Visible = false
            };
            _desktopCategoryControl = new DesktopCategoryControl
            {
                Dock = DockStyle.Fill
            };
            panel_DesktopCategory.Controls.Add(_desktopCategoryControl);
            this.Controls.Add(panel_DesktopCategory);

            DesktopHudManager.Initialize();

            panel_Profile.Controls.Clear();
            _profileControl = new ProfileControl
            {
                Dock = DockStyle.Fill
            };
            _profileControl.OnProfileApplied += (profile) =>
            {
                _screenRecorderControl?.ApplySettings();
                _colorPickerControl?.RebuildHistoryUi();
                LoadStyle();
                MasterForm.FormMaster?.SyncDesin();
            };
            panel_Profile.Controls.Add(_profileControl);

            LoadStyle();                                        //  Visual e Configurações do Form
            LoadLanguages();

            AppPaths.EnsureDirectories();
            cmbLanguage.SelectedIndexChanged -= cmbLanguage_SelectedIndexChanged;
            cmbLanguage.BeginUpdate();
            cmbLanguage.Items.Clear();

            foreach (var lang in _languages)
                cmbLanguage.Items.Add(lang);

            cmbLanguage.EndUpdate();

            int langIdx = cmbLanguage.Items.IndexOf(Master.biblioteca.InputLanguage);
            if (langIdx >= 0)
                cmbLanguage.SelectedIndex = langIdx;
            else if (cmbLanguage.Items.Count > 0)
                cmbLanguage.SelectedIndex = 0;

            cmbLanguage.SelectedIndexChanged += cmbLanguage_SelectedIndexChanged;

            Language();                                         //  Aplica o Idioma
            Cfg_Style();                                        //  Carrega todo visual e configuraçao do sistema
            MakeDraggableRecursively(this);
        }

        #endregion


        #region MOVIMENTO DOS FORMS

        public void AttachDragHandler(Control control)
        {
            if (control == null) return;
            control.MouseDown -= panel_Settings_MouseDown;
            control.MouseMove -= panel_Settings_MouseMove;
            control.MouseUp -= panel_Settings_MouseUp;
            control.MouseDown += panel_Settings_MouseDown;
            control.MouseMove += panel_Settings_MouseMove;
            control.MouseUp += panel_Settings_MouseUp;
        }

        public void MakeDraggableRecursively(Control parent)
        {
            if (parent == null) return;

            // Não aplica arrasto a controles interativos de entrada, botões, scrollbars ou à área de trabalho do DesktopCategoryControl
            if (parent is System.Windows.Forms.Button || parent is TextBoxBase || parent is System.Windows.Forms.ComboBox ||
                parent is NumericUpDown || parent is System.Windows.Forms.TrackBar || parent is CheckBox ||
                parent is RadioButton || parent is System.Windows.Forms.ProgressBar || parent is ListBox ||
                parent is System.Windows.Forms.ListView || parent is System.Windows.Forms.TreeView || parent is DataGridView ||
                parent is DesktopCategoryControl ||
                string.Equals(parent.Tag?.ToString(), "NoDrag", StringComparison.OrdinalIgnoreCase) ||
                parent.Name == "_pnlScrollThumb" || parent.Name == "_pnlScrollTrack")
            {
                parent.MouseDown -= panel_Settings_MouseDown;
                parent.MouseMove -= panel_Settings_MouseMove;
                parent.MouseUp -= panel_Settings_MouseUp;
                return;
            }

            AttachDragHandler(parent);

            parent.ControlAdded -= Parent_ControlAdded;
            parent.ControlAdded += Parent_ControlAdded;

            foreach (Control child in parent.Controls)
            {
                MakeDraggableRecursively(child);
            }
        }

        private void Parent_ControlAdded(object? sender, ControlEventArgs e)
        {
            if (e.Control != null)
            {
                MakeDraggableRecursively(e.Control);
            }
        }

        private void panel_Settings_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;

            Point diff = Point.Subtract(Cursor.Position, new Size(_dragCursor));
            DockManager.Master.Location = Point.Add(_dragForm, new Size(diff));
        }
        private void panel_Settings_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            _dragging = true;
            _dragCursor = Cursor.Position;
            _dragForm = DockManager.Master.Location;
        }
        private void panel_Settings_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        #endregion


        #region MECANICA DO FORM

        public void Cfg_Style()
        {
            if (Master.biblioteca.DayNight == 0)
            {
                //  Tema Claro/Day
                label3.ForeColor = Color.Black;
                label_Title.ForeColor = Color.Black;

                icon_exit.IconColor = Color.Black;
                icon_exit.BackColor = Color.FromArgb(224, 224, 224);

                icon_eye_hide.IconColor = Color.Black;
                icon_eye_hide.BackColor = Color.FromArgb(224, 224, 224);

                icon_menu_h.IconColor = Color.Black;
                icon_menu_h.BackColor = Color.FromArgb(224, 224, 224);

                icon_menu_v.IconColor = Color.Black;
                icon_menu_v.BackColor = Color.FromArgb(224, 224, 224);

                icon_minimize.IconColor = Color.Black;
                icon_minimize.BackColor = Color.FromArgb(224, 224, 224);

                icon_night.IconColor = Color.Black;
                icon_night.BackColor = Color.FromArgb(224, 224, 224);

                icon_day.IconColor = Color.Black;
                icon_day.BackColor = Color.FromArgb(224, 224, 224);

                panel_mini_menu.BackColor = Color.FromArgb(224, 224, 224);

                //  Menu Dashboard
                panel_Dashboard.BackColor = Color.FromArgb(224, 224, 224);

                //  Menu Setting
                panel_Settings.BackColor = Color.FromArgb(224, 224, 224);

                //  Menu Profile
                panel_Profile.BackColor = Color.FromArgb(224, 224, 224);

                //  Controles do Painel Configurações no Tema Claro
                label_start_system.ForeColor = Color.Black;
                label_language.ForeColor = Color.Black;
                label_config_visual.ForeColor = Color.Black;
                label_system_opacity.ForeColor = Color.Black;
                label_percet_opacity.ForeColor = Color.Black;
                label_bg_opacity.ForeColor = Color.Black;
                label_percent_bg_opacity.ForeColor = Color.Black;
                label_border_size.ForeColor = Color.Black;
                label_percent_border_size.ForeColor = Color.Black;
                label_border_radius.ForeColor = Color.Black;
                label_percent_border_radius.ForeColor = Color.Black;
                label_color_style.ForeColor = Color.Black;
                label_border_style.ForeColor = Color.Black;
                button_background_color.ForeColor = Color.Black;
                button_background_color.FlatAppearance.BorderColor = Color.DarkGray;
                button_border_color.ForeColor = Color.Black;
                button_border_color.FlatAppearance.BorderColor = Color.DarkGray;
                checkBox_start_system.ForeColor = Color.Black;
                chkTopLeft.ForeColor = Color.Black;
                chkTopRight.ForeColor = Color.Black;
                chkBottomLeft.ForeColor = Color.Black;
                chkBottomRight.ForeColor = Color.Black;
                cmbLanguage.BackColor = Color.White;
                cmbLanguage.ForeColor = Color.Black;
            }
            if (Master.biblioteca.DayNight == 1)
            {
                //  Tema Escuro/Night

                //  MiniMenu
                label3.ForeColor = Color.White;
                label_Title.ForeColor = Color.White;

                icon_exit.IconColor = Color.White;
                icon_exit.BackColor = Color.FromArgb(40, 40, 40);

                icon_eye_hide.IconColor = Color.White;
                icon_eye_hide.BackColor = Color.FromArgb(40, 40, 40);

                icon_menu_h.IconColor = Color.White;
                icon_menu_h.BackColor = Color.FromArgb(40, 40, 40);

                icon_menu_v.IconColor = Color.White;
                icon_menu_v.BackColor = Color.FromArgb(40, 40, 40);

                icon_minimize.IconColor = Color.White;
                icon_minimize.BackColor = Color.FromArgb(40, 40, 40);

                icon_night.IconColor = Color.White;
                icon_night.BackColor = Color.FromArgb(40, 40, 40);

                icon_day.IconColor = Color.White;
                icon_day.BackColor = Color.FromArgb(40, 40, 40);

                panel_mini_menu.BackColor = Color.FromArgb(40, 40, 40);

                //  Menu Dashboard
                panel_Dashboard.BackColor = Color.FromArgb(40, 40, 40);

                //  Menu Setting
                panel_Settings.BackColor = Color.FromArgb(40, 40, 40);

                //  Menu Profile
                panel_Profile.BackColor = Color.FromArgb(40, 40, 40);

                //  Controles do Painel Configurações no Tema Escuro
                label_start_system.ForeColor = Color.White;
                label_language.ForeColor = Color.White;
                label_config_visual.ForeColor = Color.White;
                label_system_opacity.ForeColor = Color.White;
                label_percet_opacity.ForeColor = Color.White;
                label_bg_opacity.ForeColor = Color.White;
                label_percent_bg_opacity.ForeColor = Color.White;
                label_border_size.ForeColor = Color.White;
                label_percent_border_size.ForeColor = Color.White;
                label_border_radius.ForeColor = Color.White;
                label_percent_border_radius.ForeColor = Color.White;
                label_color_style.ForeColor = Color.White;
                label_border_style.ForeColor = Color.White;
                button_background_color.ForeColor = Color.White;
                button_background_color.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
                button_border_color.ForeColor = Color.White;
                button_border_color.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
                checkBox_start_system.ForeColor = Color.White;
                chkTopLeft.ForeColor = Color.White;
                chkTopRight.ForeColor = Color.White;
                chkBottomLeft.ForeColor = Color.White;
                chkBottomRight.ForeColor = Color.White;
                cmbLanguage.BackColor = Color.FromArgb(40, 40, 40);
                cmbLanguage.ForeColor = Color.White;
            }

            label_system_opacity.BringToFront();
            label_percet_opacity.BringToFront();
            label_bg_opacity.BringToFront();
            label_percent_bg_opacity.BringToFront();
            label_border_size.BringToFront();
            label_percent_border_size.BringToFront();
            label_border_radius.BringToFront();
            label_percent_border_radius.BringToFront();

            _colorPickerControl?.ApplyTheme(Master.biblioteca.DayNight == 1);
            _screenRecorderControl?.ApplyTheme(Master.biblioteca.DayNight == 1);
            _profileControl?.ApplyTheme(Master.biblioteca.DayNight == 1);
            _systemInfoControl?.ApplyTheme(Master.biblioteca.DayNight == 1);
            _desktopCategoryControl?.ApplyTheme();
        }
        public void LoadStyle()
        {
            //  Form
            this.Size = new Size(520, 430);
            this.ShowInTaskbar = false;

            //  Mini Menu
            icon_menu_v.Visible = true;
            icon_menu_v.Location = new Point(421, 7);
            icon_menu_h.Visible = false;
            icon_menu_h.Location = new Point(421, 7);
            icon_day.Visible = true;
            icon_day.Location = new Point(395, 7);
            icon_night.Visible = false;
            icon_night.Location = new Point(395, 7);

            //  Panels Menus
            panel_Dashboard.Dock = DockStyle.Fill;
            panel_Settings.Dock = DockStyle.Fill;
            panel_Profile.Dock = DockStyle.Fill;
            if (panel_ColorPicker != null)
            {
                panel_ColorPicker.Dock = DockStyle.Fill;
                panel_ColorPicker.Visible = false;
            }
            if (panel_ScreenRecorder != null)
            {
                panel_ScreenRecorder.Dock = DockStyle.Fill;
                panel_ScreenRecorder.Visible = false;
            }
            if (panel_SystemInfo != null)
            {
                panel_SystemInfo.Location = new Point(0, 36);
                panel_SystemInfo.Size = new Size(520, 394);
                panel_SystemInfo.Visible = false;
            }

            panel_Dashboard.Visible = true;
            panel_Settings.Visible = false;
            panel_Profile.Visible = false;

            //  Setting 
            //Pictures do Border e Background color
            pic_border_form.BackColor = Master.biblioteca.borderColor;
            pic_background_form.BackColor = Master.biblioteca.BackgroundColor;
            //  border size
            trackBar_border_size.Value = Master.biblioteca.MasterBorderSize;
            label_percent_border_size.Text = $"{trackBar_border_size.Value}%";
            //  opacidade do sistema (Menu e Telas)
            trackBar_opacityForm.Value = Math.Max(10, Math.Min(100, (int)Math.Round(Master.biblioteca.SystemOpacity * 100)));
            label_percet_opacity.Text = $"{trackBar_opacityForm.Value}%";
            //  opacidade do background (fundo MasterForm)
            trackBar_bgOpacity.Value = Math.Max(10, Math.Min(100, (int)Math.Round(Master.biblioteca.MasterOpacity * 100)));
            label_percent_bg_opacity.Text = $"{trackBar_bgOpacity.Value}%";
            //  Arredondamento das bordas
            trackBar_border_radius.Value = Master.biblioteca.MasterBorderRadius;
            label_percent_border_radius.Text = $"{trackBar_border_radius.Value}%";
            //  Checks das bordas
            chkTopLeft.Checked = Master.biblioteca.MasterTopLeft;
            chkTopRight.Checked = Master.biblioteca.MasterTopRight;
            chkBottomLeft.Checked = Master.biblioteca.MasterBottomLeft;
            chkBottomRight.Checked = Master.biblioteca.MasterBottomRight;

            //  Configurações do mouse
            trackBar_dpi_control.Value = (int)Math.Round(Master.biblioteca.MasterDPI * 100);
            label_dpi_control_percent.Text = $"{(int)Math.Round(Master.biblioteca.MasterDPI * 20)}%";

            if (Master.biblioteca.DayNight == 0)
            {
                //  dia/claro
                Master.biblioteca.DayNight = 0;
                MasterForm.FormMaster?.SyncDesin();
                icon_day.Visible = false;
                icon_night.Visible = true;
            }
            if (Master.biblioteca.DayNight == 1)
            {
                //  noite/escuro
                Master.biblioteca.DayNight = 1;
                MasterForm.FormMaster?.SyncDesin();
                icon_day.Visible = true;
                icon_night.Visible = false;
            }

        }
        private void ColapsMenu(bool collapsed)
        {
            if (collapsed)
            {
                icon_menu_h.Visible = true;
                icon_menu_v.Visible = false;
            }
            else
            {
                icon_menu_h.Visible = false;
                icon_menu_v.Visible = true;
            }
        }
        private void hideSubmenu()
        {
            panel_Dashboard.Visible = false;
            panel_Settings.Visible = false;
            panel_Profile.Visible = false;
            if (panel_ColorPicker != null)
                panel_ColorPicker.Visible = false;
            if (panel_ScreenRecorder != null)
                panel_ScreenRecorder.Visible = false;
            if (panel_SystemInfo != null)
                panel_SystemInfo.Visible = false;
            if (panel_DesktopCategory != null)
                panel_DesktopCategory.Visible = false;
        }
        public void MenuSelect(SistemaMenu menu, string title)
        {
            hideSubmenu();

            if (menu != SistemaMenu.ScreenRecorder)
            {
                MasterForm.FormMaster?.SetPreviewVisible(false);
            }
            MasterForm.FormMaster?.SetWidgetEditorVisible(false);

            switch (menu)
            {
                case SistemaMenu.Dashboard:
                    panel_Dashboard.Visible = true;
                    break;

                case SistemaMenu.Settings:
                    panel_Settings.Visible = true;
                    break;

                case SistemaMenu.Profile:
                    panel_Profile.Visible = true;
                    _profileControl?.RefreshProfileList();
                    break;

                case SistemaMenu.Tools:
                case SistemaMenu.ColorPicker:
                    if (panel_ColorPicker != null)
                        panel_ColorPicker.Visible = true;
                    break;

                case SistemaMenu.ScreenRecorder:
                    if (panel_ScreenRecorder != null)
                        panel_ScreenRecorder.Visible = true;
                    MasterForm.FormMaster?.SetPreviewVisible(true);
                    _screenRecorderControl?.OnNavigatedTo();
                    break;

                case SistemaMenu.SystemInfo:
                    if (panel_SystemInfo != null)
                    {
                        panel_SystemInfo.Location = new Point(0, 36);
                        panel_SystemInfo.Size = new Size(520, 394);
                        panel_SystemInfo.Visible = true;
                        panel_SystemInfo.BringToFront();
                    }
                    _systemInfoControl?.BringToFront();
                    _systemInfoControl?.OnNavigatedTo();
                    break;

                case SistemaMenu.Desktop:
                case SistemaMenu.DesktopCpu:
                case SistemaMenu.DesktopGpu:
                case SistemaMenu.DesktopRam:
                case SistemaMenu.DesktopNetwork:
                case SistemaMenu.DesktopWifi:
                case SistemaMenu.DesktopEthernet:
                case SistemaMenu.DesktopDisks:
                case SistemaMenu.DesktopUsb:
                case SistemaMenu.DesktopMotherboard:
                case SistemaMenu.DesktopExtras:
                    string cat = "CPU";
                    switch (menu)
                    {
                        case SistemaMenu.DesktopCpu: cat = "CPU"; break;
                        case SistemaMenu.DesktopGpu: cat = "GPU"; break;
                        case SistemaMenu.DesktopRam: cat = "RAM"; break;
                        case SistemaMenu.DesktopNetwork:
                        case SistemaMenu.DesktopWifi:
                        case SistemaMenu.DesktopEthernet: cat = "REDE"; break;
                        case SistemaMenu.DesktopDisks: cat = "Discos"; break;
                        case SistemaMenu.DesktopUsb: cat = "USB"; break;
                        case SistemaMenu.DesktopMotherboard: cat = "Motherboard"; break;
                        case SistemaMenu.DesktopExtras: cat = "Extras"; break;
                    }
                    if (panel_DesktopCategory != null)
                    {
                        panel_DesktopCategory.Location = new Point(0, 36);
                        panel_DesktopCategory.Size = new Size(520, 394);
                        panel_DesktopCategory.Visible = true;
                        panel_DesktopCategory.BringToFront();
                    }
                    _desktopCategoryControl?.LoadCategory(cat);
                    _desktopCategoryControl?.BringToFront();
                    break;
                default:
                    break;
            }

            label3.Text = "";
            label3.Visible = false;
            label_Title.Text = title.Trim().ToUpperInvariant();
            label_Title.Left = 12;

            MakeDraggableRecursively(this);
        }

        #endregion


        #region SISTEMA DE IDIOMA

        private List<string> _languages = new();
        private void LoadLanguages()
        {
            _languages.Clear();

            AppPaths.EnsureDirectories();

            if (!Directory.Exists(AppPaths.Language))
                return;

            var files = Directory.GetFiles(
                AppPaths.Language, "*.json");

            foreach (var file in files)
            {
                string name =
                    Path.GetFileNameWithoutExtension(file);

                _languages.Add(name);
            }
        }
        public void Language()
        {
            //  BARRA DE MENU
            label_Title.Text = "     " + LanguageManager.Get("rato.menu.home");

            //  MENU SETTING
            label_language.Text = LanguageManager.Get("rato.setting.label_language");
            checkBox_start_system.Text = LanguageManager.Get("rato.setting.checkBox_start_system");
            button_background_color.Text = LanguageManager.Get("rato.setting.button_background_color");
            button_border_color.Text = LanguageManager.Get("rato.setting.button_border_color");
            label_system_opacity.Text = LanguageManager.Get("rato.setting.label_system_opacity");
            label_bg_opacity.Text = LanguageManager.Get("rato.setting.label_bg_opacity");
            label_border_size.Text = LanguageManager.Get("rato.setting.label_border_size");
            label_border_radius.Text = LanguageManager.Get("rato.setting.label_border_radius");
            label_border_style.Text = LanguageManager.Get("rato.setting.label_border_style");
            chkTopLeft.Text = LanguageManager.Get("rato.setting.chkTopLeft");
            chkTopRight.Text = LanguageManager.Get("rato.setting.chkTopRight");
            chkBottomRight.Text = LanguageManager.Get("rato.setting.chkBottomRight");
            chkBottomLeft.Text = LanguageManager.Get("rato.setting.chkBottomLeft");
            label_color_style.Text = LanguageManager.Get("rato.setting.label_color_style");
            label_start_system.Text = LanguageManager.Get("rato.setting.label_start_system");
            label_config_visual.Text = LanguageManager.Get("rato.setting.label_config_visual");

            label3.Text = "";
            label3.Visible = false;
            _colorPickerControl?.ApplyLanguage();
            _screenRecorderControl?.ApplyLanguage();
            _profileControl?.ApplyLanguage();
        }

        #endregion


        #region MENU

        private void icon_exit_Click(object sender, EventArgs e)
        {

            Application.Exit();
        }
        private void icon_minimize_Click(object sender, EventArgs e)
        {
            Application.OpenForms["MasterForm"].WindowState = FormWindowState.Minimized;
        }
        private void icon_eye_hide_Click(object sender, EventArgs e)
        {
            MasterForm.FormMaster?.OcultarParaTray();
        }
        private void icon_menu_h_Click(object sender, EventArgs e)
        {
            MasterForm.FormMaster?.SizeForm(false);
            ColapsMenu(false);
        }
        private void icon_menu_v_Click(object sender, EventArgs e)
        {
            MasterForm.FormMaster?.SizeForm(true);
            ColapsMenu(true);
        }
        private void icon_night_Click(object sender, EventArgs e)
        {
            Master.biblioteca.DayNight = 1;
            JsonConfigService.Settings.DayNight = 1;
            JsonConfigService.SaveSettings();
            MasterForm.FormMaster?.SyncDesin();
            icon_day.Visible = true;
            icon_night.Visible = false;
        }
        private void icon_day_Click(object sender, EventArgs e)
        {
            Master.biblioteca.DayNight = 0;
            JsonConfigService.Settings.DayNight = 0;
            JsonConfigService.SaveSettings();
            MasterForm.FormMaster?.SyncDesin();
            icon_day.Visible = false;
            icon_night.Visible = true;
        }

        #endregion


        #region BOTOES DO PAINEL SETTINGS

        private void checkBox_start_system_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_start_system.Checked)
                StartupManager.Enable();
            else
                StartupManager.Disable();
        }
        private void button_border_color_Click(object sender, EventArgs e)
        {
            colorDialog1.AllowFullOpen = true;
            colorDialog1.FullOpen = true;
            colorDialog1.AnyColor = true;

            // cor inicial = cor atual do form
            colorDialog1.Color = BorderColor;

            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                BorderColor = colorDialog1.Color;
                pic_border_form.BackColor = BorderColor;
                Master.biblioteca.borderColor = BorderColor;
                MasterForm.FormMaster?.SyncDesin();
            }
        }
        private void button_background_color_Click(object sender, EventArgs e)
        {
            colorDialog1.AllowFullOpen = true;
            colorDialog1.FullOpen = true;
            colorDialog1.AnyColor = true;

            // cor inicial = cor atual do form
            colorDialog1.Color = BackgroundColor;

            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                BackgroundColor = colorDialog1.Color;
                pic_background_form.BackColor = BackgroundColor;
                Master.biblioteca.BackgroundColor = BackgroundColor;
                MasterForm.FormMaster?.SyncDesin();
            }
        }

        private void chkTopLeft_CheckedChanged(object sender, EventArgs e)
        {
            Master.biblioteca.MasterTopLeft = chkTopLeft.Checked;
            MasterForm.FormMaster?.SyncDesin();
        }
        private void chkTopRight_CheckedChanged(object sender, EventArgs e)
        {
            Master.biblioteca.MasterTopRight = chkTopRight.Checked;
            MasterForm.FormMaster?.SyncDesin();
        }
        private void chkBottomRight_CheckedChanged(object sender, EventArgs e)
        {
            Master.biblioteca.MasterBottomRight = chkBottomRight.Checked;
            MasterForm.FormMaster?.SyncDesin();
        }
        private void chkBottomLeft_CheckedChanged(object sender, EventArgs e)
        {
            Master.biblioteca.MasterBottomLeft = chkBottomLeft.Checked;
            MasterForm.FormMaster?.SyncDesin();
        }

        private void trackBar_opacityForm_Scroll(object sender, EventArgs e)
        {
            float val = Math.Max(0.1f, (float)(trackBar_opacityForm.Value / 100.0));
            Master.biblioteca.SystemOpacity = val;
            label_percet_opacity.Text = $"{trackBar_opacityForm.Value}%";
            JsonConfigService.Settings.SystemOpacity = val;
            JsonConfigService.SaveSettings();
            MasterForm.FormMaster?.SyncDesin();
        }

        private void trackBar_bgOpacity_Scroll(object sender, EventArgs e)
        {
            float val = Math.Max(0.1f, (float)(trackBar_bgOpacity.Value / 100.0));
            Master.biblioteca.MasterOpacity = val;
            label_percent_bg_opacity.Text = $"{trackBar_bgOpacity.Value}%";
            JsonConfigService.Settings.Opacity = val;
            JsonConfigService.SaveSettings();
            MasterForm.FormMaster?.SyncDesin();
        }
        private void trackBar_border_size_Scroll(object sender, EventArgs e)
        {
            Master.biblioteca.MasterBorderSize = trackBar_border_size.Value;
            label_percent_border_size.Text = $"{trackBar_border_size.Value}%";
            MasterForm.FormMaster?.SyncDesin();
        }
        private void trackBar_border_radius_Scroll(object sender, EventArgs e)
        {
            Master.biblioteca.MasterBorderRadius = trackBar_border_radius.Value;
            label_percent_border_radius.Text = $"{trackBar_border_radius.Value}%";
            MasterForm.FormMaster?.SyncDesin();
        }

        private void cmbLanguage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbLanguage.SelectedItem == null)
                return;

            string selectedLang = cmbLanguage.SelectedItem.ToString();
            Master.biblioteca.InputLanguage = selectedLang;
            LanguageManager.Load(selectedLang);

            JsonConfigService.Settings.Language = selectedLang;
            JsonConfigService.SaveSettings();

            MasterForm.FormMaster?.ApplyLanguageAll();
        }

        #endregion

        #region DEBUGGER

        private void DetectMice()
        {
            var mice = MouseDetector.GetMice();

            foreach (var mouse in mice)
            {
                Console.WriteLine("Nome: " + mouse.Name);
                Console.WriteLine("VID: " + mouse.VID);
                Console.WriteLine("PID: " + mouse.PID);
                Console.WriteLine("Handle: " + mouse.Handle);
                Console.WriteLine("--------------------");
            }
        }


        #endregion

        #region MOUSE SETTING

        private void trackBar_dpi_control_Scroll(object sender, EventArgs e)
        {
            Master.biblioteca.MasterDPI = trackBar_dpi_control.Value / 10f;
            label_dpi_control_percent.Text = $"{(int)Math.Round(Master.biblioteca.MasterDPI * 20)}%";
            MouseDpiScaler.SetMultiplier(Master.biblioteca.MasterDPI);
        }

        #endregion

        #region FUNÇÕES IMPORTANTES

        private void IniciarCaptura()
        {
            capturing = true;

            // limpa combinação anterior
            currentCombination = new KeyCombinationNew();

            // limpa texto
            textbox_right_button_action_combination.Clear();

            textbox_right_button_action_combination.Text = "Pressione as teclas...";

            textbox_right_button_action_combination.SelectionStart = textbox_right_button_action_combination.Text.Length;
        }

        #endregion

        public class ButtonRemapConfig
        {
            public KeyN MasterKey;

            public ActionType ActionType;

            public KeyN Key;

            public KeyN[] Combination;

            public EdicionOpciones? Command;

            public bool BlockOriginal;
        }

        public ButtonRemapConfig GetRightButtonConfig()
        {
            var config = new ButtonRemapConfig();

            // MASTER KEY
            config.MasterKey =
                (KeyN)combobox_right_button_master.SelectedItem;

            // TYPE
            config.ActionType =
                (ActionType)combobox_right_button_configuration.SelectedIndex;

            config.BlockOriginal =
                checkbox_right_button.Checked;

            switch (config.ActionType)
            {
                case ActionType.Key:

                    config.Key =
                        (KeyN)combobox_right_button_action.SelectedItem;

                    break;


                case ActionType.KeyCombination:

                    config.Combination =
                        ParseCombination(
                            textbox_right_button_action_combination.Text);

                    break;


                case ActionType.Command:

                    var cmd =
                        GetCommand(
                            combobox_right_button_action.SelectedIndex);

                    if (cmd.HasValue)
                        config.Command = cmd.Value;

                    break;
            }

            return config;
        }
        public static KeyN[] ParseCombination(string text)
        {
            string[] parts = text.Split('+');

            List<KeyN> keys = new List<KeyN>();

            foreach (string part in parts)
            {
                string key = part.Trim().ToUpper();

                if (Enum.TryParse<KeyN>(key, out var result))
                    keys.Add(result);
            }

            return keys.ToArray();
        }

        public static EdicionOpciones? GetCommand(int index)
        {
            if (index <= 0) return null;

            return (EdicionOpciones)(index - 1);
        }
        private void combobox_right_button_configuration_SelectedIndexChanged(object sender, EventArgs e)
        {
            ActionType type = (ActionType)combobox_right_button_configuration.SelectedIndex;

            combobox_right_button_action.Items.Clear();

            switch (type)
            {
                case ActionType.None:

                    combobox_right_button_action.Enabled = false;
                    textbox_right_button_action_combination.Enabled = false;

                    break;


                case ActionType.Key:

                    combobox_right_button_action.Enabled = true;
                    textbox_right_button_action_combination.Enabled = false;

                    foreach (KeyN key in Enum.GetValues(typeof(KeyN)))
                        combobox_right_button_action.Items.Add(key);

                    break;


                case ActionType.Command:

                    combobox_right_button_action.Enabled = true;
                    textbox_right_button_action_combination.Enabled = false;

                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.none"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.copy"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.paste"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.cut"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.undo"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.remake"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.new"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.save"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.openfile"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.selectall"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.search"));
                    combobox_right_button_action.Items.Add(LanguageManager.Get("rato.mouseconfig.actionbutton.print"));

                    combobox_right_button_action.SelectedIndex = 0;

                    break;


                case ActionType.KeyCombination:

                    combobox_right_button_action.Enabled = false;
                    textbox_right_button_action_combination.Enabled = true;

                    break;
            }
        }

        private void combobox_right_button_action_SelectedIndexChanged(object sender, EventArgs e)
        {
            if ((ActionType)combobox_right_button_configuration.SelectedIndex == ActionType.Key)
            {
                KeyN key = (KeyN)combobox_right_button_action.SelectedItem;


            }
        }

        private void checkbox_right_button_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_start_system.Checked)
                Master.biblioteca.MasterWinAction = true;
            else
                Master.biblioteca.MasterWinAction = false;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Ax.Executar(currentCombination);
        }
        private void textbox_right_button_action_combination_Enter(object sender, EventArgs e)
        {
            IniciarCaptura();
        }
        private void textbox_right_button_action_combination_KeyDown(object sender, KeyEventArgs e)
        {
            if (!capturing) return;

            e.SuppressKeyPress = true;
            e.Handled = true;

            KeyN key = (KeyN)e.KeyCode;

            if (!currentCombination.Keys.Contains(key))
                currentCombination.Keys.Add(key);

            textbox_right_button_action_combination.Text = currentCombination.ToString();
        }
        private void textbox_right_button_action_combination_KeyUp(object sender, KeyEventArgs e)
        {
            capturing = false;
        }
        private void textbox_right_button_action_combination_Leave(object sender, EventArgs e)
        {
            capturing = false;
        }
        private void textbox_right_button_action_combination_MouseDown(object sender, MouseEventArgs e)
        {
            IniciarCaptura();
        }

        public void TriggerRecordingHotKey()
        {
            _screenRecorderControl?.ToggleRecording();
        }

        public void TriggerTopHotKey()
        {
            _screenRecorderControl?.ToggleAlwaysOnTop();
        }

        public void SyncPreviewToggle(bool isVisible)
        {
            _screenRecorderControl?.UpdatePreviewButtonState(isVisible);
        }

        // Métodos de Acesso Direto para Menu de Contexto (Tray) e Atalhos
        public bool IsColorPickerActive => _colorPickerControl?.IsPickerActive ?? false;
        public void StartColorPicker() => _colorPickerControl?.StartPicker();
        public void StopColorPicker() => _colorPickerControl?.StopPicker();
        public void ToggleColorPicker() => _colorPickerControl?.TogglePicker();

        public bool IsRecording => _screenRecorderControl?.IsRecording ?? false;
        public bool IsRecordingPaused => _screenRecorderControl?.IsPaused ?? false;
        public void StartRecording() => _screenRecorderControl?.StartRecording();
        public void StopRecording() => _screenRecorderControl?.StopRecording();
        public void PauseRecording() => _screenRecorderControl?.PauseRecording();
        public void ResumeRecording() => _screenRecorderControl?.ResumeRecording();

    }
}
