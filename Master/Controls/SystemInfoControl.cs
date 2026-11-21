using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services.Hardware;

namespace Master.Controls
{
    public sealed class SystemInfoControl : UserControl
    {
        // Layout Principal
        private Panel _pnlTabBar;
        private Panel _pnlContent;
        private IconButton[] _tabButtons;
        private Panel[] _tabPanels;
        private ToolTip _toolTip;
        private int _activeTabIndex = 0;

        // Páginas de Abas (estilo CPU-Z)
        private Panel _tabCpu;
        private Panel _tabMainboard;
        private Panel _tabMemory;
        private Panel _tabSpd;
        private Panel _tabGraphics;
        private Panel _tabAbout;

        // Controles da Aba CPU
        private TextBox _txtCpuName;
        private TextBox _txtCpuCodeName;
        private TextBox _txtCpuMaxTdp;
        private TextBox _txtCpuPackage;
        private TextBox _txtCpuTechnology;
        private TextBox _txtCpuCoreVoltage;
        private TextBox _txtCpuSpecification;
        private TextBox _txtCpuFamily;
        private TextBox _txtCpuModel;
        private TextBox _txtCpuStepping;
        private TextBox _txtCpuExtFamily;
        private TextBox _txtCpuExtModel;
        private TextBox _txtCpuRevision;
        private TextBox _txtCpuInstructions;

        private TextBox _txtCpuCoreSpeed;
        private TextBox _txtCpuMultiplier;
        private TextBox _txtCpuBusSpeed;
        private TextBox _txtCpuRatedFsb;

        private TextBox _txtCpuL1Data;
        private TextBox _txtCpuL1Inst;
        private TextBox _txtCpuL2;
        private TextBox _txtCpuL3;

        private ComboBox _cmbCpuSocket;
        private TextBox _txtCpuCores;
        private TextBox _txtCpuThreads;

        // Controles da Aba Mainboard
        private TextBox _txtMbManufacturer;
        private TextBox _txtMbModel;
        private TextBox _txtMbBusSpecs;
        private TextBox _txtMbChipset;

        private TextBox _txtBiosBrand;
        private TextBox _txtBiosVersion;
        private TextBox _txtBiosDate;

        private TextBox _txtGpuBus;
        private TextBox _txtGpuLinkWidth;
        private TextBox _txtGpuMaxLink;

        // Controles da Aba Memory
        private TextBox _txtMemType;
        private TextBox _txtMemChannel;
        private TextBox _txtMemSize;
        private TextBox _txtMemUncoreFreq;
        private TextBox _txtMemDramFreq;
        private TextBox _txtMemFsbDram;
        private TextBox _txtMemSlotsSummary;
        private ProgressBar _prgMemoryLoad;
        private Label _lblMemoryLoadText;

        // Controles da Aba SPD
        private ComboBox _cmbSpdSlots;
        private TextBox _txtSpdModuleSize;
        private TextBox _txtSpdMaxBandwidth;
        private TextBox _txtSpdManufacturer;
        private TextBox _txtSpdPartNumber;
        private TextBox _txtSpdSerialNumber;
        private TextBox _txtSpdBankLocator;
        private TextBox _txtSpdRanks;
        private TextBox _txtSpdVoltage;

        // Controles da Aba Graphics
        private ComboBox _cmbGraphicsSelect;
        private TextBox _txtGpuName;
        private TextBox _txtGpuBoardManuf;
        private TextBox _txtGpuCodeName;
        private TextBox _txtGpuTechnology;
        private TextBox _txtGpuRevision;
        private TextBox _txtGpuDriverVer;
        private TextBox _txtGpuDriverDate;
        private TextBox _txtGpuVramSize;
        private TextBox _txtGpuSharedMem;
        private TextBox _txtGpuResolution;

        // Controles da Aba About
        private TextBox _txtAboutOs;
        private TextBox _txtAboutVersion;
        private TextBox _txtAboutBuild;
        private TextBox _txtAboutArch;
        private TextBox _txtAboutInstallDate;
        private TextBox _txtAboutComputerName;
        private TextBox _txtAboutUserName;
        private TextBox _txtAboutUptime;
        private Button _btnCopyReport;
        private Button _btnRefreshAll;

        private Label _lblStatusLoading;
        private SystemInfoSnapshot? _snapshot;
        private bool _isDark = true;

        public SystemInfoControl()
        {
            this.DoubleBuffered = true;
            this.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
            this.Size = new Size(520, 394);

            InitializeComponentsLayout();
            ApplyTheme(Master.biblioteca.DayNight == 1);
        }

        public void OnNavigatedTo()
        {
            if (_snapshot == null)
            {
                RefreshHardwareData(false);
            }
        }

        private void InitializeComponentsLayout()
        {
            this.SuspendLayout();
            _toolTip = new ToolTip();

            // 1. Barra de Abas Superior (No Topo: Location=(0, 0), Height=36, mesma cor de fundo da base)
            _pnlTabBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(520, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(40, 40, 40)
            };

            var tabIcons = new[]
            {
                IconChar.Microchip,     // 0: Processador (CPU)
                IconChar.Server,        // 1: Placa-Mãe (Motherboard)
                IconChar.Memory,        // 2: Memória RAM
                IconChar.Barcode,       // 3: SPD (Módulos de Memória)
                IconChar.Tv,            // 4: Placa de Vídeo (GPU)
                IconChar.InfoCircle     // 5: Sobre o Sistema
            };

            var tabTips = new[]
            {
                "Processador (CPU)",
                "Placa-Mãe (Motherboard)",
                "Memória RAM",
                "Especificações SPD",
                "Placa de Vídeo (GPU)",
                "Sobre o Sistema"
            };

            _tabButtons = new IconButton[tabIcons.Length];

            int tabX = 10;
            int tabW = 80;
            int tabGap = 4;

            for (int i = 0; i < tabIcons.Length; i++)
            {
                int index = i;
                var btn = new IconButton
                {
                    IconChar = tabIcons[i],
                    IconSize = 18,
                    IconColor = Color.FromArgb(170, 175, 185),
                    Location = new Point(tabX, 3),
                    Size = new Size(tabW, 30),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Text = "",
                    TextAlign = ContentAlignment.MiddleCenter,
                    ImageAlign = ContentAlignment.MiddleCenter
                };
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = Color.FromArgb(56, 56, 56);
                btn.Click += (s, e) => SelectTab(index);
                _toolTip.SetToolTip(btn, tabTips[i]);
                _pnlTabBar.Controls.Add(btn);
                _tabButtons[i] = btn;
                tabX += tabW + tabGap;
            }

            // 2. Status Loading
            _lblStatusLoading = new Label
            {
                Text = "Carregando especificações do hardware...",
                Location = new Point(0, 36),
                Size = new Size(520, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.FromArgb(0, 180, 255),
                Visible = false
            };

            // 3. Painel de Conteúdo (Desce para Top=38, Preenchendo o espaço inferior)
            _pnlContent = new Panel
            {
                Location = new Point(0, 38),
                Size = new Size(520, 356),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                BackColor = Color.Transparent
            };

            // Criar páginas de abas
            _tabCpu = CreateCpuTab();
            _tabMainboard = CreateMainboardTab();
            _tabMemory = CreateMemoryTab();
            _tabSpd = CreateSpdTab();
            _tabGraphics = CreateGraphicsTab();
            _tabAbout = CreateAboutTab();

            _tabPanels = new[] { _tabCpu, _tabMainboard, _tabMemory, _tabSpd, _tabGraphics, _tabAbout };

            foreach (var p in _tabPanels)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                _pnlContent.Controls.Add(p);
            }

            this.Controls.Add(_pnlTabBar);
            this.Controls.Add(_lblStatusLoading);
            this.Controls.Add(_pnlContent);

            SelectTab(0);
            this.ResumeLayout(false);
        }

        private void SelectTab(int index)
        {
            if (index < 0 || index >= _tabPanels.Length) return;
            _activeTabIndex = index;
            Color themeBorder = Master.biblioteca.borderColor;

            for (int i = 0; i < _tabPanels.Length; i++)
            {
                bool active = (i == index);
                _tabPanels[i].Visible = active;

                if (active)
                {
                    _tabButtons[i].BackColor = _isDark ? Color.FromArgb(52, 52, 52) : Color.FromArgb(238, 238, 238);
                    _tabButtons[i].IconColor = themeBorder;
                    _tabButtons[i].FlatAppearance.BorderColor = themeBorder;
                }
                else
                {
                    _tabButtons[i].BackColor = _isDark ? Color.FromArgb(48, 48, 48) : Color.FromArgb(230, 230, 230);
                    _tabButtons[i].IconColor = _isDark ? Color.FromArgb(170, 175, 185) : Color.FromArgb(85, 90, 100);
                    _tabButtons[i].FlatAppearance.BorderColor = _isDark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(200, 200, 200);
                }
            }
        }

        #region CRIAÇÃO DE ABAS (ESTILO CPU-Z)

        private Panel CreateCpuTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            // 1. GroupBox Processador (Altura 186px - Espaçoso, ampliado e 100% alinhado na direita x=496)
            var grpProc = CreateGroupBox("Processador", new Point(8, 2), new Size(504, 186));

            // Linha 1: Nome (x=10 a x=496)
            AddLabelAndControl(grpProc, "Nome", _txtCpuName = CreateReadOnlyBox(new Size(396, 21)), new Point(10, 22), labelW: 85);

            // Linha 2: Codinome & TDP Máximo (termina em 496)
            AddLabelAndControl(grpProc, "Codinome", _txtCpuCodeName = CreateReadOnlyBox(new Size(175, 21)), new Point(10, 48), labelW: 85);
            AddLabelAndControl(grpProc, "TDP Máx.", _txtCpuMaxTdp = CreateReadOnlyBox(new Size(121, 21)), new Point(285, 48), labelW: 85);

            // Linha 3: Soquete, Litografia & Tensão (termina em 496)
            AddLabelAndControl(grpProc, "Soquete", _txtCpuPackage = CreateReadOnlyBox(new Size(115, 21)), new Point(10, 74), labelW: 65);
            AddLabelAndControl(grpProc, "Litografia", _txtCpuTechnology = CreateReadOnlyBox(new Size(85, 21)), new Point(198, 74), labelW: 68);
            AddLabelAndControl(grpProc, "Tensão", _txtCpuCoreVoltage = CreateReadOnlyBox(new Size(78, 21)), new Point(358, 74), labelW: 56);

            // Linha 4: Especificação (x=10 a x=496)
            AddLabelAndControl(grpProc, "Especificação", _txtCpuSpecification = CreateReadOnlyBox(new Size(396, 21)), new Point(10, 100), labelW: 85);

            // Linha 5: Família, Modelo, Stepping, Fam. Ext., Mod. Ext., Revisão (termina em 496)
            AddFixedPair(grpProc, "Família", _txtCpuFamily = CreateReadOnlyBox(new Size(28, 21)), new Point(10, 126), 44);
            AddFixedPair(grpProc, "Modelo", _txtCpuModel = CreateReadOnlyBox(new Size(28, 21)), new Point(90, 126), 42);
            AddFixedPair(grpProc, "Stepping", _txtCpuStepping = CreateReadOnlyBox(new Size(28, 21)), new Point(168, 126), 52);
            AddFixedPair(grpProc, "Fam. Ext.", _txtCpuExtFamily = CreateReadOnlyBox(new Size(28, 21)), new Point(256, 126), 54);
            AddFixedPair(grpProc, "Mod. Ext.", _txtCpuExtModel = CreateReadOnlyBox(new Size(28, 21)), new Point(346, 126), 54);
            AddFixedPair(grpProc, "Revisão", _txtCpuRevision = CreateReadOnlyBox(new Size(26, 21)), new Point(436, 126), 30);

            // Linha 6: Instruções (x=10 a x=496, com 11px de respiro até o fundo)
            AddLabelAndControl(grpProc, "Instruções", _txtCpuInstructions = CreateReadOnlyBox(new Size(396, 21)), new Point(10, 154), labelW: 85);
            pnl.Controls.Add(grpProc);

            // 2. GroupBox Frequências
            var grpClocks = CreateGroupBox("Frequências (Núcleo #0)", new Point(8, 192), new Size(248, 120));
            AddLabelAndControl(grpClocks, "Velocidade", _txtCpuCoreSpeed = CreateReadOnlyBox(new Size(146, 21)), new Point(8, 22), labelW: 80);
            AddLabelAndControl(grpClocks, "Multiplicador", _txtCpuMultiplier = CreateReadOnlyBox(new Size(146, 21)), new Point(8, 46), labelW: 80);
            AddLabelAndControl(grpClocks, "Barramento", _txtCpuBusSpeed = CreateReadOnlyBox(new Size(146, 21)), new Point(8, 70), labelW: 80);
            AddLabelAndControl(grpClocks, "FSB Nominal", _txtCpuRatedFsb = CreateReadOnlyBox(new Size(146, 21)), new Point(8, 94), labelW: 80);
            pnl.Controls.Add(grpClocks);

            // 3. GroupBox Caches
            var grpCache = CreateGroupBox("Caches", new Point(264, 192), new Size(248, 120));
            AddLabelAndControl(grpCache, "L1 Dados", _txtCpuL1Data = CreateReadOnlyBox(new Size(152, 21)), new Point(8, 22), labelW: 75);
            AddLabelAndControl(grpCache, "L1 Instruções", _txtCpuL1Inst = CreateReadOnlyBox(new Size(152, 21)), new Point(8, 46), labelW: 75);
            AddLabelAndControl(grpCache, "Nível 2 (L2)", _txtCpuL2 = CreateReadOnlyBox(new Size(152, 21)), new Point(8, 70), labelW: 75);
            AddLabelAndControl(grpCache, "Nível 3 (L3)", _txtCpuL3 = CreateReadOnlyBox(new Size(152, 21)), new Point(8, 94), labelW: 75);
            pnl.Controls.Add(grpCache);

            // 4. Rodapé Seleção
            var pnlSelection = new Panel { Location = new Point(8, 318), Size = new Size(504, 32), BackColor = Color.Transparent };
            var lblSel = new Label { Text = "Seleção", Location = new Point(4, 6), Size = new Size(52, 18), TextAlign = ContentAlignment.MiddleLeft };
            _cmbCpuSocket = new ComboBox { Location = new Point(60, 3), Size = new Size(140, 22), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCpuSocket.Items.Add("Soquete #1");
            _cmbCpuSocket.SelectedIndex = 0;

            var lblCores = new Label { Text = "Núcleos", Location = new Point(215, 6), Size = new Size(55, 18), TextAlign = ContentAlignment.MiddleLeft };
            _txtCpuCores = CreateReadOnlyBox(new Size(50, 21));
            _txtCpuCores.Location = new Point(275, 4);

            var lblThreads = new Label { Text = "Threads", Location = new Point(345, 6), Size = new Size(55, 18), TextAlign = ContentAlignment.MiddleLeft };
            _txtCpuThreads = CreateReadOnlyBox(new Size(50, 21));
            _txtCpuThreads.Location = new Point(405, 4);

            pnlSelection.Controls.AddRange(new Control[] { lblSel, _cmbCpuSocket, lblCores, _txtCpuCores, lblThreads, _txtCpuThreads });
            pnl.Controls.Add(pnlSelection);

            return pnl;
        }

        private Panel CreateMainboardTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            // 1. Placa-Mãe
            var grpMb = CreateGroupBox("Placa-Mãe", new Point(8, 4), new Size(504, 126));
            AddLabelAndControl(grpMb, "Fabricante", _txtMbManufacturer = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 20), labelW: 95);
            AddLabelAndControl(grpMb, "Modelo", _txtMbModel = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 46), labelW: 95);
            AddLabelAndControl(grpMb, "Barramento", _txtMbBusSpecs = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 72), labelW: 95);
            AddLabelAndControl(grpMb, "Chipset", _txtMbChipset = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 98), labelW: 95);
            pnl.Controls.Add(grpMb);

            // 2. BIOS
            var grpBios = CreateGroupBox("BIOS", new Point(8, 134), new Size(504, 82));
            AddLabelAndControl(grpBios, "Marca", _txtBiosBrand = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 20), labelW: 95);
            AddLabelAndControl(grpBios, "Versão", _txtBiosVersion = CreateReadOnlyBox(new Size(160, 21)), new Point(10, 48), labelW: 95);
            AddLabelAndControl(grpBios, "Data", _txtBiosDate = CreateReadOnlyBox(new Size(160, 21)), new Point(285, 48), labelW: 45);
            pnl.Controls.Add(grpBios);

            // 3. Interface Gráfica
            var grpGpuBus = CreateGroupBox("Interface Gráfica (PCIe)", new Point(8, 220), new Size(504, 82));
            AddLabelAndControl(grpGpuBus, "Barramento", _txtGpuBus = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 20), labelW: 95);
            AddLabelAndControl(grpGpuBus, "Link Atual", _txtGpuLinkWidth = CreateReadOnlyBox(new Size(130, 21)), new Point(10, 48), labelW: 95);
            AddLabelAndControl(grpGpuBus, "Suporte Máx.", _txtGpuMaxLink = CreateReadOnlyBox(new Size(150, 21)), new Point(250, 48), labelW: 90);
            pnl.Controls.Add(grpGpuBus);

            return pnl;
        }

        private Panel CreateMemoryTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            // 1. Geral
            var grpGeneral = CreateGroupBox("Geral", new Point(8, 4), new Size(504, 116));
            AddLabelAndControl(grpGeneral, "Tipo", _txtMemType = CreateReadOnlyBox(new Size(140, 21)), new Point(10, 20), labelW: 85);
            AddLabelAndControl(grpGeneral, "Modo Canal", _txtMemChannel = CreateReadOnlyBox(new Size(154, 21)), new Point(250, 20), labelW: 85);
            AddLabelAndControl(grpGeneral, "Capacidade", _txtMemSize = CreateReadOnlyBox(new Size(140, 21)), new Point(10, 46), labelW: 85);
            AddLabelAndControl(grpGeneral, "Freq. Uncore", _txtMemUncoreFreq = CreateReadOnlyBox(new Size(154, 21)), new Point(250, 46), labelW: 85);
            AddLabelAndControl(grpGeneral, "Slots", _txtMemSlotsSummary = CreateReadOnlyBox(new Size(394, 21)), new Point(10, 72), labelW: 85);
            pnl.Controls.Add(grpGeneral);

            // 2. Frequências & Uso
            var grpTimings = CreateGroupBox("Frequências & Uso de Memória", new Point(8, 124), new Size(504, 120));
            AddLabelAndControl(grpTimings, "Freq. DRAM", _txtMemDramFreq = CreateReadOnlyBox(new Size(125, 21)), new Point(10, 20), labelW: 100);
            AddLabelAndControl(grpTimings, "FSB:DRAM", _txtMemFsbDram = CreateReadOnlyBox(new Size(154, 21)), new Point(255, 20), labelW: 80);

            var lblUsage = new Label { Text = "RAM em Uso:", Location = new Point(10, 52), Size = new Size(90, 18), TextAlign = ContentAlignment.MiddleLeft };
            _prgMemoryLoad = new ProgressBar { Location = new Point(105, 52), Size = new Size(265, 16), Maximum = 100 };
            _lblMemoryLoadText = new Label { Text = "0%", Location = new Point(376, 52), Size = new Size(118, 18), AutoSize = true };
            grpTimings.Controls.AddRange(new Control[] { lblUsage, _prgMemoryLoad, _lblMemoryLoadText });

            pnl.Controls.Add(grpTimings);

            return pnl;
        }

        private Panel CreateSpdTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            // 1. Seleção de Slot
            var grpSlot = CreateGroupBox("Seleção de Slot de Memória", new Point(8, 4), new Size(504, 54));
            var lblSlot = new Label { Text = "Slot:", Location = new Point(12, 18), Size = new Size(45, 18), TextAlign = ContentAlignment.MiddleLeft };
            _cmbSpdSlots = new ComboBox
            {
                Location = new Point(65, 15),
                Size = new Size(429, 22),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbSpdSlots.SelectedIndexChanged += (s, e) => PopulateSelectedSpdSlot();
            grpSlot.Controls.AddRange(new Control[] { lblSlot, _cmbSpdSlots });
            pnl.Controls.Add(grpSlot);

            // 2. Especificações do Módulo
            var grpModule = CreateGroupBox("Especificações do Módulo de Memória", new Point(8, 62), new Size(504, 250));
            AddLabelAndControl(grpModule, "Tamanho Módulo", _txtSpdModuleSize = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 20), labelW: 125);
            AddLabelAndControl(grpModule, "Largura Banda", _txtSpdMaxBandwidth = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 46), labelW: 125);
            AddLabelAndControl(grpModule, "Fabricante", _txtSpdManufacturer = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 72), labelW: 125);
            AddLabelAndControl(grpModule, "Número da Peça", _txtSpdPartNumber = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 98), labelW: 125);
            AddLabelAndControl(grpModule, "Número de Série", _txtSpdSerialNumber = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 124), labelW: 125);
            AddLabelAndControl(grpModule, "Localizador Banco", _txtSpdBankLocator = CreateReadOnlyBox(new Size(352, 21)), new Point(12, 150), labelW: 125);
            AddLabelAndControl(grpModule, "Ranks", _txtSpdRanks = CreateReadOnlyBox(new Size(120, 21)), new Point(12, 176), labelW: 125);
            AddLabelAndControl(grpModule, "Tensão", _txtSpdVoltage = CreateReadOnlyBox(new Size(154, 21)), new Point(280, 176), labelW: 55);

            pnl.Controls.Add(grpModule);
            return pnl;
        }

        private Panel CreateGraphicsTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            // 1. Seleção de Placa de Vídeo
            var grpSelect = CreateGroupBox("Seleção de Placa de Vídeo", new Point(8, 4), new Size(504, 54));
            _cmbGraphicsSelect = new ComboBox
            {
                Location = new Point(12, 16),
                Size = new Size(482, 22),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbGraphicsSelect.SelectedIndexChanged += (s, e) => PopulateSelectedGpu();
            grpSelect.Controls.Add(_cmbGraphicsSelect);
            pnl.Controls.Add(grpSelect);

            // 2. Especificações da GPU
            var grpGpu = CreateGroupBox("Especificações da GPU", new Point(8, 62), new Size(504, 122));
            AddLabelAndControl(grpGpu, "Nome da GPU", _txtGpuName = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 20), labelW: 95);
            AddLabelAndControl(grpGpu, "Fabricante", _txtGpuBoardManuf = CreateReadOnlyBox(new Size(150, 21)), new Point(10, 46), labelW: 95);
            AddLabelAndControl(grpGpu, "Codinome", _txtGpuCodeName = CreateReadOnlyBox(new Size(149, 21)), new Point(270, 46), labelW: 70);
            AddLabelAndControl(grpGpu, "Litografia", _txtGpuTechnology = CreateReadOnlyBox(new Size(150, 21)), new Point(10, 72), labelW: 95);
            AddLabelAndControl(grpGpu, "Revisão", _txtGpuRevision = CreateReadOnlyBox(new Size(149, 21)), new Point(270, 72), labelW: 70);
            pnl.Controls.Add(grpGpu);

            // 3. Driver & Memória de Vídeo
            var grpClocks = CreateGroupBox("Driver & Memória de Vídeo", new Point(8, 190), new Size(504, 122));
            AddLabelAndControl(grpClocks, "Versão Driver", _txtGpuDriverVer = CreateReadOnlyBox(new Size(150, 21)), new Point(10, 20), labelW: 95);
            AddLabelAndControl(grpClocks, "Data Driver", _txtGpuDriverDate = CreateReadOnlyBox(new Size(149, 21)), new Point(270, 20), labelW: 70);
            AddLabelAndControl(grpClocks, "VRAM Dedicada", _txtGpuVramSize = CreateReadOnlyBox(new Size(150, 21)), new Point(10, 46), labelW: 95);
            AddLabelAndControl(grpClocks, "Compartilhada", _txtGpuSharedMem = CreateReadOnlyBox(new Size(149, 21)), new Point(270, 46), labelW: 70);
            AddLabelAndControl(grpClocks, "Resolução", _txtGpuResolution = CreateReadOnlyBox(new Size(384, 21)), new Point(10, 72), labelW: 95);

            pnl.Controls.Add(grpClocks);
            return pnl;
        }

        private Panel CreateAboutTab()
        {
            var pnl = new Panel { AutoScroll = false, Dock = DockStyle.Fill };

            var grpSys = CreateGroupBox("Sistema Operacional & Ambiente", new Point(8, 4), new Size(504, 230));
            AddLabelAndControl(grpSys, "Sistema (SO)", _txtAboutOs = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 20), labelW: 115);
            AddLabelAndControl(grpSys, "Versão", _txtAboutVersion = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 46), labelW: 115);
            AddLabelAndControl(grpSys, "Compilação (Build)", _txtAboutBuild = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 72), labelW: 115);
            AddLabelAndControl(grpSys, "Arquitetura", _txtAboutArch = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 98), labelW: 115);
            AddLabelAndControl(grpSys, "Instalação", _txtAboutInstallDate = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 124), labelW: 115);
            AddLabelAndControl(grpSys, "Nome do PC", _txtAboutComputerName = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 150), labelW: 115);
            AddLabelAndControl(grpSys, "Usuário Ativo", _txtAboutUserName = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 176), labelW: 115);
            AddLabelAndControl(grpSys, "Uptime", _txtAboutUptime = CreateReadOnlyBox(new Size(362, 21)), new Point(12, 202), labelW: 115);
            pnl.Controls.Add(grpSys);

            // Botões de Ação
            var pnlActions = new Panel { Location = new Point(8, 240), Size = new Size(504, 45), BackColor = Color.Transparent };

            _btnRefreshAll = new Button
            {
                Text = "🔄 Atualizar Informações (F5)",
                Location = new Point(10, 8),
                Size = new Size(220, 28),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            _btnRefreshAll.Click += (s, e) => RefreshHardwareData(true);

            _btnCopyReport = new Button
            {
                Text = "📋 Copiar Relatório",
                Location = new Point(240, 8),
                Size = new Size(180, 28),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            _btnCopyReport.Click += (s, e) => CopyHardwareReport();

            pnlActions.Controls.AddRange(new Control[] { _btnRefreshAll, _btnCopyReport });
            pnl.Controls.Add(pnlActions);

            return pnl;
        }

        #endregion

        #region HELPERS DE CRIAÇÃO VISUAL

        private GroupBox CreateGroupBox(string title, Point loc, Size sz)
        {
            var grp = new GroupBox
            {
                Text = title,
                Location = loc,
                Size = sz,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
            return grp;
        }

        private TextBox CreateReadOnlyBox(Size sz)
        {
            return new TextBox
            {
                Size = sz,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.25F, FontStyle.Regular),
                Cursor = Cursors.IBeam
            };
        }

        private void AddLabelAndControl(Control parent, string labelText, Control ctrl, Point loc, int labelW = 75)
        {
            var lbl = new Label
            {
                Text = labelText,
                Location = new Point(loc.X, loc.Y + 2),
                Size = new Size(labelW, 18),
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            };
            ctrl.Location = new Point(loc.X + labelW + 4, loc.Y);
            parent.Controls.Add(lbl);
            parent.Controls.Add(ctrl);
        }

        private void AddFixedPair(Control parent, string labelText, Control ctrl, Point loc, int labelW)
        {
            var lbl = new Label
            {
                Text = labelText,
                Location = new Point(loc.X, loc.Y + 2),
                Size = new Size(labelW, 18),
                Font = new Font("Segoe UI", 7.75F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            };
            ctrl.Location = new Point(loc.X + labelW + 2, loc.Y);
            parent.Controls.Add(lbl);
            parent.Controls.Add(ctrl);
        }

        #endregion

        #region CARREGAMENTO DE DADOS E POVOAMENTO

        public async void RefreshHardwareData(bool force)
        {
            try
            {
                _lblStatusLoading.Visible = true;
                _btnRefreshAll.Enabled = false;

                var snap = await SystemInfoService.GetSnapshotAsync(force);
                _snapshot = snap;

                PopulateAllTabs(snap);
            }
            catch (Exception ex)
            {
                Master.biblioteca.Notification("error", "Erro Hardware", ex.Message);
            }
            finally
            {
                _lblStatusLoading.Visible = false;
                _btnRefreshAll.Enabled = true;
            }
        }

        private void PopulateAllTabs(SystemInfoSnapshot s)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => PopulateAllTabs(s)));
                return;
            }

            // CPU Tab
            _txtCpuName.Text = s.Cpu.ProcessorName;
            _txtCpuCodeName.Text = s.Cpu.CodeName;
            _txtCpuMaxTdp.Text = s.Cpu.MaxTdp;
            _txtCpuPackage.Text = s.Cpu.Package;
            _txtCpuTechnology.Text = s.Cpu.Technology;
            _txtCpuCoreVoltage.Text = s.Cpu.CoreVoltage;
            _txtCpuSpecification.Text = s.Cpu.Specification;
            _txtCpuFamily.Text = s.Cpu.Family;
            _txtCpuModel.Text = s.Cpu.Model;
            _txtCpuStepping.Text = s.Cpu.Stepping;
            _txtCpuExtFamily.Text = s.Cpu.ExtFamily;
            _txtCpuExtModel.Text = s.Cpu.ExtModel;
            _txtCpuRevision.Text = s.Cpu.Revision;
            _txtCpuInstructions.Text = s.Cpu.Instructions;

            _txtCpuCoreSpeed.Text = s.Cpu.CoreSpeed;
            _txtCpuMultiplier.Text = s.Cpu.Multiplier;
            _txtCpuBusSpeed.Text = s.Cpu.BusSpeed;
            _txtCpuRatedFsb.Text = s.Cpu.RatedFsb;

            _txtCpuL1Data.Text = s.Cpu.L1Data;
            _txtCpuL1Inst.Text = s.Cpu.L1Inst;
            _txtCpuL2.Text = s.Cpu.Level2;
            _txtCpuL3.Text = s.Cpu.Level3;

            _txtCpuCores.Text = s.Cpu.Cores.ToString();
            _txtCpuThreads.Text = s.Cpu.Threads.ToString();

            // Mainboard Tab
            _txtMbManufacturer.Text = s.Mainboard.Manufacturer;
            _txtMbModel.Text = s.Mainboard.Model;
            _txtMbBusSpecs.Text = s.Mainboard.BusSpecs;
            _txtMbChipset.Text = s.Mainboard.Chipset;

            _txtBiosBrand.Text = s.Mainboard.BiosBrand;
            _txtBiosVersion.Text = s.Mainboard.BiosVersion;
            _txtBiosDate.Text = s.Mainboard.BiosDate;

            _txtGpuBus.Text = s.Mainboard.GpuInterfaceBus;
            _txtGpuLinkWidth.Text = s.Mainboard.CurrentLinkWidth;
            _txtGpuMaxLink.Text = s.Mainboard.MaxSupportedLinkWidth;

            // Memory Tab
            _txtMemType.Text = s.Memory.Type;
            _txtMemChannel.Text = s.Memory.Channel;
            _txtMemSize.Text = s.Memory.Size;
            _txtMemUncoreFreq.Text = s.Memory.UncoreFrequency;
            _txtMemDramFreq.Text = s.Memory.DramFrequency;
            _txtMemFsbDram.Text = s.Memory.FsbDram;
            _txtMemSlotsSummary.Text = s.Memory.SlotsSummary;

            _prgMemoryLoad.Value = Math.Clamp((int)s.Memory.MemoryLoadPercent, 0, 100);
            _lblMemoryLoadText.Text = $"{s.Memory.MemoryLoadPercent}% ({Format.Bytes(s.Memory.TotalPhysicalBytes - s.Memory.AvailablePhysicalBytes)} / {Format.Bytes(s.Memory.TotalPhysicalBytes)})";

            // SPD Tab
            _cmbSpdSlots.Items.Clear();
            if (s.SpdSlots.Count > 0)
            {
                for (int i = 0; i < s.SpdSlots.Count; i++)
                {
                    _cmbSpdSlots.Items.Add($"Slot #{i + 1} - {s.SpdSlots[i].SlotName} ({s.SpdSlots[i].ModuleSize})");
                }
                _cmbSpdSlots.SelectedIndex = 0;
            }
            else
            {
                _cmbSpdSlots.Items.Add("Nenhum módulo SPD detectado");
                _cmbSpdSlots.SelectedIndex = 0;
            }

            // Graphics Tab
            _cmbGraphicsSelect.Items.Clear();
            if (s.GraphicsCards.Count > 0)
            {
                foreach (var g in s.GraphicsCards)
                {
                    _cmbGraphicsSelect.Items.Add(g.Name);
                }
                _cmbGraphicsSelect.SelectedIndex = 0;
            }
            else
            {
                _cmbGraphicsSelect.Items.Add("Nenhum adaptador gráfico detectado");
                _cmbGraphicsSelect.SelectedIndex = 0;
            }

            // About Tab
            _txtAboutOs.Text = s.System.OsCaption;
            _txtAboutVersion.Text = s.System.OsVersion;
            _txtAboutBuild.Text = s.System.OsBuild;
            _txtAboutArch.Text = s.System.OsArchitecture;
            _txtAboutInstallDate.Text = s.System.InstallDate;
            _txtAboutComputerName.Text = s.System.ComputerName;
            _txtAboutUserName.Text = s.System.UserName;
            _txtAboutUptime.Text = s.System.Uptime;
        }

        private void PopulateSelectedSpdSlot()
        {
            if (_snapshot == null || _cmbSpdSlots.SelectedIndex < 0) return;
            if (_cmbSpdSlots.SelectedIndex >= _snapshot.SpdSlots.Count)
            {
                _txtSpdModuleSize.Text = "N/A";
                _txtSpdMaxBandwidth.Text = "N/A";
                _txtSpdManufacturer.Text = "N/A";
                _txtSpdPartNumber.Text = "N/A";
                _txtSpdSerialNumber.Text = "N/A";
                _txtSpdBankLocator.Text = "N/A";
                _txtSpdRanks.Text = "N/A";
                _txtSpdVoltage.Text = "N/A";
                return;
            }

            var slot = _snapshot.SpdSlots[_cmbSpdSlots.SelectedIndex];
            _txtSpdModuleSize.Text = slot.ModuleSize;
            _txtSpdMaxBandwidth.Text = slot.MaxBandwidth;
            _txtSpdManufacturer.Text = slot.Manufacturer;
            _txtSpdPartNumber.Text = slot.PartNumber;
            _txtSpdSerialNumber.Text = slot.SerialNumber;
            _txtSpdBankLocator.Text = slot.BankLocator;
            _txtSpdRanks.Text = slot.Ranks;
            _txtSpdVoltage.Text = slot.Voltage;
        }

        private void PopulateSelectedGpu()
        {
            if (_snapshot == null || _cmbGraphicsSelect.SelectedIndex < 0) return;
            if (_cmbGraphicsSelect.SelectedIndex >= _snapshot.GraphicsCards.Count) return;

            var gpu = _snapshot.GraphicsCards[_cmbGraphicsSelect.SelectedIndex];
            _txtGpuName.Text = gpu.Name;
            _txtGpuBoardManuf.Text = gpu.BoardManuf;
            _txtGpuCodeName.Text = gpu.CodeName;
            _txtGpuTechnology.Text = gpu.Technology;
            _txtGpuRevision.Text = gpu.Revision;

            _txtGpuDriverVer.Text = gpu.DriverVersion;
            _txtGpuDriverDate.Text = gpu.DriverDate;
            _txtGpuVramSize.Text = gpu.MemorySize;
            _txtGpuSharedMem.Text = gpu.SharedMemory;
            _txtGpuResolution.Text = gpu.Resolution;
        }

        private void CopyHardwareReport()
        {
            if (_snapshot == null) return;
            try
            {
                string report = $"""
                ====================================================
                PR PERFORMANCE CONTROL - RELATÓRIO DE HARDWARE (CPU-Z)
                ====================================================
                Processador (CPU):
                  Nome: {_snapshot.Cpu.ProcessorName}
                  Codinome: {_snapshot.Cpu.CodeName} ({_snapshot.Cpu.Technology})
                  Soquete: {_snapshot.Cpu.Package} | TDP Máximo: {_snapshot.Cpu.MaxTdp}
                  Frequência: {_snapshot.Cpu.CoreSpeed} (Mult: {_snapshot.Cpu.Multiplier})
                  Núcleos: {_snapshot.Cpu.Cores} | Threads: {_snapshot.Cpu.Threads}
                  Caches: L1D: {_snapshot.Cpu.L1Data} | L1I: {_snapshot.Cpu.L1Inst} | L2: {_snapshot.Cpu.Level2} | L3: {_snapshot.Cpu.Level3}
                  Instruções: {_snapshot.Cpu.Instructions}

                Placa-Mãe (Motherboard):
                  Fabricante: {_snapshot.Mainboard.Manufacturer}
                  Modelo: {_snapshot.Mainboard.Model}
                  Chipset: {_snapshot.Mainboard.Chipset}
                  BIOS: {_snapshot.Mainboard.BiosBrand} v{_snapshot.Mainboard.BiosVersion} ({_snapshot.Mainboard.BiosDate})

                Memória RAM:
                  Total: {_snapshot.Memory.Size} ({_snapshot.Memory.Type} {_snapshot.Memory.Channel})
                  Slots: {_snapshot.Memory.SlotsSummary}
                  Frequência: {_snapshot.Memory.DramFrequency}

                Adaptadores de Vídeo (Graphics):
                {string.Join(Environment.NewLine, _snapshot.GraphicsCards.Select(g => $"  - {g.Name} ({g.MemorySize} VRAM, Driver {g.DriverVersion})"))}

                Sistema Operacional:
                  {_snapshot.System.OsCaption} ({_snapshot.System.OsArchitecture}) Build {_snapshot.System.OsBuild}
                  PC: {_snapshot.System.ComputerName} | Usuário: {_snapshot.System.UserName}
                ====================================================
                """;

                Clipboard.SetText(report);
                Master.biblioteca.Notification("success", "Copiado!", "Relatório completo de especificações copiado para a Área de Transferência.");
            }
            catch (Exception ex)
            {
                Master.biblioteca.Notification("error", "Erro ao Copiar", ex.Message);
            }
        }

        #endregion

        #region TEMA E ESTILO (DARK / DAY)

        public void ApplyTheme(bool isDark)
        {
            _isDark = isDark;
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;
            Color boxBg = isDark ? Color.FromArgb(28, 28, 28) : Color.White;
            Color border = isDark ? Color.FromArgb(60, 60, 60) : Color.FromArgb(190, 190, 190);
            Color accent = Master.biblioteca.borderColor;

            this.BackColor = bg;
            _pnlContent.BackColor = bg;
            _pnlTabBar.BackColor = bg;

            ApplyThemeRecursive(this, bg, fg, boxBg, border, accent);
            SelectTab(_activeTabIndex);
        }

        private void ApplyThemeRecursive(Control parent, Color bg, Color fg, Color boxBg, Color border, Color accent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is GroupBox grp)
                {
                    grp.ForeColor = accent;
                    ApplyThemeRecursive(grp, bg, fg, boxBg, border, accent);
                }
                else if (c is TextBox txt)
                {
                    txt.BackColor = boxBg;
                    txt.ForeColor = fg;
                    txt.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is ComboBox cmb)
                {
                    cmb.BackColor = boxBg;
                    cmb.ForeColor = fg;
                }
                else if (c is Label lbl && lbl != _lblStatusLoading && lbl != _lblMemoryLoadText)
                {
                    lbl.ForeColor = fg;
                }
                else if (c is Button btn && btn.Parent != _pnlTabBar)
                {
                    btn.BackColor = _isDark ? Color.FromArgb(48, 48, 48) : Color.FromArgb(230, 230, 230);
                    btn.ForeColor = fg;
                    btn.FlatAppearance.BorderColor = _isDark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(200, 200, 200);
                }
                else if (c.HasChildren && c != _pnlTabBar)
                {
                    ApplyThemeRecursive(c, bg, fg, boxBg, border, accent);
                }
            }
        }

        #endregion
    }
}
