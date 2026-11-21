using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Forms;
using Master.Models;
using Master.Services;

namespace Master.Controls
{
    public class DesktopCategoryControl : UserControl
    {
        private string _category = "CPU";

        // Seletor de Abas no Topo: 0 = Presets Rápidos, 1 = Construtor de Gráficos, 2 = Widgets Criados
        private int _activeTab = 0;
        private Panel _pnlTabBar = null!;
        private Button _btnTabPresets = null!;
        private Button _btnTabBuilder = null!;
        private Button _btnTabWidgets = null!;

        // Custom Slim Scrollbar e Contêineres
        private Panel _pnlScrollContainer = null!;
        private Panel _pnlContent = null!;
        private Panel _pnlScrollTrack = null!;
        private Panel _pnlScrollThumb = null!;
        private int _scrollOffset = 0;
        private bool _isDraggingThumb = false;
        private int _dragStartY;
        private int _dragStartThumbY;

        // 1. Presets GroupBox (Auto-expansível sem scroll interno)
        private GroupBox _grpPresets = null!;
        private FlowLayoutPanel _flpPresetButtons = null!;

        // 2. Blueprint Builder GroupBox (Sensores Personalizados)
        private GroupBox _grpCustomBuilder = null!;
        private TextBox _txtCustomTitle = null!;
        private Button _btnBuildMerged = null!;
        private Button _btnBuildIndividual = null!;
        private Button _btnBuildConky = null!;
        private Label _lblSelectedCount = null!;
        private FlowLayoutPanel _pnlShortcuts = null!;
        private FlowLayoutPanel _flpSensorGrid = null!;
        private readonly List<CheckBox> _sensorCheckboxes = new();

        // 3. Widgets Criados GroupBox
        private GroupBox _grpWidgets = null!;
        private FlowLayoutPanel _flpWidgetsList = null!;

        public DesktopCategoryControl()
        {
            this.DoubleBuffered = true;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(40, 40, 40);

            // 1. Contêiner Principal de Rolagem Customizada (Sem scrollbar nativa)
            _pnlScrollContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = false,
                BackColor = Color.FromArgb(40, 40, 40),
                Tag = "NoDrag"
            };

            // Painel Interno de Conteúdo
            _pnlContent = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(_pnlScrollContainer.Width, 500),
                BackColor = Color.Transparent,
                Tag = "NoDrag"
            };
            _pnlScrollContainer.Controls.Add(_pnlContent);

            // Scrollbar Slim (Mesmo design e tema do FormMenu)
            _pnlScrollTrack = new Panel
            {
                Name = "_pnlScrollTrack",
                Tag = "NoDrag",
                Width = 8,
                Height = _pnlScrollContainer.Height,
                Location = new Point(_pnlScrollContainer.Width - 8, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(32, 32, 32) : Color.FromArgb(215, 215, 215),
                Visible = false,
                Cursor = Cursors.Hand
            };

            _pnlScrollThumb = new Panel
            {
                Name = "_pnlScrollThumb",
                Tag = "NoDrag",
                Width = 8,
                Height = 40,
                Location = new Point(0, 0),
                BackColor = Master.biblioteca.DayNight == 1 ? Color.FromArgb(70, 70, 70) : Color.FromArgb(170, 170, 170),
                Cursor = Cursors.Hand
            };
            _pnlScrollTrack.Controls.Add(_pnlScrollThumb);
            _pnlScrollContainer.Controls.Add(_pnlScrollTrack);
            _pnlScrollTrack.BringToFront();

            this.Controls.Add(_pnlScrollContainer);

            // 0. Barra Seletora de Abas no Topo (Presets, Construtor, Widgets Criados)
            _pnlTabBar = new Panel
            {
                Location = new Point(10, 8),
                Size = new Size(490, 34),
                BackColor = Color.Transparent,
                Tag = "NoDrag"
            };

            _btnTabPresets = CreateTabButton("⚡ Presets Rápidos", 0);
            _btnTabBuilder = CreateTabButton("🛠️ Construtor de Gráficos", 1);
            _btnTabWidgets = CreateTabButton("📋 Widgets Criados", 2);

            _pnlTabBar.Controls.Add(_btnTabPresets);
            _pnlTabBar.Controls.Add(_btnTabBuilder);
            _pnlTabBar.Controls.Add(_btnTabWidgets);
            _pnlContent.Controls.Add(_pnlTabBar);

            // A. Presets Rápidos (Auto-expansível sem scroll interno)
            _grpPresets = new GroupBox
            {
                Text = "Presets Rápidos em 1 Clique (Mesclagem Inteligente)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Master.biblioteca.borderColor,
                Location = new Point(12, 8),
                Size = new Size(490, 80),
                BackColor = Color.Transparent
            };

            _flpPresetButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 20, 6, 6),
                WrapContents = true,
                Tag = "NoDrag"
            };
            _grpPresets.Controls.Add(_flpPresetButtons);
            _pnlContent.Controls.Add(_grpPresets);

            // B. Construtor de Bloco / Blueprint de Sensores (Personalizado)
            InitializeCustomBuilder();
            _pnlContent.Controls.Add(_grpCustomBuilder);

            // C. Widgets Criados no Desktop
            _grpWidgets = new GroupBox
            {
                Text = "Widgets Criados no Desktop (Arraste para posicionar)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Master.biblioteca.borderColor,
                Size = new Size(490, 220),
                BackColor = Color.Transparent
            };

            _flpWidgetsList = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = false,
                Padding = new Padding(6),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Tag = "NoDrag"
            };
            _grpWidgets.Controls.Add(_flpWidgetsList);
            _pnlContent.Controls.Add(_grpWidgets);

            // Eventos de Scroll e MouseWheel
            WireCustomScrollEvents();

            _pnlScrollContainer.Resize += (s, e) => Relayout();
            Relayout();
        }

        private void WireCustomScrollEvents()
        {
            _pnlScrollThumb.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _isDraggingThumb = true;
                    _dragStartY = Cursor.Position.Y;
                    _dragStartThumbY = _pnlScrollThumb.Top;
                    _pnlScrollThumb.Capture = true;
                }
            };

            _pnlScrollThumb.MouseMove += (s, e) =>
            {
                if (_isDraggingThumb)
                {
                    int delta = Cursor.Position.Y - _dragStartY;
                    int visibleH = _pnlScrollContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int newThumbTop = Math.Clamp(_dragStartThumbY + delta, 0, maxThumbTop);

                    _pnlScrollThumb.Top = newThumbTop;

                    int totalH = _pnlContent.Height;
                    int maxScroll = Math.Max(0, totalH - visibleH);
                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _pnlContent.Top = -_scrollOffset;
                    }
                }
            };

            _pnlScrollThumb.MouseUp += (s, e) =>
            {
                _isDraggingThumb = false;
                _pnlScrollThumb.Capture = false;
            };

            _pnlScrollThumb.MouseCaptureChanged += (s, e) =>
            {
                if (!_pnlScrollThumb.Capture)
                    _isDraggingThumb = false;
            };

            _pnlScrollTrack.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    int visibleH = _pnlScrollContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int clickY = e.Y - (thumbH / 2);
                    int newThumbTop = Math.Clamp(clickY, 0, maxThumbTop);

                    int totalH = _pnlContent.Height;
                    int maxScroll = Math.Max(0, totalH - visibleH);

                    if (maxThumbTop > 0 && maxScroll > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _pnlScrollThumb.Top = newThumbTop;
                        _pnlContent.Top = -_scrollOffset;
                    }

                    _isDraggingThumb = true;
                    _dragStartY = Cursor.Position.Y;
                    _dragStartThumbY = _pnlScrollThumb.Top;
                    _pnlScrollThumb.Capture = true;
                }
            };

            _pnlScrollTrack.MouseUp += (s, e) =>
            {
                _isDraggingThumb = false;
                _pnlScrollThumb.Capture = false;
            };

            _pnlScrollContainer.MouseWheel += OnScrollContainerMouseWheel;
            AttachMouseWheelRecursive(_pnlContent);
        }

        private void AttachMouseWheelRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                c.MouseWheel -= OnScrollContainerMouseWheel;
                c.MouseWheel += OnScrollContainerMouseWheel;
                if (c.HasChildren)
                {
                    AttachMouseWheelRecursive(c);
                }
            }
        }

        private void OnScrollContainerMouseWheel(object? sender, MouseEventArgs e)
        {
            if (_pnlScrollTrack == null || !_pnlScrollTrack.Visible) return;

            int visibleH = _pnlScrollContainer.Height;
            int totalH = _pnlContent.Height;
            int maxScroll = Math.Max(0, totalH - visibleH);
            if (maxScroll <= 0) return;

            int step = 45;
            if (e.Delta > 0)
                _scrollOffset = Math.Max(0, _scrollOffset - step);
            else
                _scrollOffset = Math.Min(maxScroll, _scrollOffset + step);

            UpdateScrollbarPosition();
        }

        private void UpdateScrollbarPosition()
        {
            int visibleH = _pnlScrollContainer.Height;
            int totalH = _pnlContent.Height;
            int maxScroll = Math.Max(0, totalH - visibleH);

            if (maxScroll <= 0)
            {
                _scrollOffset = 0;
                _pnlContent.Top = 0;
                _pnlScrollTrack.Visible = false;
                return;
            }

            _scrollOffset = Math.Clamp(_scrollOffset, 0, maxScroll);
            _pnlContent.Top = -_scrollOffset;

            _pnlScrollTrack.Visible = true;
            _pnlScrollTrack.Height = visibleH;
            _pnlScrollTrack.Left = _pnlScrollContainer.Width - 8;

            int thumbH = Math.Max(30, (int)((float)visibleH / totalH * visibleH));
            _pnlScrollThumb.Height = thumbH;

            int maxThumbTop = visibleH - thumbH;
            if (maxThumbTop > 0 && maxScroll > 0)
                _pnlScrollThumb.Top = (int)((float)_scrollOffset / maxScroll * maxThumbTop);
            else
                _pnlScrollThumb.Top = 0;

            _pnlScrollTrack.BringToFront();
        }

        private Button CreateTabButton(string text, int tabIdx)
        {
            var btn = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                ForeColor = Color.LightGray,
                BackColor = Color.FromArgb(48, 48, 52),
                Tag = "NoDrag"
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
            btn.Click += (s, e) => SwitchTab(tabIdx);
            return btn;
        }

        public void SwitchTab(int tabIdx)
        {
            _activeTab = Math.Clamp(tabIdx, 0, 2);
            UpdateTabButtonsStyle();
            Relayout();
        }

        private void UpdateTabButtonsStyle()
        {
            Color activeBg = Master.biblioteca.borderColor;
            Color inactiveBg = Master.biblioteca.DayNight == 1 ? Color.FromArgb(48, 48, 52) : Color.FromArgb(210, 210, 215);
            Color activeFg = Color.White;
            Color inactiveFg = Master.biblioteca.DayNight == 1 ? Color.LightGray : Color.FromArgb(60, 60, 60);

            if (_btnTabPresets != null)
            {
                _btnTabPresets.BackColor = (_activeTab == 0) ? activeBg : inactiveBg;
                _btnTabPresets.ForeColor = (_activeTab == 0) ? activeFg : inactiveFg;
                _btnTabPresets.Font = new Font("Segoe UI", 8.5f, (_activeTab == 0) ? FontStyle.Bold : FontStyle.Regular);
            }

            if (_btnTabBuilder != null)
            {
                _btnTabBuilder.BackColor = (_activeTab == 1) ? activeBg : inactiveBg;
                _btnTabBuilder.ForeColor = (_activeTab == 1) ? activeFg : inactiveFg;
                _btnTabBuilder.Font = new Font("Segoe UI", 8.5f, (_activeTab == 1) ? FontStyle.Bold : FontStyle.Regular);
            }

            if (_btnTabWidgets != null)
            {
                _btnTabWidgets.BackColor = (_activeTab == 2) ? activeBg : inactiveBg;
                _btnTabWidgets.ForeColor = (_activeTab == 2) ? activeFg : inactiveFg;
                _btnTabWidgets.Font = new Font("Segoe UI", 8.5f, (_activeTab == 2) ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void InitializeCustomBuilder()
        {
            _grpCustomBuilder = new GroupBox
            {
                Text = "Construtor de Gráficos (Blueprint de Sensores)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Master.biblioteca.borderColor,
                Size = new Size(490, 215),
                BackColor = Color.Transparent
            };

            // Painel Superior de Criação (Linha 1: Título | Linha 2: 3 Botões de Ação Perfeitamente Proporcionais)
            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 66,
                Padding = new Padding(6, 4, 6, 4)
            };

            var lblTitle = new Label
            {
                Text = "Nome do Bloco:",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Location = new Point(6, 8),
                AutoSize = true
            };
            pnlTopBar.Controls.Add(lblTitle);

            _txtCustomTitle = new TextBox
            {
                Text = "CPU Personalizada",
                Location = new Point(108, 6),
                Width = 340,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f),
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlTopBar.Controls.Add(_txtCustomTitle);

            _btnBuildMerged = new Button
            {
                Text = "🚀 Criar Gráfico",
                Location = new Point(6, 34),
                Size = new Size(130, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(0, 120, 60)
            };
            _btnBuildMerged.FlatAppearance.BorderSize = 1;
            _btnBuildMerged.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
            _btnBuildMerged.Click += (s, e) =>
            {
                var selected = GetSelectedSensorIds();
                if (selected.Count == 0)
                {
                    MessageBox.Show("Selecione pelo menos um sensor abaixo para criar o gráfico.", "PR Performance", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DesktopHudManager.CreateCustomWidget(_txtCustomTitle.Text, _category, selected);
                RefreshWidgetsList();
                SwitchTab(2);
            };
            pnlTopBar.Controls.Add(_btnBuildMerged);

            _btnBuildIndividual = new Button
            {
                Text = "🧩 1 p/ Sensor",
                Location = new Point(142, 34),
                Size = new Size(130, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                ForeColor = Color.LightGray,
                BackColor = Color.FromArgb(55, 55, 55)
            };
            _btnBuildIndividual.FlatAppearance.BorderSize = 1;
            _btnBuildIndividual.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
            _btnBuildIndividual.Click += (s, e) =>
            {
                var selected = GetSelectedSensorIds();
                if (selected.Count == 0)
                {
                    MessageBox.Show("Selecione pelo menos um sensor abaixo para criar os gráficos individuais.", "PR Performance", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DesktopHudManager.CreateIndividualWidgetsForSensors(_category, selected);
                RefreshWidgetsList();
                SwitchTab(2);
            };
            pnlTopBar.Controls.Add(_btnBuildIndividual);

            _btnBuildConky = new Button
            {
                Text = "📝 Tabela Conky",
                Location = new Point(278, 34),
                Size = new Size(130, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(0, 110, 150)
            };
            _btnBuildConky.FlatAppearance.BorderSize = 1;
            _btnBuildConky.FlatAppearance.BorderColor = Color.FromArgb(0, 170, 220);
            _btnBuildConky.Click += (s, e) =>
            {
                var selected = GetSelectedSensorIds();
                if (selected.Count == 0)
                {
                    MessageBox.Show("Selecione pelo menos um sensor abaixo para criar a tabela de texto Conky.", "PR Performance", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DesktopHudManager.CreateCustomWidget(_txtCustomTitle.Text, _category, selected, HudGraphStyle.TextTableConky);
                RefreshWidgetsList();
                SwitchTab(2);
            };
            pnlTopBar.Controls.Add(_btnBuildConky);

            Action layoutTopBar = () =>
            {
                int availW = pnlTopBar.ClientSize.Width;
                if (availW <= 50) return;

                int rightMargin = 12;
                _txtCustomTitle.Width = Math.Max(100, availW - 108 - rightMargin);

                int startX = 6;
                int gap = 6;
                int totalBtnW = availW - startX - rightMargin - (2 * gap);
                int btnW = Math.Max(70, totalBtnW / 3);

                _btnBuildMerged.SetBounds(startX, 34, btnW, 26);
                _btnBuildIndividual.SetBounds(startX + btnW + gap, 34, btnW, 26);
                int conkyW = Math.Max(70, availW - rightMargin - (startX + 2 * (btnW + gap)));
                _btnBuildConky.SetBounds(startX + 2 * (btnW + gap), 34, conkyW, 26);
            };

            pnlTopBar.Resize += (s, e) => layoutTopBar();
            layoutTopBar();

            _pnlShortcuts = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(4, 2, 4, 2),
                WrapContents = false,
                AutoScroll = false
            };

            // Grade de Sensores Auto-expansível (exatamente como os Presets Rápidos)
            _flpSensorGrid = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoScroll = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 4, 6, 8),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Tag = "NoDrag"
            };

            _grpCustomBuilder.Controls.Add(_flpSensorGrid);
            _grpCustomBuilder.Controls.Add(_pnlShortcuts);
            _grpCustomBuilder.Controls.Add(pnlTopBar);
            pnlTopBar.BringToFront();
            _pnlShortcuts.BringToFront();
            _flpSensorGrid.BringToFront();
        }

        private Button CreateSmallActionBtn(string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                AutoSize = true,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(48, 48, 48),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void BuildCustomSensorPills()
        {
            _flpSensorGrid.Controls.Clear();
            _sensorCheckboxes.Clear();
            _pnlShortcuts.Controls.Clear();

            _txtCustomTitle.Text = $"{_category} Personalizada";

            // Atalhos comuns
            _pnlShortcuts.Controls.Add(CreateSmallActionBtn("✔ Todos", () => SetAllChecked(true)));
            _pnlShortcuts.Controls.Add(CreateSmallActionBtn("✖ Limpar", () => SetAllChecked(false)));

            switch (_category.ToUpperInvariant())
            {
                case "CPU":
                    int cores = HardwareMonitorService.Instance.ProcessorCount;
                    if (cores >= 2)
                    {
                        int half = cores / 2;
                        _pnlShortcuts.Controls.Add(CreateSmallActionBtn($"0 a {half - 1}", () => SelectCoreRange(0, half - 1)));
                        _pnlShortcuts.Controls.Add(CreateSmallActionBtn($"{half} a {cores - 1}", () => SelectCoreRange(half, cores - 1)));
                        _pnlShortcuts.Controls.Add(CreateSmallActionBtn("⭐ Total+Serv.", () => SelectTotalAndServiceOnly()));
                    }
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌡️ Temp", () => SelectFilter(id => id.Contains("temp"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📝 Texto", () => SelectFilter(id => id.StartsWith("cpu_spec_") || id.StartsWith("cpu_socket") || id.StartsWith("cpu_cores_") || id.StartsWith("cpu_clock") || id.StartsWith("cpu_tech") || id.StartsWith("cpu_code") || id.StartsWith("cpu_tdp") || id.Contains("power") || id.Contains("voltage"))));
                    AddSensorPill("⭐ CPU Total", "cpu_total");
                    AddSensorPill("⚙️ CPU Serviço", "cpu_service");
                    AddSensorPill("🌡️ Temp. CPU (°C)", "cpu_temperature");
                    AddSensorPill("⚡ Consumo CPU (W)", "cpu_power");
                    AddSensorPill("⚡ Tensão VCore (V)", "cpu_voltage");
                    for (int i = 0; i < cores; i++)
                    {
                        AddSensorPill($"C#{i}", $"cpu_core_{i}");
                    }
                    AddSensorPill("📝 Modelo CPU [Texto]", "cpu_spec_name");
                    AddSensorPill("📝 Socket [Texto]", "cpu_socket");
                    AddSensorPill("📝 Cores / Threads [Texto]", "cpu_cores_threads");
                    AddSensorPill("📝 Clock Base [Texto]", "cpu_clock");
                    AddSensorPill("📝 Litografia [Texto]", "cpu_technology");
                    AddSensorPill("📝 Codinome [Texto]", "cpu_codename");
                    AddSensorPill("📝 TDP Máximo [Texto]", "cpu_tdp");
                    break;

                case "GPU":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Gráficos", () => SelectFilter(id => id == "gpu_usage")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌡️ Temp", () => SelectFilter(id => id.Contains("temp"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📝 Texto", () => SelectFilter(id => id.StartsWith("gpu_") && id != "gpu_usage")));
                    AddSensorPill("🎮 GPU 3D Engine", "gpu_usage");
                    AddSensorPill("🌡️ Temp. GPU (°C)", "gpu_temperature");
                    AddSensorPill("⚡ Consumo GPU (W)", "gpu_power");
                    AddSensorPill("⚡ Clock GPU (MHz)", "gpu_clock");
                    AddSensorPill("🌪️ Cooler Fan (%)", "gpu_fan");
                    AddSensorPill("📝 Placa Gráfica [Texto]", "gpu_name");
                    AddSensorPill("📝 Versão do Driver [Texto]", "gpu_driver");
                    AddSensorPill("📝 VRAM Total [Texto]", "gpu_vram");
                    AddSensorPill("📝 Resolução Atual [Texto]", "gpu_resolution");
                    break;

                case "RAM":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Uso %", () => SelectFilter(id => id.Contains("percent"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("GB", () => SelectFilter(id => id.Contains("gb"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌡️ Temp", () => SelectFilter(id => id.Contains("temp"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📝 Texto", () => SelectFilter(id => id.StartsWith("ram_type") || id.StartsWith("ram_speed") || id.StartsWith("ram_slots") || id.StartsWith("ram_size") || id.StartsWith("ram_avail") || id.StartsWith("ram_virt"))));
                    AddSensorPill("📊 Uso da Memória %", "ram_usage_percent");
                    AddSensorPill("💾 Memória Utilizada (GB)", "ram_used_gb");
                    AddSensorPill("🌡️ Temp. RAM (°C)", "ram_temperature");
                    AddSensorPill("💾 RAM Disponível", "ram_available");
                    AddSensorPill("📄 Memória Virtual / Paging", "ram_virtual");
                    AddSensorPill("📝 Tipo & Canal [Texto]", "ram_type_channel");
                    AddSensorPill("📝 Velocidade RAM [Texto]", "ram_speed");
                    AddSensorPill("📝 Módulos Instalados [Texto]", "ram_slots");
                    AddSensorPill("📝 Tamanho Total [Texto]", "ram_size");
                    break;

                case "REDE":
                case "ETHERNET":
                case "WI-FI":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌐 Ethernet", () => SelectFilter(id => id.Contains("ethernet"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📡 Wi-Fi", () => SelectFilter(id => id.Contains("wifi"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌐 IPs & Conexão", () => SelectFilter(id => id.StartsWith("net_ip") || id.Contains("localhost") || id.Contains("conn") || id.Contains("gateway") || id.Contains("dns"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🛡️ VPN & Proxy", () => SelectFilter(id => id.Contains("vpn") || id.Contains("proxy"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("⬇️ Downloads", () => SelectFilter(id => id.Contains("_down"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("⬆️ Uploads", () => SelectFilter(id => id.Contains("_up"))));
                    AddSensorPill("🌐 Ethernet Download", "net_ethernet_down");
                    AddSensorPill("🌐 Ethernet Upload", "net_ethernet_up");
                    AddSensorPill("📡 Wi-Fi Download", "net_wifi_down");
                    AddSensorPill("📡 Wi-Fi Upload", "net_wifi_up");
                    AddSensorPill("⚡ Status da Conexão", "net_status");
                    AddSensorPill("🌐 IP Local (IPv4)", "net_ip_local");
                    AddSensorPill("🌐 Endereço IPv6", "net_ip_v6");
                    AddSensorPill("🏠 Localhost (127.0.0.1)", "net_localhost");
                    AddSensorPill("🔌 Tipo de Conexão", "net_conn_type");
                    AddSensorPill("🛡️ Status VPN", "net_vpn");
                    AddSensorPill("🌐 Status Proxy", "net_proxy");
                    AddSensorPill("🚪 Gateway Padrão", "net_gateway");
                    AddSensorPill("📡 Servidores DNS", "net_dns");
                    AddSensorPill("🏷️ Interface Ativa", "net_adapter");
                    AddSensorPill("🔒 Endereço MAC", "net_mac");
                    AddSensorPill("🖥️ Nome na Rede (Host)", "net_hostname");
                    break;

                case "DISCOS":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Espaço Usado %", () => SelectFilter(id => id.Contains("_space_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Leituras", () => SelectFilter(id => id.Contains("_read_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Gravações", () => SelectFilter(id => id.Contains("_write_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌡️ Temp & Saúde", () => SelectFilter(id => id.Contains("temp") || id.Contains("health"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Atividade %", () => SelectFilter(id => id.StartsWith("disk_") && !id.Contains("_space_") && !id.Contains("_read_") && !id.Contains("_write_"))));
                    AddSensorPill("🌡️ Temp. Discos (°C)", "disk_temperature");
                    AddSensorPill("🛡️ Saúde SMART (%)", "disk_health");
                    try
                    {
                        var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
                        foreach (var d in drives)
                        {
                            string dName = d.Name.TrimEnd('\\').Replace(":", "");
                            string dLabel = string.IsNullOrWhiteSpace(d.VolumeLabel) ? d.Name.TrimEnd('\\') : $"{d.Name.TrimEnd('\\')} [{d.VolumeLabel}]";
                            AddSensorPill($"💾 {dLabel} Espaço Usado %", $"disk_space_{dName.ToLowerInvariant()}");
                            AddSensorPill($"📥 {dLabel} Leitura", $"disk_read_{dName.ToLowerInvariant()}");
                            AddSensorPill($"📤 {dLabel} Gravação", $"disk_write_{dName.ToLowerInvariant()}");
                            AddSensorPill($"⏱️ {dLabel} Atividade %", $"disk_{dName.ToLowerInvariant()}");
                        }
                    }
                    catch { }
                    break;

                case "USB":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Espaço Usado %", () => SelectFilter(id => id.Contains("_space_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Transferência", () => SelectFilter(id => id.Contains("_transfer_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Leituras", () => SelectFilter(id => id.Contains("_read_"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Gravações", () => SelectFilter(id => id.Contains("_write_"))));
                    var usbs = DesktopHudManager.GetUsbDrives();
                    if (usbs.Count > 0)
                    {
                        foreach (var u in usbs)
                        {
                            string uName = u.Name.TrimEnd('\\').Replace(":", "");
                            string uLabel = string.IsNullOrWhiteSpace(u.VolumeLabel) ? u.Name.TrimEnd('\\') : $"{u.Name.TrimEnd('\\')} [{u.VolumeLabel}]";
                            AddSensorPill($"💾 {uLabel} Espaço Usado %", $"usb_space_{uName.ToLowerInvariant()}");
                            AddSensorPill($"⚡ {uLabel} Transferência", $"usb_transfer_{uName.ToLowerInvariant()}");
                            AddSensorPill($"📥 {uLabel} Leitura", $"usb_read_{uName.ToLowerInvariant()}");
                            AddSensorPill($"📤 {uLabel} Gravação", $"usb_write_{uName.ToLowerInvariant()}");
                        }
                    }
                    else
                    {
                        AddSensorPill("⚠️ Nenhum USB conectado no momento", "none");
                    }
                    break;

                case "MOTHERBOARD":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Geral", () => SelectFilter(id => id.StartsWith("mobo_") && !id.Contains("bios"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🌡️ Temp & Fans", () => SelectFilter(id => id.Contains("temp") || id.Contains("fan") || id.Contains("vcore"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("BIOS", () => SelectFilter(id => id.Contains("bios"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("PCIe / GPU", () => SelectFilter(id => id.Contains("gpu_bus") || id.Contains("pcie"))));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("Sistema", () => SelectFilter(id => id.StartsWith("os_"))));

                    AddSensorPill("🌡️ Temp. Placa-Mãe (°C)", "mobo_temperature");
                    AddSensorPill("🌪️ Fan CPU Cooler (RPM)", "mobo_fan_cpu");
                    AddSensorPill("🌪️ Fan Gabinete (RPM)", "mobo_fan_sys");
                    AddSensorPill("⚡ Tensão VCore (V)", "mobo_vcore");
                    AddSensorPill("🏷️ Fabricante [Texto]", "mobo_manufacturer");
                    AddSensorPill("🏷️ Modelo Placa-Mãe [Texto]", "mobo_model");
                    AddSensorPill("🏷️ Chipset [Texto]", "mobo_chipset");
                    AddSensorPill("🏷️ Southbridge [Texto]", "mobo_southbridge");
                    AddSensorPill("🏷️ Versão BIOS [Texto]", "mobo_bios_version");
                    AddSensorPill("🏷️ Data da BIOS [Texto]", "mobo_bios_date");
                    AddSensorPill("🏷️ Marca da BIOS [Texto]", "mobo_bios_brand");
                    AddSensorPill("🏷️ Interface GPU [Texto]", "mobo_gpu_bus");
                    AddSensorPill("🏷️ Link PCIe Atual [Texto]", "mobo_pcie_link");
                    AddSensorPill("🏷️ Barramento Specs [Texto]", "mobo_bus_specs");
                    AddSensorPill("🖥️ Sistema Operacional [Texto]", "os_caption");
                    AddSensorPill("⏱️ Tempo de Atividade [Texto]", "os_uptime");
                    break;

                case "EXTRAS":
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("⏰ Hora", () => SelectFilter(id => id == "extras_time")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📅 Dia Sem.", () => SelectFilter(id => id == "extras_dayofweek")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📆 Data", () => SelectFilter(id => id == "extras_date")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🗓️ Mês", () => SelectFilter(id => id == "extras_calendar")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("⛅ Clima", () => SelectFilter(id => id == "extras_weather")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("📋 Atalhos", () => SelectFilter(id => id == "extras_notes")));
                    _pnlShortcuts.Controls.Add(CreateSmallActionBtn("🏷️ Logo PR", () => SelectFilter(id => id == "extras_ascii_logo")));
                    AddSensorPill("⏰ Hora (HH:mm / HH:mm:ss)", "extras_time");
                    AddSensorPill("📅 Dia da Semana (Segunda-feira)", "extras_dayofweek");
                    AddSensorPill("📆 Data Completa (20 de novembro)", "extras_date");
                    AddSensorPill("🗓️ Calendário do Mês", "extras_calendar");
                    AddSensorPill("⛅ Previsão do Tempo (Multi-Dias)", "extras_weather");
                    AddSensorPill("📋 Atalhos & Comandos (Cheat Sheet)", "extras_notes");
                    AddSensorPill("🏷️ Logo PR Performance (ASCII Neofetch)", "extras_ascii_logo");
                    break;

                default:
                    var regSensors = HardwareMonitorService.Instance.RegisteredSensors
                        .Where(s => string.Equals(s.Category, _category, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    foreach (var s in regSensors)
                    {
                        AddSensorPill(s.Name, s.Id);
                    }
                    break;
            }

            _lblSelectedCount = new Label
            {
                Text = "Selecionados: 0",
                ForeColor = Color.YellowGreen,
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                AutoSize = true,
                Margin = new Padding(6, 6, 4, 2)
            };
            _pnlShortcuts.Controls.Add(_lblSelectedCount);
            UpdateSelectedCountLabel();

            int targetW = Math.Max(100, _grpCustomBuilder.ClientSize.Width - 16);
            _flpSensorGrid.Width = targetW;
            _flpSensorGrid.PerformLayout();
        }

        private void SelectFilter(Func<string, bool> predicate)
        {
            foreach (var chk in _sensorCheckboxes)
            {
                string sId = chk.Tag?.ToString() ?? "";
                chk.Checked = predicate(sId);
            }
            UpdateSelectedCountLabel();
        }

        private void AddSensorPill(string label, string sensorId)
        {
            var chk = new CheckBox
            {
                Text = label,
                Tag = sensorId,
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                AutoSize = true,
                Height = 26,
                Margin = new Padding(2, 2, 3, 2),
                Font = new Font("Segoe UI", 8f),
                Cursor = Cursors.Hand,
                ForeColor = Color.LightGray,
                BackColor = Color.FromArgb(48, 48, 48)
            };
            chk.FlatAppearance.BorderSize = 1;
            chk.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);

            chk.CheckedChanged += (s, e) =>
            {
                if (chk.Checked)
                {
                    chk.BackColor = Color.FromArgb(0, 130, 65);
                    chk.ForeColor = Color.White;
                    chk.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
                }
                else
                {
                    chk.BackColor = Color.FromArgb(48, 48, 48);
                    chk.ForeColor = Color.LightGray;
                    chk.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
                }
                UpdateSelectedCountLabel();
            };

            _sensorCheckboxes.Add(chk);
            _flpSensorGrid.Controls.Add(chk);
        }

        private void SetAllChecked(bool isChecked)
        {
            foreach (var chk in _sensorCheckboxes)
                chk.Checked = isChecked;
            UpdateSelectedCountLabel();
        }

        private void SelectCoreRange(int startCore, int endCore)
        {
            foreach (var chk in _sensorCheckboxes)
            {
                string sId = chk.Tag?.ToString() ?? "";
                if (sId.StartsWith("cpu_core_") && int.TryParse(sId.Substring(9), out int coreNum))
                {
                    chk.Checked = (coreNum >= startCore && coreNum <= endCore);
                }
                else
                {
                    chk.Checked = false;
                }
            }
            UpdateSelectedCountLabel();
        }

        private void SelectTotalAndServiceOnly()
        {
            foreach (var chk in _sensorCheckboxes)
            {
                string sId = chk.Tag?.ToString() ?? "";
                chk.Checked = (sId == "cpu_total" || sId == "cpu_service");
            }
            UpdateSelectedCountLabel();
        }

        private List<string> GetSelectedSensorIds()
        {
            return _sensorCheckboxes
                .Where(c => c.Checked && c.Tag != null)
                .Select(c => c.Tag!.ToString()!)
                .ToList();
        }

        private void UpdateSelectedCountLabel()
        {
            if (_lblSelectedCount != null)
            {
                int count = GetSelectedSensorIds().Count;
                _lblSelectedCount.Text = $"Selecionados: {count} sensor(es)";
            }
        }

        private void Relayout()
        {
            if (_pnlScrollContainer == null || _pnlContent == null || _grpPresets == null || _grpCustomBuilder == null || _grpWidgets == null) return;

            // Largura ajustada com margem lateral para que o scrollbar não passe por cima dos group boxes
            int w = Math.Max(380, _pnlScrollContainer.ClientSize.Width - 30);
            _pnlContent.Width = _pnlScrollContainer.ClientSize.Width;

            // 1. Barra de Abas no Topo
            if (_pnlTabBar != null)
            {
                _pnlTabBar.SetBounds(10, 8, w, 34);
                int gap = 6;
                int btnW = Math.Max(90, (w - (2 * gap)) / 3);
                _btnTabPresets.SetBounds(0, 0, btnW, 32);
                _btnTabBuilder.SetBounds(btnW + gap, 0, btnW, 32);
                int widW = Math.Max(90, w - 2 * (btnW + gap));
                _btnTabWidgets.SetBounds(2 * (btnW + gap), 0, widW, 32);
                UpdateTabButtonsStyle();
            }

            int y = 48;

            // 2. Exibição da Aba Ativa
            if (_activeTab == 0)
            {
                _grpPresets.Visible = true;
                _grpCustomBuilder.Visible = false;
                _grpWidgets.Visible = false;

                _flpPresetButtons.Width = Math.Max(100, w - 16);
                _flpPresetButtons.PerformLayout();
                int maxBtnBottom = 0;
                foreach (Control b in _flpPresetButtons.Controls)
                {
                    if (b.Bottom > maxBtnBottom) maxBtnBottom = b.Bottom;
                }
                int presetsHeight = Math.Max(95, maxBtnBottom + 32);
                _grpPresets.SetBounds(10, y, w, presetsHeight);
                y += presetsHeight + 15;
            }
            else if (_activeTab == 1)
            {
                _grpPresets.Visible = false;
                _grpCustomBuilder.Visible = true;
                _grpWidgets.Visible = false;

                int builderTopH = 66 + 32;
                _flpSensorGrid.Width = Math.Max(100, w - 16);
                _flpSensorGrid.PerformLayout();
                int maxPillBottom = 0;
                foreach (Control p in _flpSensorGrid.Controls)
                {
                    if (p.Bottom > maxPillBottom) maxPillBottom = p.Bottom;
                }
                int builderHeight = Math.Max(160, builderTopH + maxPillBottom + 35);
                _grpCustomBuilder.SetBounds(10, y, w, builderHeight);
                y += builderHeight + 15;
            }
            else
            {
                _grpPresets.Visible = false;
                _grpCustomBuilder.Visible = false;
                _grpWidgets.Visible = true;

                int listCount = _flpWidgetsList?.Controls.Count ?? 0;
                int widgetsHeight = Math.Max(180, listCount * 48 + 55);
                _grpWidgets.SetBounds(10, y, w, widgetsHeight);
                y += widgetsHeight + 15;
            }

            // Altura total do conteúdo
            _pnlContent.Height = Math.Max(_pnlScrollContainer.Height, y);

            UpdateScrollbarPosition();
        }

        public void LoadCategory(string category)
        {
            _category = category;
            BuildPresetButtons();
            BuildCustomSensorPills();
            RefreshWidgetsList();
            Relayout();
            ApplyTheme();
            AttachMouseWheelRecursive(_pnlContent);
        }

        private void BuildPresetButtons()
        {
            _flpPresetButtons.Controls.Clear();

            switch (_category.ToUpperInvariant())
            {
                case "CPU":
                    int cores = HardwareMonitorService.Instance.ProcessorCount;
                    AddPresetButton("⚡ CPU Total + Serviço", () => DesktopHudManager.ApplyCpuPresetTotalAndService());
                    AddPresetButton("⚡ Apenas CPU Total", () => DesktopHudManager.ApplyCpuPresetTotalOnly());
                    AddPresetButton("⚡ Apenas CPU de Serviço", () => DesktopHudManager.ApplyCpuPresetServiceOnly());

                    if (cores >= 2)
                        AddPresetButton($"🔲 Dividir em 2 Gráficos ({cores / 2} cores cada)", () => DesktopHudManager.ApplyCpuPresetDivided(2));
                    if (cores >= 3)
                        AddPresetButton($"🔲 Dividir em 3 Gráficos (~{cores / 3} cores cada)", () => DesktopHudManager.ApplyCpuPresetDivided(3));
                    if (cores >= 4)
                        AddPresetButton($"🔲 Dividir em 4 Gráficos ({cores / 4} cores cada)", () => DesktopHudManager.ApplyCpuPresetDivided(4));
                    if (cores >= 8)
                        AddPresetButton($"🔲 Dividir em 8 Gráficos ({cores / 8} cores cada)", () => DesktopHudManager.ApplyCpuPresetDivided(8));

                    AddPresetButton($"📊 Mesclar Todos ({cores} curvas em 1 gráfico)", () => DesktopHudManager.ApplyCpuPresetAllInOne());
                    AddPresetButton("🧩 1 Gráfico por Núcleo", () => DesktopHudManager.ApplyCpuPresetIndividual());
                    AddPresetButton("📝 CPU Status (Conky)", () => DesktopHudManager.ApplyCpuPresetConky());
                    AddPresetButton("🌡️ CPU & Temperatura (Conky)", () => DesktopHudManager.ApplyCpuThermalPresetConky());
                    break;

                case "DISCOS":
                    AddPresetButton("💾 C: Primário Isolado + Secundários Mesclados", () => DesktopHudManager.ApplyDiskPresetPrimaryAndSecondaryMerged());
                    AddPresetButton("🗄️ Todos os Discos em 1 Gráfico", () => DesktopHudManager.ApplyDiskPresetAllInOne());
                    AddPresetButton("📂 1 Gráfico por Disco (Todos Individuais)", () => DesktopHudManager.ApplyDiskPresetAllIndividual());
                    AddPresetButton("📝 Discos Usados (Conky)", () => DesktopHudManager.ApplyDisksPresetConky());

                    try
                    {
                        var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();
                        foreach (var d in drives)
                        {
                            string dName = d.Name.TrimEnd('\\');
                            string label = string.IsNullOrWhiteSpace(d.VolumeLabel) ? dName : $"{dName} [{d.VolumeLabel}]";
                            AddPresetButton($"💾 Disco {label} (Individual)", () => DesktopHudManager.ApplyDiskPresetIndividualDrive(d.Name));
                        }
                    }
                    catch { }
                    break;

                case "USB":
                    var usbDrives = DesktopHudManager.GetUsbDrives();
                    if (usbDrives.Count > 0)
                    {
                        AddPresetButton("⚡ Monitor Geral USB (Mesclado)", () => DesktopHudManager.ApplyUsbPresetAllInOne());
                        AddPresetButton("🚀 Taxa de Transferência USB (MB/s)", () => DesktopHudManager.ApplyUsbPresetTransferSpeed());
                        AddPresetButton("📝 USB Status (Conky)", () => DesktopHudManager.ApplyUsbPresetConky());
                        foreach (var ud in usbDrives)
                        {
                            string uName = ud.Name.TrimEnd('\\');
                            string uLabel = string.IsNullOrWhiteSpace(ud.VolumeLabel) ? uName : $"{uName} [{ud.VolumeLabel}]";
                            AddPresetButton($"🔌 USB {uLabel} (Individual)", () => DesktopHudManager.ApplyUsbPresetIndividualDrive(ud.Name));
                        }
                    }
                    else
                    {
                        var lblNoUsb = new Label
                        {
                            Text = "Nenhum pendrive ou disco removível USB detectado no momento.",
                            ForeColor = Color.Orange,
                            Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                            AutoSize = true,
                            Margin = new Padding(4, 8, 4, 4)
                        };
                        _flpPresetButtons.Controls.Add(lblNoUsb);

                        AddPresetButton("🔄 Atualizar / Detectar USB", () => {
                            BuildPresetButtons();
                            Relayout();
                        });
                    }
                    break;

                case "REDE":
                case "ETHERNET":
                case "WI-FI":
                    AddPresetButton("🚀 Ethernet + Wi-Fi Mesclados", () => DesktopHudManager.ApplyNetworkPresetAllInOne());
                    AddPresetButton("🌐 Apenas Ethernet (Down + Up)", () => DesktopHudManager.ApplyNetworkPresetEthernet());
                    AddPresetButton("📡 Apenas Wi-Fi (Down + Up)", () => DesktopHudManager.ApplyNetworkPresetWifi());
                    AddPresetButton("⬇️ Download Geral (Ethernet + Wi-Fi)", () => DesktopHudManager.ApplyNetworkPresetDownloadTotal());
                    AddPresetButton("⬆️ Upload Geral (Ethernet + Wi-Fi)", () => DesktopHudManager.ApplyNetworkPresetUploadTotal());
                    AddPresetButton("🌐 Informações de Rede & IP (Conky)", () => DesktopHudManager.ApplyNetworkPresetDetailsConky());
                    break;

                case "RAM":
                    AddPresetButton("📊 Ativar Monitor de Memória", () =>
                    {
                        var wRam = new HudWidgetConfig
                        {
                            Title = "Memória RAM",
                            Category = "RAM",
                            X = 40,
                            Y = 160,
                            Width = 210,
                            Height = 90,
                            Series = new List<HudSeriesConfig>
                            {
                                new() { SensorId = "ram_usage_percent", Label = "Uso %", ColorHex = "#00E676", MaxValue = 100f },
                                new() { SensorId = "ram_used_gb", Label = "GB", ColorHex = "#FFD600", MaxValue = 32f }
                            }
                        };
                        DesktopHudManager.AddOrActivateWidget(wRam);
                        JsonConfigService.SaveSettings();
                        DesktopHudManager.SyncOpenWidgets();
                    });
                    AddPresetButton("📝 RAM Status (Conky)", () => DesktopHudManager.ApplyRamPresetConky());
                    break;

                case "GPU":
                    AddPresetButton("🎮 Ativar Monitor de GPU 3D", () =>
                    {
                        var wGpu = new HudWidgetConfig
                        {
                            Title = "GPU 3D Engine",
                            Category = "GPU",
                            X = 40,
                            Y = 260,
                            Width = 210,
                            Height = 90,
                            Series = new List<HudSeriesConfig>
                            {
                                new() { SensorId = "gpu_usage", Label = "3D", ColorHex = "#FF3D00", MaxValue = 100f }
                            }
                        };
                        DesktopHudManager.AddOrActivateWidget(wGpu);
                        JsonConfigService.SaveSettings();
                        DesktopHudManager.SyncOpenWidgets();
                    });
                    AddPresetButton("🎮 GPU Status Completo (Conky)", () => DesktopHudManager.ApplyGpuPresetConky());
                    break;

                case "MOTHERBOARD":
                    AddPresetButton("📋 Resumo Placa-Mãe (Conky)", () => DesktopHudManager.ApplyMotherboardPresetConky());
                    AddPresetButton("⚡ BIOS & Conexões (Conky)", () => DesktopHudManager.ApplyBiosPresetConky());
                    AddPresetButton("🖥️ Visão Geral do Sistema (Conky)", () => DesktopHudManager.ApplySystemOverviewConky());
                    break;

                case "EXTRAS":
                    AddPresetButton("⏰ Apenas Hora", () => DesktopHudManager.ApplyExtrasPresetTimeOnly());
                    AddPresetButton("📅 Apenas Data Completa", () => DesktopHudManager.ApplyExtrasPresetDateOnly());
                    AddPresetButton("⏰ Hora + Data Completa", () => DesktopHudManager.ApplyExtrasPresetDateTime());
                    AddPresetButton("🗓️ Calendário do Mês", () => DesktopHudManager.ApplyExtrasPresetCalendar());
                    AddPresetButton("⛅ Previsão do Tempo", () => DesktopHudManager.ApplyExtrasPresetWeather(4));
                    AddPresetButton("📋 Atalhos do Windows & PC", () => DesktopHudManager.ApplyExtrasPresetHotkeys());
                    AddPresetButton("📝 Bloco de Notas HUD", () => DesktopHudManager.ApplyExtrasPresetNotes());
                    AddPresetButton("🏷️ Logo PR Performance (ASCII)", () => DesktopHudManager.ApplyExtrasPresetAsciiLogo());
                    break;
            }

            Relayout();
        }

        private void AddPresetButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                AutoSize = true,
                Height = 32,
                Margin = new Padding(3, 3, 6, 3),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Master.biblioteca.borderColor;
            btn.ForeColor = Color.White;
            btn.BackColor = Color.FromArgb(50, 50, 50);

            btn.Click += (s, e) =>
            {
                onClick();
                RefreshWidgetsList();
                SwitchTab(2);
            };

            _flpPresetButtons.Controls.Add(btn);
        }

        public void RefreshWidgetsList()
        {
            _flpWidgetsList.Controls.Clear();

            var list = JsonConfigService.Settings.HudWidgets
                .Where(w => string.Equals(w.Category, _category, StringComparison.OrdinalIgnoreCase)
                         || (_category.Equals("REDE", StringComparison.OrdinalIgnoreCase) && (w.Category.Equals("Wi-Fi", StringComparison.OrdinalIgnoreCase) || w.Category.Equals("Ethernet", StringComparison.OrdinalIgnoreCase))))
                .ToList();

            if (_btnTabWidgets != null)
            {
                _btnTabWidgets.Text = list.Count > 0 ? $"📋 Widgets Criados ({list.Count})" : "📋 Widgets Criados";
            }

            if (list.Count == 0)
            {
                var lblEmpty = new Label
                {
                    Text = "Nenhum widget desta categoria ativo no desktop.\nClique em um dos presets acima ou monte seu bloco personalizado.",
                    ForeColor = Color.Gray,
                    Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                    AutoSize = true,
                    Margin = new Padding(8, 12, 8, 8)
                };
                _flpWidgetsList.Controls.Add(lblEmpty);
                Relayout();
                return;
            }

            foreach (var w in list)
            {
                var card = CreateWidgetCard(w);
                _flpWidgetsList.Controls.Add(card);
            }

            Relayout();
        }

        private Panel CreateWidgetCard(HudWidgetConfig widget)
        {
            int cardW = Math.Max(370, (_grpWidgets?.Width ?? 400) - 24);
            var card = new Panel
            {
                Width = cardW,
                Height = 44,
                Margin = new Padding(2, 2, 2, 4),
                BackColor = Color.FromArgb(48, 48, 48)
            };

            // Painel de Ações à Direita (Editar e Excluir) fixo e sem sobreposição
            var pnlActions = new Panel
            {
                Dock = DockStyle.Right,
                Width = 118,
                Height = 44,
                BackColor = Color.Transparent
            };

            var btnEdit = new Button
            {
                Text = "Editar",
                Location = new Point(4, 9),
                Size = new Size(52, 26),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(0, 220, 255),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(35, 50, 60)
            };
            btnEdit.FlatAppearance.BorderSize = 1;
            btnEdit.FlatAppearance.BorderColor = Color.FromArgb(0, 150, 180);
            btnEdit.Click += (s, e) =>
            {
                Master.MasterForm.FormMaster?.SetWidgetEditorVisible(true, widget, () =>
                {
                    RefreshWidgetsList();
                });
            };
            pnlActions.Controls.Add(btnEdit);

            var btnDel = new Button
            {
                Text = "Excluir",
                Location = new Point(60, 9),
                Size = new Size(52, 26),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(255, 90, 90),
                Font = new Font("Segoe UI", 8f),
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(50, 35, 35)
            };
            btnDel.FlatAppearance.BorderSize = 1;
            btnDel.FlatAppearance.BorderColor = Color.FromArgb(120, 50, 50);
            btnDel.Click += (s, e) =>
            {
                DesktopHudManager.DeleteWidget(widget.Id);
                RefreshWidgetsList();
            };
            pnlActions.Controls.Add(btnDel);

            card.Controls.Add(pnlActions);

            // Espaço restante para os checkboxes sem encavalar no botão Editar
            int availableW = Math.Max(240, cardW - 124);
            int titleW = Math.Max(80, availableW - 188);

            var chkActive = new CheckBox
            {
                Text = widget.Title,
                Checked = widget.IsEnabled,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(6, 11),
                Width = titleW,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };
            chkActive.CheckedChanged += (s, e) =>
            {
                widget.IsEnabled = chkActive.Checked;
                JsonConfigService.SaveSettings();
                DesktopHudManager.SyncOpenWidgets();
            };
            card.Controls.Add(chkActive);

            int curX = chkActive.Right + 2;
            var chkReversed = new CheckBox
            {
                Text = "Inverter",
                Checked = widget.IsReversed,
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 8f),
                Location = new Point(curX, 12),
                Width = 62,
                Cursor = Cursors.Hand
            };
            chkReversed.CheckedChanged += (s, e) =>
            {
                widget.IsReversed = chkReversed.Checked;
                JsonConfigService.SaveSettings();
                DesktopHudManager.UpdateWidgetReversed(widget.Id, chkReversed.Checked);
                DesktopHudManager.SyncOpenWidgets();
            };
            card.Controls.Add(chkReversed);

            curX = chkReversed.Right + 2;
            var chkTopMost = new CheckBox
            {
                Text = "Topo",
                Checked = widget.IsTopMost,
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 8f),
                Location = new Point(curX, 12),
                Width = 48,
                Cursor = Cursors.Hand
            };
            chkTopMost.CheckedChanged += (s, e) =>
            {
                widget.IsTopMost = chkTopMost.Checked;
                JsonConfigService.SaveSettings();
                DesktopHudManager.UpdateWidgetTopMost(widget.Id, chkTopMost.Checked);
                DesktopHudManager.SyncOpenWidgets();
            };
            card.Controls.Add(chkTopMost);

            curX = chkTopMost.Right + 2;
            var chkFrozen = new CheckBox
            {
                Text = "❄️ Congelar",
                Checked = widget.IsFrozen,
                ForeColor = widget.IsFrozen ? Color.FromArgb(100, 220, 255) : Color.Silver,
                Font = new Font("Segoe UI", 8f),
                Location = new Point(curX, 12),
                Width = 72,
                Cursor = Cursors.Hand
            };
            chkFrozen.CheckedChanged += (s, e) =>
            {
                widget.IsFrozen = chkFrozen.Checked;
                chkFrozen.ForeColor = widget.IsFrozen ? Color.FromArgb(100, 220, 255) : Color.Silver;
                JsonConfigService.SaveSettings();
                DesktopHudManager.UpdateWidgetFrozen(widget.Id, chkFrozen.Checked);
            };
            card.Controls.Add(chkFrozen);

            void AdjustCardLayout()
            {
                int curCardW = card.Width;
                int avail = Math.Max(240, curCardW - 124);
                int tw = Math.Max(70, avail - 192);
                chkActive.Width = tw;
                chkReversed.Location = new Point(chkActive.Right + 2, 12);
                chkTopMost.Location = new Point(chkReversed.Right + 2, 12);
                chkFrozen.Location = new Point(chkTopMost.Right + 2, 12);
                pnlActions.BringToFront();
            }
            card.Resize += (s, e) => AdjustCardLayout();
            AdjustCardLayout();
            pnlActions.BringToFront();

            return card;
        }

        public void ApplyTheme()
        {
            if (_pnlScrollContainer == null) return;
            bool isDark = Master.biblioteca.DayNight == 1;
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;
            Color border = Master.biblioteca.borderColor;

            this.BackColor = bg;
            _pnlScrollContainer.BackColor = bg;

            if (_grpPresets != null) _grpPresets.ForeColor = border;
            if (_grpCustomBuilder != null) _grpCustomBuilder.ForeColor = border;
            if (_grpWidgets != null) _grpWidgets.ForeColor = border;
            UpdateTabButtonsStyle();

            if (_pnlScrollTrack != null) _pnlScrollTrack.BackColor = isDark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(215, 215, 215);
            if (_pnlScrollThumb != null) _pnlScrollThumb.BackColor = isDark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(170, 170, 170);

            if (_txtCustomTitle != null)
            {
                _txtCustomTitle.BackColor = isDark ? Color.FromArgb(50, 50, 50) : Color.White;
                _txtCustomTitle.ForeColor = fg;
            }

            if (_flpPresetButtons != null)
            {
                foreach (Control c in _flpPresetButtons.Controls)
                {
                    if (c is Button b)
                    {
                        b.ForeColor = fg;
                        b.BackColor = isDark ? Color.FromArgb(50, 50, 50) : Color.FromArgb(210, 210, 210);
                        b.FlatAppearance.BorderColor = border;
                    }
                }
            }
        }
    }
}
