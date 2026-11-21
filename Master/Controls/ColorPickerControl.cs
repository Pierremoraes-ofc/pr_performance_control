using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Master.Services;

namespace Master.Controls
{
    public class ColorPickerControl : UserControl
    {
        private Color _activeColor = Color.FromArgb(7, 85, 134);
        private PickeForm? _pickerForm;
        private bool _isPickerActive = false;
        public bool IsPickerActive => _isPickerActive;

        // Header
        private IconPictureBox _picHeaderIcon;
        private Label _lblHeaderTitle;

        // Barra de Ação
        private IconButton _btnTogglePicker;
        private CheckBox _chkRgbMode;
        private IconButton _btnCopy;
        private IconButton _btnClearHistory;
        private IconButton _btnConfigHotkey;

        // Card da Cor Selecionada (ColorMaster)
        private Label _lblActiveColorTitle;
        private Panel _pnlColorMaster;
        private Label _lblColorMasterText;

        // Histórico com ScrollBar Customizada
        private Label _lblHistoryTitle;
        private Panel _pnlHistoryContainer;
        private Panel _pnlHistoryContent;
        private Panel _pnlScrollTrack;
        private Panel _pnlScrollThumb;
        private bool _isDraggingThumb = false;
        private int _dragStartY = 0;
        private int _dragStartThumbY = 0;
        private int _scrollOffset = 0;
        private List<Panel> _historyBoxes = new List<Panel>();

        // Coluna Direita (Variações de Tom - 17 Tons)
        private Panel _pnlRightColumn;
        private Label _lblTonesTitle;
        private Panel[] _toneStrips = new Panel[17];

        private ToolTip _toolTip;

        public ColorPickerControl()
        {
            this.DoubleBuffered = true;
            this.Size = new Size(520, 394);
            _toolTip = new ToolTip();

            InitializeComponents();
            LoadFromSettings();
            ApplyTheme(Master.biblioteca.DayNight == 1);
            ApplyLanguage();
        }

        private void InitializeComponents()
        {
            // 1. Cabeçalho
            _picHeaderIcon = new IconPictureBox
            {
                Location = new Point(14, 10),
                Size = new Size(24, 24),
                IconChar = IconChar.EyeDropper,
                IconSize = 22,
                IconColor = Color.FromArgb(0, 180, 240),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.CenterImage
            };

            _lblHeaderTitle = new Label
            {
                Location = new Point(44, 10),
                Size = new Size(200, 24),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "Color Picker",
                TextAlign = ContentAlignment.MiddleLeft
            };

            // 2. Botão Ativar/Desativar
            _btnTogglePicker = new IconButton
            {
                Location = new Point(14, 40),
                Size = new Size(180, 32),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                IconChar = IconChar.EyeDropper,
                IconSize = 16,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Ativar Captura (Ctrl+X)"
            };
            _btnTogglePicker.FlatAppearance.BorderSize = 1;
            _btnTogglePicker.Click += (s, e) => TogglePicker();

            // 3. Checkbox RGB / Hex
            _chkRgbMode = new CheckBox
            {
                Location = new Point(204, 45),
                Size = new Size(110, 22),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.White,
                Text = "RGB Color",
                Checked = true,
                Cursor = Cursors.Hand
            };
            _chkRgbMode.CheckedChanged += (s, e) =>
            {
                JsonConfigService.Settings.ColorPickerRgbMode = _chkRgbMode.Checked;
                JsonConfigService.SaveSettings();
                RefreshColorDisplays();
            };

            // 4. Botão Copiar
            _btnCopy = new IconButton
            {
                Location = new Point(14, 78),
                Size = new Size(88, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.Copy,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Copiar"
            };
            _btnCopy.FlatAppearance.BorderSize = 1;
            _btnCopy.Click += (s, e) => CopyActiveColorToClipboard();

            // 5. Botão Limpar Histórico
            _btnClearHistory = new IconButton
            {
                Location = new Point(106, 78),
                Size = new Size(88, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.Trash,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Limpar"
            };
            _btnClearHistory.FlatAppearance.BorderSize = 1;
            _btnClearHistory.Click += (s, e) => ClearHistory();

            // 5.1. Botão Configurar Atalho
            _btnConfigHotkey = new IconButton
            {
                Location = new Point(198, 78),
                Size = new Size(116, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                IconChar = IconChar.Keyboard,
                IconSize = 13,
                IconColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                Text = "Atalho"
            };
            _btnConfigHotkey.FlatAppearance.BorderSize = 1;
            _btnConfigHotkey.Click += (s, e) => OpenHotkeyConfigDialog();
            _toolTip.SetToolTip(_btnConfigHotkey, "Configurar atalho de captura de cores");

            // 6. Card ColorMaster (Grande Exibidor)
            _lblActiveColorTitle = new Label
            {
                Location = new Point(14, 110),
                Size = new Size(300, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 190, 205),
                Text = "COR ATIVA (CLIQUE PARA COPIAR):"
            };

            _pnlColorMaster = new Panel
            {
                Location = new Point(14, 128),
                Size = new Size(300, 36),
                BackColor = _activeColor,
                Cursor = Cursors.Hand,
                BorderStyle = BorderStyle.FixedSingle
            };
            _pnlColorMaster.Click += (s, e) => CopyActiveColorToClipboard();

            _lblColorMasterText = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _lblColorMasterText.Click += (s, e) => CopyActiveColorToClipboard();
            _pnlColorMaster.Controls.Add(_lblColorMasterText);
            _toolTip.SetToolTip(_pnlColorMaster, "Clique para copiar o código desta cor");
            _toolTip.SetToolTip(_lblColorMasterText, "Clique para copiar o código desta cor");

            // 7. Histórico Recente com ScrollBar Customizada
            _lblHistoryTitle = new Label
            {
                Location = new Point(14, 172),
                Size = new Size(300, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 190, 205),
                Text = "HISTÓRICO RECENTE:"
            };

            _pnlHistoryContainer = new Panel
            {
                Location = new Point(14, 190),
                Size = new Size(300, 194),
                BackColor = Color.Transparent
            };

            _pnlHistoryContent = new Panel
            {
                Location = new Point(0, 0),
                Width = 288,
                Height = 0,
                BackColor = Color.Transparent
            };

            _pnlScrollTrack = new Panel
            {
                Location = new Point(292, 0),
                Size = new Size(6, 194),
                BackColor = Color.FromArgb(28, 30, 36),
                Visible = false,
                Cursor = Cursors.Hand
            };

            _pnlScrollThumb = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(6, 30),
                BackColor = Color.FromArgb(80, 85, 100),
                Cursor = Cursors.Hand
            };
            _pnlScrollTrack.Controls.Add(_pnlScrollThumb);

            _pnlHistoryContainer.Controls.Add(_pnlHistoryContent);
            _pnlHistoryContainer.Controls.Add(_pnlScrollTrack);

            _pnlHistoryContainer.MouseWheel += OnHistoryMouseWheel;
            _pnlHistoryContent.MouseWheel += OnHistoryMouseWheel;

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
                if (_isDraggingThumb)
                {
                    int diff = Cursor.Position.Y - _dragStartY;
                    int visibleH = _pnlHistoryContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int newThumbTop = Math.Clamp(_dragStartThumbY + diff, 0, maxThumbTop);
                    _pnlScrollThumb.Top = newThumbTop;

                    int contentH = _pnlHistoryContent.Height;
                    int maxScroll = Math.Max(0, contentH - visibleH);
                    if (maxThumbTop > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _pnlHistoryContent.Top = -_scrollOffset;
                    }
                }
            };
            _pnlScrollThumb.MouseUp += (s, e) => _isDraggingThumb = false;

            _pnlScrollTrack.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    int visibleH = _pnlHistoryContainer.Height;
                    int thumbH = _pnlScrollThumb.Height;
                    int maxThumbTop = visibleH - thumbH;
                    int clickY = e.Y - (thumbH / 2);
                    int newThumbTop = Math.Clamp(clickY, 0, maxThumbTop);
                    _pnlScrollThumb.Top = newThumbTop;

                    int contentH = _pnlHistoryContent.Height;
                    int maxScroll = Math.Max(0, contentH - visibleH);
                    if (maxThumbTop > 0)
                    {
                        _scrollOffset = (int)((float)newThumbTop / maxThumbTop * maxScroll);
                        _pnlHistoryContent.Top = -_scrollOffset;
                    }
                }
            };

            // 8. Coluna Direita (Variações de Tom - 17 Tons)
            _pnlRightColumn = new Panel
            {
                Location = new Point(328, 10),
                Size = new Size(180, 374),
                BackColor = Color.Transparent
            };

            _lblTonesTitle = new Label
            {
                Location = new Point(0, 0),
                Size = new Size(180, 18),
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 190, 205),
                Text = "17 TONS (AQUARELA):",
                TextAlign = ContentAlignment.MiddleLeft
            };
            _pnlRightColumn.Controls.Add(_lblTonesTitle);

            int stripY = 22;
            int stripH = 19;
            int stripW = 176;

            for (int i = 0; i < 17; i++)
            {
                var strip = new Panel
                {
                    Location = new Point(2, stripY + (i * stripH)),
                    Size = new Size(stripW, stripH - 1),
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand
                };

                int index = i;
                strip.Click += (s, e) =>
                {
                    SetActiveColor(strip.BackColor);
                    CopyActiveColorToClipboard();
                };

                _toneStrips[i] = strip;
                _pnlRightColumn.Controls.Add(strip);
            }

            // Adiciona todos os controles
            this.Controls.Add(_picHeaderIcon);
            this.Controls.Add(_lblHeaderTitle);
            this.Controls.Add(_btnTogglePicker);
            this.Controls.Add(_chkRgbMode);
            this.Controls.Add(_btnCopy);
            this.Controls.Add(_btnClearHistory);
            this.Controls.Add(_btnConfigHotkey);
            this.Controls.Add(_lblActiveColorTitle);
            this.Controls.Add(_pnlColorMaster);
            this.Controls.Add(_lblHistoryTitle);
            this.Controls.Add(_pnlHistoryContainer);
            this.Controls.Add(_pnlRightColumn);
        }

        private void LoadFromSettings()
        {
            _chkRgbMode.Checked = JsonConfigService.Settings.ColorPickerRgbMode;

            if (!string.IsNullOrEmpty(JsonConfigService.Settings.ColorPickerLastColor))
            {
                _activeColor = ParseColor(JsonConfigService.Settings.ColorPickerLastColor);
            }

            RebuildHistoryUi();
            RefreshColorDisplays();
        }

        public void SetActiveColor(Color c)
        {
            _activeColor = c;
            JsonConfigService.Settings.ColorPickerLastColor = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            JsonConfigService.SaveSettings();

            RefreshColorDisplays();
        }

        public void AddColorToHistory(Color c)
        {
            SetActiveColor(c);

            string hex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            var history = JsonConfigService.Settings.ColorPickerHistory;

            history.RemoveAll(x => x.Equals(hex, StringComparison.OrdinalIgnoreCase));
            history.Insert(0, hex);

            if (history.Count > 10)
                history.RemoveRange(10, history.Count - 10);

            JsonConfigService.SaveSettings();
            RebuildHistoryUi();
        }

        public void RebuildHistoryUi()
        {
            _pnlHistoryContent.SuspendLayout();
            _pnlHistoryContent.Controls.Clear();
            _historyBoxes.Clear();

            var history = JsonConfigService.Settings.ColorPickerHistory;
            int itemH = 28;
            int itemGap = 4;
            int totalH = history.Count * (itemH + itemGap);
            _pnlHistoryContent.Height = totalH;

            for (int i = 0; i < history.Count; i++)
            {
                string hex = history[i];
                Color c = ParseColor(hex);
                var row = new Panel
                {
                    Location = new Point(0, i * (itemH + itemGap)),
                    Size = new Size(286, itemH),
                    BackColor = c,
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand
                };

                Color textCol = GetHighContrastColor(c);
                var lbl = new Label
                {
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = textCol,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    Text = FormatColor(c)
                };

                row.Click += (s, e) =>
                {
                    SetActiveColor(c);
                    CopyActiveColorToClipboard();
                };
                lbl.Click += (s, e) =>
                {
                    SetActiveColor(c);
                    CopyActiveColorToClipboard();
                };

                row.MouseWheel += OnHistoryMouseWheel;
                lbl.MouseWheel += OnHistoryMouseWheel;

                _toolTip.SetToolTip(row, $"Clique para selecionar {FormatColor(c)} e copiar");
                _toolTip.SetToolTip(lbl, $"Clique para selecionar {FormatColor(c)} e copiar");

                row.Controls.Add(lbl);
                _historyBoxes.Add(row);
                _pnlHistoryContent.Controls.Add(row);
            }

            _pnlHistoryContent.ResumeLayout();
            UpdateScroll();
        }

        private void OnHistoryMouseWheel(object? sender, MouseEventArgs e)
        {
            int visibleH = _pnlHistoryContainer.Height;
            int contentH = _pnlHistoryContent.Height;
            int maxScroll = Math.Max(0, contentH - visibleH);
            if (maxScroll <= 0) return;

            int scrollStep = 32;
            _scrollOffset = Math.Clamp(_scrollOffset - (e.Delta > 0 ? scrollStep : -scrollStep), 0, maxScroll);
            UpdateScroll();
        }

        private void UpdateScroll()
        {
            int visibleH = _pnlHistoryContainer.Height;
            int contentH = _pnlHistoryContent.Height;
            int maxScroll = Math.Max(0, contentH - visibleH);

            if (maxScroll > 0)
            {
                _pnlScrollTrack.Visible = true;
                _scrollOffset = Math.Clamp(_scrollOffset, 0, maxScroll);
                _pnlHistoryContent.Top = -_scrollOffset;

                int thumbH = Math.Max(24, (visibleH * visibleH) / contentH);
                _pnlScrollThumb.Height = thumbH;
                int maxThumbTop = visibleH - thumbH;
                int thumbTop = maxThumbTop > 0 ? (int)((float)_scrollOffset / maxScroll * maxThumbTop) : 0;
                _pnlScrollThumb.Top = Math.Clamp(thumbTop, 0, maxThumbTop);
            }
            else
            {
                _pnlScrollTrack.Visible = false;
                _scrollOffset = 0;
                _pnlHistoryContent.Top = 0;
            }
        }

        private void ClearHistory()
        {
            JsonConfigService.Settings.ColorPickerHistory.Clear();
            JsonConfigService.SaveSettings();
            _scrollOffset = 0;
            RebuildHistoryUi();
        }

        private void RefreshColorDisplays()
        {
            // Atualiza Card Master
            _pnlColorMaster.BackColor = _activeColor;
            _lblColorMasterText.ForeColor = GetHighContrastColor(_activeColor);
            _lblColorMasterText.Text = FormatColor(_activeColor);

            // Atualiza textos do histórico para o modo RGB / Hex
            foreach (Panel row in _historyBoxes)
            {
                if (row.Controls.Count > 0 && row.Controls[0] is Label lbl)
                {
                    lbl.Text = FormatColor(row.BackColor);
                    lbl.ForeColor = GetHighContrastColor(row.BackColor);
                }
            }

            // Atualiza as 17 Variações de Tom (Aquarela)
            // 8 Tons Mais Claros (0..7), Centro (8 = Original), 8 Tons Mais Escuros (9..16)
            for (int i = 0; i < 8; i++)
            {
                int step = (8 - i) * 15; // 120, 105, 90, 75, 60, 45, 30, 15
                Color lightTone = Lighten(_activeColor, step);
                _toneStrips[i].BackColor = lightTone;
                _toolTip.SetToolTip(_toneStrips[i], $"Tom Claro +{step}: {FormatColor(lightTone)}");
            }

            _toneStrips[8].BackColor = _activeColor;
            _toolTip.SetToolTip(_toneStrips[8], $"Tom Original: {FormatColor(_activeColor)}");

            for (int i = 0; i < 8; i++)
            {
                int step = (i + 1) * 15; // 15, 30, 45, 60, 75, 90, 105, 120
                Color darkTone = Darken(_activeColor, step);
                _toneStrips[9 + i].BackColor = darkTone;
                _toolTip.SetToolTip(_toneStrips[9 + i], $"Tom Escuro -{step}: {FormatColor(darkTone)}");
            }
        }

        private string FormatColor(Color c)
        {
            if (_chkRgbMode.Checked)
                return $"{c.R}, {c.G}, {c.B}";
            else
                return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        }

        private static Color ParseColor(string hex)
        {
            try
            {
                if (hex.StartsWith("#"))
                    return ColorTranslator.FromHtml(hex);
                return Color.FromArgb(7, 85, 134);
            }
            catch
            {
                return Color.FromArgb(7, 85, 134);
            }
        }

        private static Color GetHighContrastColor(Color c)
        {
            // Fórmula padrão de luminância perceptiva
            double luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
            return luminance > 130 ? Color.FromArgb(20, 20, 25) : Color.White;
        }

        private static Color Lighten(Color c, int amount)
        {
            return Color.FromArgb(
                Math.Min(255, c.R + amount),
                Math.Min(255, c.G + amount),
                Math.Min(255, c.B + amount)
            );
        }

        private static Color Darken(Color c, int amount)
        {
            return Color.FromArgb(
                Math.Max(0, c.R - amount),
                Math.Max(0, c.G - amount),
                Math.Max(0, c.B - amount)
            );
        }



        private void CopyActiveColorToClipboard()
        {
            string code = FormatColor(_activeColor);
            try
            {
                Clipboard.SetText(code);
                string title = LanguageManager.Get("rato.colorpicker.copied_toast");
                if (string.IsNullOrWhiteSpace(title) || title.StartsWith("rato.")) title = "Cor Copiada!";
                Master.biblioteca.Notification("success", title, code);
            }
            catch { }
        }

        public void TogglePicker()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(TogglePicker));
                return;
            }

            if (_isPickerActive)
            {
                StopPicker();
            }
            else
            {
                StartPicker();
            }
        }

        public void StartPicker()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(StartPicker));
                return;
            }

            if (_pickerForm == null || _pickerForm.IsDisposed)
            {
                _pickerForm = new PickeForm();
                _pickerForm.ColorPicked += (c) =>
                {
                    this.BeginInvoke(new Action(() =>
                    {
                        AddColorToHistory(c);
                        CopyActiveColorToClipboard();
                    }));
                };
                _pickerForm.PickerCancelled += () =>
                {
                    this.BeginInvoke(new Action(() => StopPicker()));
                };
            }

            _isPickerActive = true;
            UpdatePickerButtonText();
            _btnTogglePicker.ForeColor = Color.FromArgb(0, 255, 128);
            _btnTogglePicker.IconColor = Color.FromArgb(0, 255, 128);
            _btnTogglePicker.BackColor = Color.FromArgb(20, 48, 32);
            _btnTogglePicker.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 100);
            _pickerForm.Start();
        }

        public void StopPicker()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(StopPicker));
                return;
            }

            _isPickerActive = false;
            _pickerForm?.Stop();
            UpdatePickerButtonText();
            ApplyTheme(Master.biblioteca.DayNight == 1);
        }

        private void UpdatePickerButtonText()
        {
            string combo = JsonConfigService.Settings.HotkeyColorPicker;
            if (string.IsNullOrWhiteSpace(combo)) combo = "Ctrl + X";
            _btnTogglePicker.Text = _isPickerActive
                ? $"Captura: ON ({combo})"
                : $"Ativar Captura ({combo})";
        }

        private void OpenHotkeyConfigDialog()
        {
            using var dlg = new Master.Forms.ColorPickerHotkeyForm();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                UpdatePickerButtonText();
                if (_isPickerActive && _pickerForm != null && !_pickerForm.IsDisposed)
                {
                    _pickerForm.Stop();
                    _pickerForm.Start();
                }
            }
        }

        public void ApplyLanguage()
        {
            _lblHeaderTitle.Text = LanguageManager.Get("rato.colorpicker.title");
            _chkRgbMode.Text = LanguageManager.Get("rato.colorpicker.rgb_checkbox");
            UpdatePickerButtonText();
            _btnCopy.Text = LanguageManager.Get("rato.colorpicker.btn_copy");
            _btnClearHistory.Text = LanguageManager.Get("rato.colorpicker.btn_clear");
            _lblHistoryTitle.Text = LanguageManager.Get("rato.colorpicker.recent_history");
            _lblTonesTitle.Text = LanguageManager.Get("rato.colorpicker.tonal_variations");
        }

        public void ApplyTheme(bool isDark)
        {
            Color bg = isDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(224, 224, 224);
            Color fg = isDark ? Color.White : Color.Black;
            Color themeBorder = Master.biblioteca.borderColor;
            Color btnBg = isDark ? Color.FromArgb(48, 48, 48) : Color.FromArgb(230, 230, 230);
            Color btnBorder = isDark ? Color.FromArgb(58, 58, 58) : Color.FromArgb(200, 200, 200);

            this.BackColor = bg;

            _lblHeaderTitle.ForeColor = themeBorder;
            _chkRgbMode.ForeColor = fg;
            _lblActiveColorTitle.ForeColor = themeBorder;
            _lblHistoryTitle.ForeColor = themeBorder;
            _lblTonesTitle.ForeColor = themeBorder;

            if (!_isPickerActive)
            {
                _btnTogglePicker.BackColor = btnBg;
                _btnTogglePicker.ForeColor = fg;
                _btnTogglePicker.IconColor = fg;
                _btnTogglePicker.FlatAppearance.BorderColor = btnBorder;
            }

            _btnCopy.BackColor = btnBg;
            _btnCopy.ForeColor = fg;
            _btnCopy.IconColor = fg;
            _btnCopy.FlatAppearance.BorderColor = btnBorder;

            _btnClearHistory.BackColor = btnBg;
            _btnClearHistory.ForeColor = fg;
            _btnClearHistory.IconColor = fg;
            _btnClearHistory.IconChar = IconChar.Trash;
            _btnClearHistory.IconSize = 13;
            _btnClearHistory.FlatAppearance.BorderColor = btnBorder;

            if (_btnConfigHotkey != null)
            {
                _btnConfigHotkey.BackColor = btnBg;
                _btnConfigHotkey.ForeColor = fg;
                _btnConfigHotkey.IconColor = fg;
                _btnConfigHotkey.FlatAppearance.BorderColor = btnBorder;
            }

            if (_pnlScrollTrack != null)
            {
                _pnlScrollTrack.BackColor = isDark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(215, 215, 215);
            }
            if (_pnlScrollThumb != null)
            {
                _pnlScrollThumb.BackColor = isDark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(170, 170, 170);
            }

            for (int i = 0; i < 17; i++)
            {
                if (_toneStrips[i] != null)
                {
                    _toneStrips[i].BorderStyle = BorderStyle.FixedSingle;
                }
            }
        }
    }
}
