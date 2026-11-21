using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Master.Models;
using Master.Services;
using Master.Services.Hardware;

namespace Master.Forms
{
    public class DesktopHudWidgetForm : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;

        private static readonly Color TransparentKeyColor = Color.FromArgb(255, 1, 2, 3);

        private readonly HudWidgetConfig _config;
        private bool _isDragging = false;
        private Point _dragStartCursor;
        private Point _dragStartForm;
        private bool _isResizing = false;
        private Size _dragStartSize;
        private int _resizeMode = 0; // 0 = none, 1 = right, 2 = bottom, 3 = bottom-right
        private bool _blinkState = false;
        private System.Windows.Forms.Timer? _blinkTimer;
        private ToolStripMenuItem? _miTopMostItem;
        private ToolStripMenuItem? _miFrozenItem;

        // Efeito Hover / Respiração e Brilho Suave (Pulsing Glow)
        private System.Windows.Forms.Timer? _glowTimer;
        private float _glowAlpha = 1.0f;
        private bool _glowIncreasing = false;
        private bool _isMouseOver = false;

        // Efeito Mau Contato (Random Electric Glitch / Bad Contact Flicker)
        private float _flickerFactor = 1.0f;
        private int _flickerBurstTicksRemaining = 0;
        private int _nextFlickerCountdownTicks = 0;
        private readonly Random _flickerRng = new Random();

        // Multi-Seleção e Arrastar em Bloco
        private Dictionary<DesktopHudWidgetForm, Point>? _groupDragStartLocations;

        public HudWidgetConfig Config => _config;

        public DesktopHudWidgetForm(HudWidgetConfig config)
        {
            _config = config;

            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(_config.X, _config.Y);
            this.Size = new Size(_config.Width, _config.Height);

            this.BackColor = TransparentKeyColor;
            this.TransparencyKey = TransparentKeyColor;
            this.DoubleBuffered = true;

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            BuildContextMenu();

            this.MouseDown += OnWidgetMouseDown;
            this.MouseMove += OnWidgetMouseMove;
            this.MouseUp += OnWidgetMouseUp;

            this.MouseEnter += (s, e) =>
            {
                _isMouseOver = true;
                if (_config.EnableHoverGlowEffect)
                {
                    InitGlowTimer();
                    _glowTimer?.Start();
                }
            };

            this.MouseLeave += (s, e) =>
            {
                _isMouseOver = false;
            };

            if (_config.EnableHoverGlowEffect || _config.EnableBreathingEffect)
            {
                InitGlowTimer();
            }

            HardwareMonitorService.Instance.OnMetricsUpdated += OnHardwareMetricsUpdated;
            Master.Services.Hardware.SystemInfoService.OnSnapshotReady += OnSystemSnapshotReady;

            if (_config.BlinkOnPeak)
            {
                _blinkTimer = new System.Windows.Forms.Timer { Interval = 300 };
                _blinkTimer.Tick += (s, e) =>
                {
                    _blinkState = !_blinkState;
                    this.Invalidate();
                };
                _blinkTimer.Start();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SetTopMost(_config.IsTopMost);
            SetFrozen(_config.IsFrozen);
        }

        public void SetTopMost(bool isTopMost)
        {
            _config.IsTopMost = isTopMost;
            this.TopMost = isTopMost;

            if (_miTopMostItem != null)
                _miTopMostItem.Checked = isTopMost;

            if (this.IsHandleCreated)
            {
                if (isTopMost)
                {
                    SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
                else
                {
                    SetWindowPos(this.Handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                    SetWindowPos(this.Handle, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            }
        }

        public void SetFrozen(bool isFrozen)
        {
            _config.IsFrozen = isFrozen;

            if (_miFrozenItem != null)
                _miFrozenItem.Checked = isFrozen;

            if (!this.IsHandleCreated) return;

            int style = GetWindowLong(this.Handle, GWL_EXSTYLE);
            if (isFrozen)
            {
                SetWindowLong(this.Handle, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_LAYERED);
            }
            else
            {
                SetWindowLong(this.Handle, GWL_EXSTYLE, style & ~WS_EX_TRANSPARENT);
            }
        }

        private void InitGlowTimer()
        {
            if (_glowTimer != null)
            {
                if (_config.EnableBreathingEffect || _config.EnableBadContactEffect || (_config.EnableHoverGlowEffect && _isMouseOver))
                {
                    if (!_glowTimer.Enabled) _glowTimer.Start();
                }
                return;
            }

            if (_nextFlickerCountdownTicks <= 0)
            {
                _nextFlickerCountdownTicks = _flickerRng.Next(500, 1800); // 12s a 45s
            }

            _glowTimer = new System.Windows.Forms.Timer { Interval = 25 };
            _glowTimer.Tick += (s, e) =>
            {
                float speedMultiplier = _config.GlowSpeed switch
                {
                    1 => 0.5f,
                    2 => 0.75f,
                    3 => 1.0f,
                    4 => 1.6f,
                    5 => 2.5f,
                    _ => 1.0f
                };

                bool needsRepaint = false;

                // 1. Mau Contato (Random Electric Glitch / Fluorescent Flicker)
                if (_config.EnableBadContactEffect)
                {
                    if (_flickerBurstTicksRemaining > 0)
                    {
                        _flickerBurstTicksRemaining--;
                        int r = _flickerRng.Next(0, 10);
                        if (r < 3) _flickerFactor = 0.05f;       // Apagão instantâneo
                        else if (r < 6) _flickerFactor = 0.30f;  // Meia-luz oscilante
                        else if (r < 8) _flickerFactor = 1.25f;  // Faísca / sobrebrilho elétrico
                        else _flickerFactor = 0.85f;

                        if (_flickerBurstTicksRemaining == 0)
                        {
                            _flickerFactor = 1.0f;
                            _nextFlickerCountdownTicks = _flickerRng.Next(600, 2400); // 15s a 60s até a próxima rajada
                        }
                        needsRepaint = true;
                    }
                    else
                    {
                        _nextFlickerCountdownTicks--;
                        if (_nextFlickerCountdownTicks <= 0)
                        {
                            _flickerBurstTicksRemaining = _flickerRng.Next(14, 26); // Rajada de 3-5 piscadas oscilantes (~350ms a 650ms)
                            _flickerFactor = 0.10f;
                            needsRepaint = true;
                        }
                    }
                }
                else
                {
                    _flickerFactor = 1.0f;
                }

                // 2. Respiração Pulsante
                if (_config.EnableBreathingEffect)
                {
                    float step = 0.025f * speedMultiplier;
                    if (_glowIncreasing)
                    {
                        _glowAlpha += step;
                        if (_glowAlpha >= 1.0f)
                        {
                            _glowAlpha = 1.0f;
                            _glowIncreasing = false;
                        }
                    }
                    else
                    {
                        _glowAlpha -= step;
                        if (_glowAlpha <= 0.35f)
                        {
                            _glowAlpha = 0.35f;
                            _glowIncreasing = true;
                        }
                    }
                    needsRepaint = true;
                }
                else if (_config.EnableHoverGlowEffect)
                {
                    float step = 0.04f * speedMultiplier;
                    if (_isMouseOver)
                    {
                        if (_glowIncreasing)
                        {
                            _glowAlpha += step;
                            if (_glowAlpha >= 1.0f)
                            {
                                _glowAlpha = 1.0f;
                                _glowIncreasing = false;
                            }
                        }
                        else
                        {
                            _glowAlpha -= step;
                            if (_glowAlpha <= 0.45f)
                            {
                                _glowAlpha = 0.45f;
                                _glowIncreasing = true;
                            }
                        }
                        needsRepaint = true;
                    }
                    else
                    {
                        if (_glowAlpha > 0.05f)
                        {
                            _glowAlpha -= 0.05f * speedMultiplier;
                            needsRepaint = true;
                        }
                        else if (!_config.EnableBadContactEffect)
                        {
                            _glowAlpha = 0f;
                            _glowTimer.Stop();
                            needsRepaint = true;
                        }
                    }
                }
                else if (!_config.EnableBadContactEffect)
                {
                    _glowTimer.Stop();
                    _glowAlpha = 1.0f;
                    needsRepaint = true;
                }

                if (needsRepaint)
                {
                    this.Invalidate();
                }
            };

            if (_config.EnableBreathingEffect || _config.EnableBadContactEffect || (_config.EnableHoverGlowEffect && _isMouseOver))
            {
                _glowTimer.Start();
            }
        }

        private void DrawWidgetBorderAndGlow(Graphics g, int w, int h)
        {
            bool isHoverActive = _config.EnableHoverGlowEffect && (_isMouseOver || _glowAlpha > 0.05f);
            bool isBreathing = _config.EnableBreathingEffect;
            bool isBadContact = _config.EnableBadContactEffect && _flickerBurstTicksRemaining > 0;
            bool isGlowOnBorder = (isHoverActive || isBreathing || isBadContact) && _config.GlowTargetBorder;
            bool shouldDrawBorder = _config.ShowBorder || isGlowOnBorder;

            if (shouldDrawBorder)
            {
                Color bColor = _config.GetBorderColor();
                if (!_config.ShowBorder)
                {
                    bColor = Color.FromArgb(200, Master.biblioteca.borderColor);
                }

                int bThick = Math.Max(1, _config.BorderThickness);

                if (isGlowOnBorder)
                {
                    float factor = (isBreathing || isHoverActive ? _glowAlpha : 1.0f);
                    if (_config.EnableBadContactEffect && _config.GlowTargetBorder)
                    {
                        factor *= _flickerFactor;
                    }
                    factor = Math.Clamp(factor, 0.05f, 1.3f);

                    int haloAlpha = (int)Math.Clamp(bColor.A * factor * 0.45f, 5, 200);
                    using var haloPen = new Pen(Color.FromArgb(haloAlpha, bColor.R, bColor.G, bColor.B), bThick + 2.5f);
                    float hOff = (bThick + 2.5f - 1) / 2f;
                    g.DrawRectangle(haloPen, hOff, hOff, w - (bThick + 2.5f), h - (bThick + 2.5f));

                    int mainAlpha = (int)Math.Clamp(bColor.A * factor, 15, 255);
                    using var borderPen = new Pen(Color.FromArgb(mainAlpha, bColor.R, bColor.G, bColor.B), bThick);
                    float offset = (bThick - 1) / 2f;
                    g.DrawRectangle(borderPen, offset, offset, w - bThick, h - bThick);
                }
                else if (_config.ShowBorder)
                {
                    using var borderPen = new Pen(bColor, bThick);
                    float offset = (bThick - 1) / 2f;
                    g.DrawRectangle(borderPen, offset, offset, w - bThick, h - bThick);
                }
            }

            if (!_config.IsFrozen)
            {
                using var gripBrush = new SolidBrush(Color.FromArgb(90, 255, 255, 255));
                g.FillRectangle(gripBrush, w - 4, h - 4, 2, 2);
                g.FillRectangle(gripBrush, w - 7, h - 4, 2, 2);
                g.FillRectangle(gripBrush, w - 4, h - 7, 2, 2);
                g.FillRectangle(gripBrush, w - 10, h - 4, 2, 2);
                g.FillRectangle(gripBrush, w - 7, h - 7, 2, 2);
                g.FillRectangle(gripBrush, w - 4, h - 10, 2, 2);
            }

            // Destaque de Multi-Seleção (Ctrl + Clique)
            if (DesktopHudManager.IsWidgetSelected(_config.Id))
            {
                using var selPen = new Pen(Color.FromArgb(250, 0, 230, 255), 2f) { DashStyle = DashStyle.Dash };
                g.DrawRectangle(selPen, 1, 1, w - 3, h - 3);

                using var handleBrush = new SolidBrush(Color.FromArgb(255, 0, 230, 255));
                g.FillRectangle(handleBrush, 0, 0, 6, 6);
                g.FillRectangle(handleBrush, w - 6, 0, 6, 6);
                g.FillRectangle(handleBrush, 0, h - 6, 6, 6);
                g.FillRectangle(handleBrush, w - 6, h - 6, 6, 6);
            }
        }

        private Color ApplyTextGlow(Color baseColor)
        {
            if (!_config.GlowTargetText) return baseColor;
            bool isHoverActive = _config.EnableHoverGlowEffect && (_isMouseOver || _glowAlpha > 0.05f);
            bool isBreathing = _config.EnableBreathingEffect;
            bool isBadContact = _config.EnableBadContactEffect && _flickerBurstTicksRemaining > 0;
            if (!isHoverActive && !isBreathing && !isBadContact) return baseColor;

            // Modula o brilho real RGB e canal Alpha para que o efeito seja evidente mesmo com ClearTypeGridFit
            float factor = (isBreathing || isHoverActive ? _glowAlpha : 1.0f);
            if (_config.EnableBadContactEffect && _config.GlowTargetText)
            {
                factor *= _flickerFactor;
            }
            factor = Math.Clamp(factor, 0.05f, 1.3f);
            float bloom = Math.Max(0f, (factor - 0.75f) / 0.25f) * 0.25f;
            int r = (int)Math.Clamp(baseColor.R * factor + (255 - baseColor.R) * bloom, 0, 255);
            int g = (int)Math.Clamp(baseColor.G * factor + (255 - baseColor.G) * bloom, 0, 255);
            int b = (int)Math.Clamp(baseColor.B * factor + (255 - baseColor.B) * bloom, 0, 255);
            int a = (int)Math.Clamp(baseColor.A * factor, 20, 255);
            return Color.FromArgb(a, r, g, b);
        }

        public void SetReversed(bool isReversed)
        {
            _config.IsReversed = isReversed;
            this.Invalidate();
        }

        public void ApplyConfig()
        {
            this.Location = new Point(_config.X, _config.Y);
            this.Size = new Size(_config.Width, _config.Height);
            SetTopMost(_config.IsTopMost);
            SetFrozen(_config.IsFrozen);

            // Inicia ou interrompe o timer de respiração/brilho conforme a configuração salva
            if (_config.EnableBreathingEffect || _config.EnableHoverGlowEffect || _config.EnableBadContactEffect)
            {
                InitGlowTimer();
                if (_config.EnableBreathingEffect || _config.EnableBadContactEffect)
                {
                    if (_glowTimer != null && !_glowTimer.Enabled)
                    {
                        _glowTimer.Start();
                    }
                }
            }
            else
            {
                _glowTimer?.Stop();
                _glowAlpha = 1.0f;
                _flickerFactor = 1.0f;
            }

            this.Invalidate();
        }

        private void BuildContextMenu()
        {
            var menu = new ContextMenuStrip();

            var miTitle = new ToolStripMenuItem(_config.Title) { Enabled = false, Font = new Font(this.Font, FontStyle.Bold) };
            menu.Items.Add(miTitle);
            menu.Items.Add(new ToolStripSeparator());

            var miEdit = new ToolStripMenuItem("✏️ Editar Design e Cores...", null, (s, e) =>
            {
                Master.MasterForm.FormMaster?.SetWidgetEditorVisible(true, _config, () =>
                {
                    ApplyConfig();
                });
            });
            menu.Items.Add(miEdit);

            var miReverse = new ToolStripMenuItem("Inverter Direção (Esquerda ↔ Direita)", null, (s, e) =>
            {
                SetReversed(!_config.IsReversed);
                JsonConfigService.SaveSettings();
            })
            { Checked = _config.IsReversed };
            menu.Items.Add(miReverse);

            // Moldura / Borda estilo Form
            var miBorder = new ToolStripMenuItem("🖼️ Moldura Estilo Form", null, (s, e) =>
            {
                _config.ShowBorder = !_config.ShowBorder;
                JsonConfigService.SaveSettings();
                this.Invalidate();
            })
            { Checked = _config.ShowBorder };
            menu.Items.Add(miBorder);

            // Submenu Alinhamento / Posição das Informações
            var miLegend = new ToolStripMenuItem("📋 Posição das Informações");
            var miTop = new ToolStripMenuItem("⬆️ Topo (Horizontal)", null, (s, e) => { _config.LegendPosition = 0; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.LegendPosition == 0 };
            var miLeft = new ToolStripMenuItem("⬅️ Esquerda (Vertical)", null, (s, e) => { _config.LegendPosition = 1; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.LegendPosition == 1 };
            var miRight = new ToolStripMenuItem("➡️ Direita (Vertical)", null, (s, e) => { _config.LegendPosition = 2; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.LegendPosition == 2 };
            var miBottom = new ToolStripMenuItem("⬇️ Inferior (Horizontal)", null, (s, e) => { _config.LegendPosition = 3; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.LegendPosition == 3 };
            var miWrap = new ToolStripMenuItem("↩️ Quebra de Linha Automática", null, (s, e) => { _config.LegendWrap = !_config.LegendWrap; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.LegendWrap };
            miLegend.DropDownItems.Add(miTop);
            miLegend.DropDownItems.Add(miLeft);
            miLegend.DropDownItems.Add(miRight);
            miLegend.DropDownItems.Add(miBottom);
            miLegend.DropDownItems.Add(new ToolStripSeparator());
            miLegend.DropDownItems.Add(miWrap);
            menu.Items.Add(miLegend);

            // Submenu Posicionamento Individual do Título
            var miTitlePos = new ToolStripMenuItem("🏷️ Posição do Título");
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("↖️ Topo Esquerda", null, (s, e) => { _config.TitlePosition = 0; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 0 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("⬆️ Topo Centro", null, (s, e) => { _config.TitlePosition = 1; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 1 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("↗️ Topo Direita", null, (s, e) => { _config.TitlePosition = 2; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 2 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("⬅️ Esquerda (Meio)", null, (s, e) => { _config.TitlePosition = 3; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 3 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("➡️ Direita (Meio)", null, (s, e) => { _config.TitlePosition = 4; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 4 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("↙️ Inferior Esquerda", null, (s, e) => { _config.TitlePosition = 5; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 5 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("⬇️ Inferior Centro", null, (s, e) => { _config.TitlePosition = 6; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 6 });
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("↘️ Inferior Direita", null, (s, e) => { _config.TitlePosition = 7; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 7 });
            miTitlePos.DropDownItems.Add(new ToolStripSeparator());
            miTitlePos.DropDownItems.Add(new ToolStripMenuItem("🔗 Junto com os Sensores", null, (s, e) => { _config.TitlePosition = 8; JsonConfigService.SaveSettings(); this.Invalidate(); }) { Checked = _config.TitlePosition == 8 });
            menu.Items.Add(miTitlePos);

            // Submenu Redimensionar Widget em Tempo Real
            var miResize = new ToolStripMenuItem("📐 Redimensionar Widget");
            miResize.DropDownItems.Add(new ToolStripMenuItem("➕ Aumentar Largura (+30 px)", null, (s, e) => ResizeWidgetBy(30, 0)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("➖ Diminuir Largura (-30 px)", null, (s, e) => ResizeWidgetBy(-30, 0)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("➕ Aumentar Altura (+20 px)", null, (s, e) => ResizeWidgetBy(0, 20)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("➖ Diminuir Altura (-20 px)", null, (s, e) => ResizeWidgetBy(0, -20)));
            miResize.DropDownItems.Add(new ToolStripSeparator());
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Compacto (180 x 75)", null, (s, e) => SetWidgetSize(180, 75)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Padrão (220 x 85)", null, (s, e) => SetWidgetSize(220, 85)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Médio (260 x 100)", null, (s, e) => SetWidgetSize(260, 100)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Grande (320 x 130)", null, (s, e) => SetWidgetSize(320, 130)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Painel Conky (280 x 220)", null, (s, e) => SetWidgetSize(280, 220)));
            miResize.DropDownItems.Add(new ToolStripMenuItem("🔹 Painel Conky Expandido (320 x 300)", null, (s, e) => SetWidgetSize(320, 300)));
            miResize.DropDownItems.Add(new ToolStripSeparator());
            miResize.DropDownItems.Add(new ToolStripMenuItem("✨ Ajustar ao Conteúdo (Auto-Fit)", null, (s, e) => AutoFitSize()));
            menu.Items.Add(miResize);

            _miTopMostItem = new ToolStripMenuItem("Sempre no Topo", null, (s, e) =>
            {
                SetTopMost(!_config.IsTopMost);
                JsonConfigService.SaveSettings();
            })
            { Checked = _config.IsTopMost };
            menu.Items.Add(_miTopMostItem);

            _miFrozenItem = new ToolStripMenuItem("❄️ Congelar (Transparente a Cliques)", null, (s, e) =>
            {
                SetFrozen(!_config.IsFrozen);
                JsonConfigService.SaveSettings();
            })
            { Checked = _config.IsFrozen };
            menu.Items.Add(_miFrozenItem);

            menu.Items.Add(new ToolStripSeparator());

            var miClose = new ToolStripMenuItem("Ocultar este Widget", null, (s, e) =>
            {
                _config.IsEnabled = false;
                JsonConfigService.SaveSettings();
                this.Hide();
            });
            menu.Items.Add(miClose);

            this.ContextMenuStrip = menu;
        }

        private void OnHardwareMetricsUpdated(Dictionary<string, float> metrics)
        {
            if (this.IsDisposed || !this.Visible) return;

            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action(() => this.Invalidate()));
                }
                else
                {
                    this.Invalidate();
                }
            }
            catch { }
        }

        private void OnSystemSnapshotReady()
        {
            if (this.IsDisposed || !this.Visible) return;

            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action(() => this.Invalidate()));
                }
                else
                {
                    this.Invalidate();
                }
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w <= 10 || h <= 10) return;

            // Estilos de Visualização Especializados
            if (_config.GraphStyle == HudGraphStyle.TextTableConky)
            {
                RenderTextTableConkyStyle(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.DateTimeDigital)
            {
                RenderDateTimeDigitalStyle(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.CalendarMonth)
            {
                RenderCalendarMonthStyle(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.WeatherForecast)
            {
                RenderWeatherForecastStyle(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.NotesCheatSheet)
            {
                RenderNotesCheatSheetStyle(g, w, h);
                return;
            }
            if (_config.GraphStyle == HudGraphStyle.AsciiLogoNeofetch)
            {
                RenderAsciiLogoNeofetchStyle(g, w, h);
                return;
            }

            // Área de layout dinâmico (gráfico + legenda)
            using var font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var (plotArea, legendArea) = CalculateLayout(g, font, w, h);

            // Linha de base discreta (apenas em gráficos cartesianos lineares)
            bool isPolarStyle = _config.GraphStyle is HudGraphStyle.RadarSpider 
                or HudGraphStyle.CircleProgress 
                or HudGraphStyle.HalfGauge 
                or HudGraphStyle.DonutChart 
                or HudGraphStyle.Coxcomb 
                or HudGraphStyle.Equalizer
                or HudGraphStyle.LinearProgressBar
                or HudGraphStyle.VerticalProgressBar
                or HudGraphStyle.ArcGauge240
                or HudGraphStyle.FullCircularGauge
                or HudGraphStyle.Lollipop
                or HudGraphStyle.PieChart
                or HudGraphStyle.Waveform;

            if (!isPolarStyle)
            {
                using var basePen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f);
                g.DrawLine(basePen, plotArea.Left, plotArea.Bottom, plotArea.Right, plotArea.Bottom);
            }

            int seriesCount = _config.Series.Count;
            if (seriesCount == 0) return;

            int historyCount = Math.Max(20, Math.Min(plotArea.Width, 80));
            float xStep = (float)plotArea.Width / Math.Max(1, historyCount - 1);

            // Renderiza conforme o modelo de gráfico selecionado
            switch (_config.GraphStyle)
            {
                case HudGraphStyle.Equalizer:
                    RenderEqualizerStyle(g, plotArea);
                    break;
                case HudGraphStyle.Bars:
                    RenderBarsStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.DigitalStep:
                    RenderDigitalStepStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.Dots:
                    RenderDotsStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.SmoothLine:
                    RenderLineAndAreaStyle(g, plotArea, historyCount, xStep, false);
                    break;
                case HudGraphStyle.RadarSpider:
                    RenderRadarSpiderStyle(g, plotArea);
                    break;
                case HudGraphStyle.CircleProgress:
                    RenderCircleProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.HalfGauge:
                    RenderHalfGaugeStyle(g, plotArea);
                    break;
                case HudGraphStyle.DonutChart:
                    RenderDonutChartStyle(g, plotArea);
                    break;
                case HudGraphStyle.Coxcomb:
                    RenderCoxcombStyle(g, plotArea);
                    break;
                case HudGraphStyle.LinearProgressBar:
                    RenderLinearProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.VerticalProgressBar:
                    RenderVerticalProgressStyle(g, plotArea);
                    break;
                case HudGraphStyle.ArcGauge240:
                    RenderArcGauge240Style(g, plotArea);
                    break;
                case HudGraphStyle.FullCircularGauge:
                    RenderFullCircularGaugeStyle(g, plotArea);
                    break;
                case HudGraphStyle.Lollipop:
                    RenderLollipopStyle(g, plotArea);
                    break;
                case HudGraphStyle.PieChart:
                    RenderPieChartStyle(g, plotArea);
                    break;
                case HudGraphStyle.Waveform:
                    RenderWaveformStyle(g, plotArea, historyCount, xStep);
                    break;
                case HudGraphStyle.AreaGradient:
                default:
                    RenderLineAndAreaStyle(g, plotArea, historyCount, xStep, true);
                    break;
            }

            // Cabeçalho e Legendas com Posicionamento e Quebra de Linha Automática
            if (!legendArea.IsEmpty)
            {
                RenderLegend(g, legendArea, font);
            }

            // Título Independente (quando desacoplado dos sensores)
            RenderIndependentTitle(g, font, w, h);

            // Moldura estilo form principal com cor, espessura e opacidade personalizáveis e efeito glow
            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderLineAndAreaStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep, bool fillArea)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                Color baseColor = sCfg.GetColor();

                if (_config.BlinkOnPeak && curVal >= _config.PeakThreshold && _blinkState)
                {
                    baseColor = Color.FromArgb(255, 255, 50, 50);
                }

                PointF[] points = new PointF[history.Length];
                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float val = Math.Clamp(history[pointIndex], 0f, max);
                    float normalized = val / max;

                    float px = plotArea.Left + (i * xStep);
                    float py = plotArea.Bottom - (normalized * (plotArea.Height - 2));
                    points[i] = new PointF(px, py);
                }

                if (fillArea && points.Length >= 2)
                {
                    using var fillPath = new GraphicsPath();
                    fillPath.AddCurve(points, 0.35f);
                    fillPath.AddLine(points[^1].X, plotArea.Bottom, points[0].X, plotArea.Bottom);
                    fillPath.CloseFigure();

                    Color topFill = Color.FromArgb(_config.AreaOpacity, baseColor);
                    Color botFill = Color.FromArgb(0, baseColor);

                    using var brush = new LinearGradientBrush(plotArea, topFill, botFill, LinearGradientMode.Vertical);
                    g.FillPath(brush, fillPath);
                }

                if (points.Length >= 2)
                {
                    using var pen = new Pen(baseColor, _config.LineThickness) { LineJoin = LineJoin.Round };
                    g.DrawCurve(pen, points, 0.35f);
                }
            }
        }

        private void RenderBarsStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            int sCount = _config.Series.Count;
            float barW = Math.Max(1.5f, (xStep / sCount) - 0.5f);

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                Color baseColor = sCfg.GetColor();

                using var brush = new SolidBrush(Color.FromArgb(Math.Max((int)_config.AreaOpacity, 180), baseColor));

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float val = Math.Clamp(history[pointIndex], 0f, max);
                    float normalized = val / max;
                    float barH = Math.Max(2f, normalized * (plotArea.Height - 2));

                    float px = plotArea.Left + (i * xStep) + (sIdx * barW);
                    float py = plotArea.Bottom - barH;

                    g.FillRectangle(brush, px, py, barW, barH);
                }
            }
        }

        private void RenderEqualizerStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            float slotW = (float)plotArea.Width / sCount;
            float barW = Math.Max(4f, slotW - 3f);
            int numBlocks = 12;

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float normalized = Math.Clamp(curVal / max, 0f, 1f);
                int activeBlocks = (int)Math.Round(normalized * numBlocks);

                Color baseColor = sCfg.GetColor();
                float x = plotArea.Left + (sIdx * slotW) + 1.5f;

                for (int b = 0; b < numBlocks; b++)
                {
                    float blockH = (float)(plotArea.Height - 2) / numBlocks - 1.5f;
                    float y = plotArea.Bottom - ((b + 1) * (blockH + 1.5f));

                    bool isActive = b < activeBlocks;
                    Color blockColor = isActive ? baseColor : Color.FromArgb(25, 255, 255, 255);

                    using var brush = new SolidBrush(blockColor);
                    g.FillRectangle(brush, x, y, barW, blockH);
                }
            }
        }

        private void RenderDigitalStepStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                Color baseColor = sCfg.GetColor();
                using var pen = new Pen(baseColor, _config.LineThickness);

                for (int i = 0; i < history.Length - 1; i++)
                {
                    int p1 = _config.IsReversed ? (history.Length - 1 - i) : i;
                    int p2 = _config.IsReversed ? (history.Length - 2 - i) : (i + 1);

                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float y1 = plotArea.Bottom - (Math.Clamp(history[p1], 0f, max) / max * (plotArea.Height - 2));
                    float y2 = plotArea.Bottom - (Math.Clamp(history[p2], 0f, max) / max * (plotArea.Height - 2));
                    float x1 = plotArea.Left + (i * xStep);
                    float x2 = plotArea.Left + ((i + 1) * xStep);

                    g.DrawLine(pen, x1, y1, x2, y1);
                    g.DrawLine(pen, x2, y1, x2, y2);
                }
            }
        }

        private void RenderDotsStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                Color baseColor = sCfg.GetColor();

                using var brush = new SolidBrush(baseColor);
                float radius = Math.Max(2f, _config.LineThickness * 1.4f);

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float val = Math.Clamp(history[pointIndex], 0f, max);
                    float px = plotArea.Left + (i * xStep);
                    float py = plotArea.Bottom - ((val / max) * (plotArea.Height - 2));

                    g.FillEllipse(brush, px - radius, py - radius, radius * 2, radius * 2);
                }
            }
        }

        private void RenderRadarSpiderStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);

            int numSpokes = _config.RadarSides > 0 ? _config.RadarSides : Math.Max(3, sCount);
            float baseRotRad = (float)(_config.RadarRotationAngle * Math.PI / 180.0);
            float seriesOffsetRad = _config.RadarSeparateSeriesRotation
                ? (_config.RadarSeriesAngleOffset > 0 ? (float)(_config.RadarSeriesAngleOffset * Math.PI / 180.0) : (float)((2.0 * Math.PI) / (numSpokes * Math.Max(1, sCount))))
                : 0f;

            // 1. Grade Poligonal Concêntrica e Eixos Radiais (Spokes)
            PointF[] outerPoly = new PointF[numSpokes];
            float[] angles = new float[numSpokes];

            for (int i = 0; i < numSpokes; i++)
            {
                float angle = (float)(-Math.PI / 2.0 + baseRotRad + (i * 2.0 * Math.PI / numSpokes));
                angles[i] = angle;
                outerPoly[i] = new PointF(cx + (float)Math.Cos(angle) * R, cy + (float)Math.Sin(angle) * R);
            }

            // Círculo/Polígono Exterior Limítrofe
            using (var outerPen = new Pen(Color.FromArgb(120, 200, 220, 240), 1.2f))
            {
                if (numSpokes >= 12)
                    g.DrawEllipse(outerPen, cx - R, cy - R, R * 2, R * 2);
                else
                    g.DrawPolygon(outerPen, outerPoly);
            }

            // Anéis Concêntricos de Grade (Grade Poligonal estilo ScottPlot)
            using (var gridPen = new Pen(Color.FromArgb(35, 200, 220, 230), 1f))
            using (var tickFont = new Font("Segoe UI", 6f))
            using (var tickBrush = new SolidBrush(Color.FromArgb(140, 200, 215, 230)))
            {
                float[] fractions = { 0.25f, 0.50f, 0.75f };
                int[] tickVals = { 25, 50, 75 };
                for (int fIdx = 0; fIdx < fractions.Length; fIdx++)
                {
                    float frac = fractions[fIdx];
                    float rFrac = R * frac;

                    if (numSpokes >= 12)
                    {
                        g.DrawEllipse(gridPen, cx - rFrac, cy - rFrac, rFrac * 2, rFrac * 2);
                    }
                    else
                    {
                        PointF[] gridPoly = new PointF[numSpokes];
                        for (int i = 0; i < numSpokes; i++)
                        {
                            gridPoly[i] = new PointF(cx + (float)Math.Cos(angles[i]) * rFrac, cy + (float)Math.Sin(angles[i]) * rFrac);
                        }
                        g.DrawPolygon(gridPen, gridPoly);
                    }
                    g.DrawString(tickVals[fIdx].ToString(), tickFont, tickBrush, cx + 2, cy - rFrac - 3);
                }
            }

            // Eixos Radiais (Spokes do centro até o polígono externo)
            using (var spokePen = new Pen(Color.FromArgb(45, 200, 220, 230), 1f))
            {
                for (int i = 0; i < numSpokes; i++)
                {
                    g.DrawLine(spokePen, cx, cy, outerPoly[i].X, outerPoly[i].Y);
                }
            }

            // 4. Polígonos de Dados com Cor Individual para Cada Série e Rotação Defasada
            byte opacity = Math.Clamp((byte)_config.AreaOpacity, (byte)35, (byte)180);

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                Color sColor = sCfg.GetColor();
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float[] hist = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, numSpokes);

                float currentSeriesShift = sIdx * seriesOffsetRad;
                PointF[] poly = new PointF[numSpokes];

                for (int i = 0; i < numSpokes; i++)
                {
                    float angle = (float)(-Math.PI / 2.0 + baseRotRad + currentSeriesShift + (i * 2.0 * Math.PI / numSpokes));
                    float v = (hist.Length > i && hist[i] > 0) ? hist[i] : curVal;
                    if (numSpokes > sCount && !_config.RadarSeparateSeriesRotation)
                    {
                        float harmonic = (float)(0.90 + 0.10 * Math.Sin(i * 1.8 + sIdx));
                        v *= harmonic;
                    }
                    float norm = Math.Clamp(v / max, 0.08f, 1f);
                    float r = R * norm;
                    poly[i] = new PointF(cx + (float)Math.Cos(angle) * r, cy + (float)Math.Sin(angle) * r);
                }

                // Preenchimento translúcido com a cor exclusiva deste HD/série
                using (var fillBrush = new SolidBrush(Color.FromArgb((int)(opacity * 0.40f), sColor)))
                {
                    g.FillPolygon(fillBrush, poly);
                }

                // Borda do polígono deste HD/série
                using (var strokePen = new Pen(sColor, Math.Max(1.4f, _config.LineThickness)) { LineJoin = LineJoin.Round })
                {
                    g.DrawPolygon(strokePen, poly);
                }

                // Vértices luminosos
                using (var ptBrush = new SolidBrush(sColor))
                using (var ptInner = new SolidBrush(Color.White))
                {
                    foreach (var pt in poly)
                    {
                        g.FillEllipse(ptBrush, pt.X - 2.5f, pt.Y - 2.5f, 5f, 5f);
                        g.FillEllipse(ptInner, pt.X - 1.2f, pt.Y - 1.2f, 2.4f, 2.4f);
                    }
                }
            }
        }

        private void RenderHalfGaugeStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Bottom - 6f;
            float R = Math.Max(20f, Math.Min(plotArea.Width / 2f, plotArea.Height) - 12f);
            float thickness = Math.Clamp(_config.LineThickness * 2.5f, 6f, 16f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            // Trilho semicircular de fundo (180° de 180° a 360°)
            using (var bgPen = new Pen(Color.FromArgb(35, 255, 255, 255), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, 180f, 180f);
            }

            // Arco de progresso ativo
            Color activeColor = sCfg.GetColor();
            using (var progPen = new Pen(activeColor, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float sweep = 180f * norm;
                if (sweep > 0.1f)
                    g.DrawArc(progPen, arcRect, 180f, sweep);
            }

            // Marcações ao redor do velocímetro (0%, 50%, 100%)
            using (var tickFont = new Font("Segoe UI", 6.5f))
            using (var tickBrush = new SolidBrush(Color.FromArgb(160, 200, 210, 220)))
            {
                g.DrawString("0", tickFont, tickBrush, cx - R - 6, cy - 12);
                g.DrawString("50", tickFont, tickBrush, cx - 6, cy - R - 13);
                g.DrawString("100", tickFont, tickBrush, cx + R - 6, cy - 12);
            }

            // Ponteiro / Marcador de agulha
            float pointerAngle = (float)(Math.PI + norm * Math.PI);
            float px = cx + (float)Math.Cos(pointerAngle) * (R - thickness / 2f);
            float py = cy + (float)Math.Sin(pointerAngle) * (R - thickness / 2f);
            using (var needlePen = new Pen(Color.White, 2f))
            {
                g.DrawLine(needlePen, cx, cy, px, py);
            }
            using (var centerDot = new SolidBrush(activeColor))
            {
                g.FillEllipse(centerDot, cx - 4, cy - 4, 8, 8);
            }

            // Valor central numérico
            using var valFont = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var valBrush = new SolidBrush(Color.White);
            string valText = $"{curVal:0.#}%";
            SizeF valSz = g.MeasureString(valText, valFont);
            g.DrawString(valText, valFont, valBrush, cx - valSz.Width / 2f, cy - R * 0.55f);
        }

        private void RenderDonutChartStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 8f);
            float thickness = Math.Clamp(_config.LineThickness * 2.2f, 8f, 20f);
            RectangleF arcRect = new RectangleF(cx - R + thickness / 2f, cy - R + thickness / 2f, (R - thickness / 2f) * 2, (R - thickness / 2f) * 2);

            // Soma dos valores
            float total = 0f;
            float[] vals = new float[sCount];
            for (int i = 0; i < sCount; i++)
            {
                vals[i] = Math.Max(0.1f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                total += vals[i];
            }
            if (total <= 0f) total = 1f;

            float curAngle = -90f;
            for (int i = 0; i < sCount; i++)
            {
                float sweep = (vals[i] / total) * 360f;
                Color c = _config.Series[i].GetColor();
                using (var pen = new Pen(c, thickness))
                {
                    if (sweep > 0.5f)
                        g.DrawArc(pen, arcRect, curAngle, sweep - 1.5f);
                }
                curAngle += sweep;
            }

            // Centro com resumo
            using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string summary = $"{vals[0]:0.#}";
            SizeF sz = g.MeasureString(summary, font);
            g.DrawString(summary, font, brush, cx - sz.Width / 2f, cy - sz.Height / 2f);
        }

        private void RenderCoxcombStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float maxR = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            float sweepAngle = 360f / sCount;
            byte opacity = Math.Clamp((byte)_config.AreaOpacity, (byte)50, (byte)180);

            for (int i = 0; i < sCount; i++)
            {
                var sCfg = _config.Series[i];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float norm = Math.Clamp(curVal / max, 0.08f, 1f);
                float r = maxR * norm;
                float startAngle = -90f + i * sweepAngle;

                Color c = sCfg.GetColor();
                RectangleF pieRect = new RectangleF(cx - r, cy - r, r * 2, r * 2);

                using (var fillBrush = new SolidBrush(Color.FromArgb(opacity, c)))
                {
                    g.FillPie(fillBrush, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweepAngle - 1f);
                }
                using (var strokePen = new Pen(c, Math.Max(1f, _config.LineThickness * 0.8f)))
                {
                    g.DrawPie(strokePen, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, startAngle, sweepAngle - 1f);
                }
            }
        }

        private void RenderCircleProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float maxR = Math.Max(10f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 4f);

            float baseStart = _config.GaugeStartAngle;
            float maxSweep = _config.GaugeSweepAngle;
            bool cw = _config.GaugeClockwise;
            bool singleRing = _config.GaugeMode == 1;

            if (sCount == 1 || singleRing)
            {
                // 1 Sensor ou Média Única: Anel circular de alto destaque com percentual central
                float curVal;
                Color activeColor;
                if (singleRing && sCount > 1)
                {
                    float sum = 0f;
                    for (int i = 0; i < sCount; i++) sum += HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId);
                    curVal = sum / sCount;
                    activeColor = _config.Series[0].GetColor();
                }
                else
                {
                    var sCfg = _config.Series[0];
                    curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    curVal = (curVal / max) * 100f;
                    activeColor = sCfg.GetColor();
                }

                float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                float sweepAngle = maxSweep * normalized;
                if (!cw) sweepAngle = -sweepAngle;

                float thickness = Math.Clamp(_config.LineThickness * 2f, 4f, 12f);
                RectangleF arcRect = new RectangleF(cx - maxR + thickness, cy - maxR + thickness, (maxR - thickness) * 2, (maxR - thickness) * 2);

                // Trilho de fundo
                using (var bgPen = new Pen(Color.FromArgb(40, 255, 255, 255), thickness))
                {
                    g.DrawArc(bgPen, arcRect, baseStart, cw ? maxSweep : -maxSweep);
                }

                // Arco de progresso ativo
                using (var arcPen = new Pen(activeColor, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (Math.Abs(sweepAngle) > 0.1f)
                        g.DrawArc(arcPen, arcRect, baseStart, sweepAngle);
                }

                // Texto no centro com percentual
                string txt = $"{(int)Math.Round(curVal)}%";
                using var font = new Font("Segoe UI", Math.Max(7.5f, maxR * 0.38f), FontStyle.Bold);
                SizeF sz = g.MeasureString(txt, font);
                using var txtBrush = new SolidBrush(Color.White);
                g.DrawString(txt, font, txtBrush, cx - sz.Width / 2f, cy - sz.Height / 2f);
            }
            else if (sCount <= 4)
            {
                // Até 4 sensores: Anéis circulares concêntricos
                float ringThickness = Math.Clamp(maxR / (sCount * 2f), 3f, 7f);
                float gap = ringThickness * _config.GaugeSpaceFraction;

                for (int sIdx = 0; sIdx < sCount; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float normalized = Math.Clamp(curVal / max, 0f, 1f);
                    float sweep = maxSweep * normalized;
                    if (!cw) sweep = -sweep;

                    float r = maxR - (sIdx * (ringThickness + gap)) - ringThickness;
                    if (r <= 3f) break;

                    RectangleF arcRect = new RectangleF(cx - r, cy - r, r * 2, r * 2);

                    using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), ringThickness))
                    {
                        g.DrawArc(bgPen, arcRect, baseStart, cw ? maxSweep : -maxSweep);
                    }

                    Color color = sCfg.GetColor();
                    using (var ringPen = new Pen(color, ringThickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        if (Math.Abs(sweep) > 0.1f)
                            g.DrawArc(ringPen, arcRect, baseStart, sweep);
                    }
                }
            }
            else
            {
                // Multi-sensores (> 4, ex: 8, 16 ou 32 núcleos): Mostrador radial em raios/segmentos
                float innerR = maxR * 0.45f;
                float outerR = maxR - 2f;
                float anglePerSensor = 360f / sCount;

                for (int sIdx = 0; sIdx < sCount; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float normalized = Math.Clamp(curVal / max, 0f, 1f);

                    float angDeg = (sIdx * anglePerSensor) - 90f;
                    float angRad = (float)(angDeg * Math.PI / 180f);

                    float pOuter = innerR + (outerR - innerR) * normalized;

                    float x1 = cx + (float)Math.Cos(angRad) * innerR;
                    float y1 = cy + (float)Math.Sin(angRad) * innerR;
                    float x2 = cx + (float)Math.Cos(angRad) * pOuter;
                    float y2 = cy + (float)Math.Sin(angRad) * pOuter;

                    float xBg = cx + (float)Math.Cos(angRad) * outerR;
                    float yBg = cy + (float)Math.Sin(angRad) * outerR;
                    using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), Math.Max(1.5f, _config.LineThickness)))
                    {
                        g.DrawLine(bgPen, x1, y1, xBg, yBg);
                    }

                    Color color = sCfg.GetColor();
                    using (var linePen = new Pen(color, Math.Max(2f, _config.LineThickness)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(linePen, x1, y1, x2, y2);
                    }
                }

                using (var centerPen = new Pen(Color.FromArgb(50, 255, 255, 255), 1f))
                {
                    g.DrawEllipse(centerPen, cx - innerR, cy - innerR, innerR * 2, innerR * 2);
                }
            }
        }

        private void RenderLinearProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            bool isStacked = _config.BarLayoutMode == 2 && sCount > 1;
            bool isAverageOnly = _config.BarLayoutMode == 1 && sCount > 1;

            if (isStacked)
            {
                float total = 0f;
                float[] vals = new float[sCount];
                for (int i = 0; i < sCount; i++)
                {
                    vals[i] = Math.Max(0f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                    total += vals[i];
                }
                if (total <= 0f) total = 1f;

                float stackedBarH = Math.Min(32f, plotArea.Height - 12f);
                float barY = plotArea.Top + (plotArea.Height - stackedBarH) / 2f;
                float curX = plotArea.Left;
                float totalW = plotArea.Width;

                using (var bgBrush = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                {
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, bgBrush, plotArea.Left, barY, totalW, stackedBarH, 4f);
                    else
                        g.FillRectangle(bgBrush, plotArea.Left, barY, totalW, stackedBarH);
                }

                for (int i = 0; i < sCount; i++)
                {
                    float segW = (vals[i] / total) * totalW;
                    if (segW > 1f)
                    {
                        Color c = _config.Series[i].GetColor();
                        using var brush = new SolidBrush(Color.FromArgb(220, c));
                        g.FillRectangle(brush, curX, barY, segW, stackedBarH);
                        curX += segW;
                    }
                }
                return;
            }

            int count = isAverageOnly ? 1 : sCount;
            float rowH = (float)plotArea.Height / count;
            float barH = Math.Clamp(rowH - 6f, 6f, 26f);

            for (int i = 0; i < count; i++)
            {
                float curVal;
                Color sColor;
                string labelText;

                if (isAverageOnly)
                {
                    float sum = 0f;
                    for (int s = 0; s < sCount; s++) sum += HardwareMonitorService.Instance.GetCurrentValue(_config.Series[s].SensorId);
                    curVal = sum / sCount;
                    sColor = _config.Series[0].GetColor();
                    labelText = $"Média: {curVal:0.#}%";
                }
                else
                {
                    var sCfg = _config.Series[i];
                    curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    sColor = sCfg.GetColor();
                    string cName = GetCompactSeriesLabel(sCfg.Label, sCfg.SensorId);
                    labelText = $"{cName}: {curVal:0.#}%";
                }

                float normalized = Math.Clamp(curVal / 100f, 0f, 1f);
                float y = plotArea.Top + (i * rowH) + (rowH - barH) / 2f;
                float w = plotArea.Width;

                using (var bgBrush = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                {
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, bgBrush, plotArea.Left, y, w, barH, 4f);
                    else
                        g.FillRectangle(bgBrush, plotArea.Left, y, w, barH);
                }

                float fillW = w * normalized;
                if (fillW > 2f)
                {
                    RectangleF fillRect = new RectangleF(plotArea.Left, y, fillW, barH);
                    Color col1 = Color.FromArgb(235, sColor);
                    Color col2 = Color.FromArgb(170, sColor);
                    using var gradBrush = new LinearGradientBrush(fillRect, col1, col2, LinearGradientMode.Horizontal);
                    if (_config.BarRoundedCorners)
                        FillRoundedRect(g, gradBrush, plotArea.Left, y, fillW, barH, 4f);
                    else
                        g.FillRectangle(gradBrush, plotArea.Left, y, fillW, barH);
                }

                if (_config.BarShowMarkers)
                {
                    using var markPen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f) { DashStyle = DashStyle.Dot };
                    g.DrawLine(markPen, plotArea.Left + w * 0.25f, y, plotArea.Left + w * 0.25f, y + barH);
                    g.DrawLine(markPen, plotArea.Left + w * 0.50f, y, plotArea.Left + w * 0.50f, y + barH);
                    g.DrawLine(markPen, plotArea.Left + w * 0.75f, y, plotArea.Left + w * 0.75f, y + barH);
                }

                if (_config.BarShowInnerValues && barH >= 11f)
                {
                    using var valFont = new Font("Segoe UI", Math.Clamp(barH * 0.55f, 6.5f, 8.5f), FontStyle.Bold);
                    using var valBrush = new SolidBrush(Color.White);
                    g.DrawString(labelText, valFont, valBrush, plotArea.Left + 6, y + (barH - valFont.Height) / 2f);
                }
            }
        }

        private void RenderVerticalProgressStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float slotW = (float)plotArea.Width / sCount;
            float colW = Math.Clamp(slotW - 4f, 4f, 36f);
            int segments = _config.BarSegments > 0 ? _config.BarSegments : 0;

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                float norm = Math.Clamp(curVal / max, 0f, 1f);
                Color sColor = sCfg.GetColor();
                float x = plotArea.Left + (sIdx * slotW) + (slotW - colW) / 2f;

                if (segments > 0)
                {
                    int activeCount = (int)Math.Round(norm * segments);
                    float blockH = ((float)plotArea.Height / segments) - 2f;
                    for (int b = 0; b < segments; b++)
                    {
                        float by = plotArea.Bottom - ((b + 1) * (blockH + 2f));
                        bool active = b < activeCount;
                        using var brush = new SolidBrush(active ? Color.FromArgb(230, sColor) : Color.FromArgb(25, 255, 255, 255));
                        g.FillRectangle(brush, x, by, colW, blockH);
                    }
                }
                else
                {
                    float colH = norm * (plotArea.Height - 4);
                    float cy = plotArea.Bottom - colH;

                    using (var bgBrush = new SolidBrush(Color.FromArgb(25, 255, 255, 255)))
                    {
                        g.FillRectangle(bgBrush, x, plotArea.Top, colW, plotArea.Height);
                    }

                    if (colH > 2f)
                    {
                        RectangleF colRect = new RectangleF(x, cy, colW, colH);
                        Color c1 = Color.FromArgb(240, sColor);
                        Color c2 = Color.FromArgb(160, sColor);
                        using var colBrush = new LinearGradientBrush(colRect, c1, c2, LinearGradientMode.Vertical);
                        if (_config.BarRoundedCorners)
                            FillRoundedRect(g, colBrush, x, cy, colW, colH, 3f);
                        else
                            g.FillRectangle(colBrush, x, cy, colW, colH);
                    }
                }

                if (_config.BarShowPeakHold)
                {
                    float peakY = plotArea.Bottom - (norm * (plotArea.Height - 6)) - 3f;
                    using var peakPen = new Pen(Color.White, 1.5f);
                    g.DrawLine(peakPen, x - 1, peakY, x + colW + 1, peakY);
                }
            }
        }

        private void RenderArcGauge240Style(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f + 4f;
            float R = Math.Max(18f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 8f);
            float thickness = Math.Clamp(_config.LineThickness * 2.2f, 5f, 14f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float startAngle = 150f;
            float totalSweep = 240f;

            using (var bgPen = new Pen(Color.FromArgb(35, 255, 255, 255), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, startAngle, totalSweep);
            }

            Color sColor = sCfg.GetColor();
            float activeSweep = totalSweep * norm;
            if (activeSweep > 0.5f)
            {
                using var progPen = new Pen(sColor, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(progPen, arcRect, startAngle, activeSweep);
            }

            if (_config.GaugeShowTicks)
            {
                using var tickPen = new Pen(Color.FromArgb(160, 200, 220, 240), 1f);
                for (int t = 0; t <= 4; t++)
                {
                    float tAngle = (startAngle + t * (totalSweep / 4f)) * (float)Math.PI / 180f;
                    float tx1 = cx + (float)Math.Cos(tAngle) * (R + thickness / 2f + 1f);
                    float ty1 = cy + (float)Math.Sin(tAngle) * (R + thickness / 2f + 1f);
                    float tx2 = cx + (float)Math.Cos(tAngle) * (R + thickness / 2f + 4f);
                    float ty2 = cy + (float)Math.Sin(tAngle) * (R + thickness / 2f + 4f);
                    g.DrawLine(tickPen, tx1, ty1, tx2, ty2);
                }
            }

            if (_config.GaugeShowNeedle)
            {
                float needleAngle = (startAngle + activeSweep) * (float)Math.PI / 180f;
                float nx = cx + (float)Math.Cos(needleAngle) * (R - thickness / 2f);
                float ny = cy + (float)Math.Sin(needleAngle) * (R - thickness / 2f);
                using var needlePen = new Pen(Color.White, 2f);
                g.DrawLine(needlePen, cx, cy, nx, ny);

                using var hubBrush = new SolidBrush(sColor);
                g.FillEllipse(hubBrush, cx - 3.5f, cy - 3.5f, 7f, 7f);
            }

            using var font = new Font("Segoe UI", Math.Max(8f, R * 0.42f), FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string txt = $"{curVal:0.#}%";
            SizeF sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, brush, cx - sz.Width / 2f, cy - sz.Height / 2f);
        }

        private void RenderFullCircularGaugeStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            var sCfg = _config.Series[0];
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
            float norm = Math.Clamp(curVal / max, 0f, 1f);

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(18f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            float thickness = Math.Clamp(_config.LineThickness * 2f, 4f, 10f);
            RectangleF arcRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float startAngle = 135f;
            float totalSweep = 270f;

            using (var dialPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
            {
                g.DrawEllipse(dialPen, arcRect);
            }

            using (var bgPen = new Pen(Color.FromArgb(30, 255, 255, 255), thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(bgPen, arcRect, startAngle, totalSweep);
            }

            Color sColor = sCfg.GetColor();
            float activeSweep = totalSweep * norm;
            if (activeSweep > 0.5f)
            {
                using var progPen = new Pen(sColor, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(progPen, arcRect, startAngle, activeSweep);
            }

            if (_config.GaugeShowNeedle)
            {
                float needleAngle = (startAngle + activeSweep) * (float)Math.PI / 180f;
                float nx = cx + (float)Math.Cos(needleAngle) * (R - 4f);
                float ny = cy + (float)Math.Sin(needleAngle) * (R - 4f);
                using var needlePen = new Pen(Color.FromArgb(240, 240, 240), 1.6f);
                g.DrawLine(needlePen, cx, cy, nx, ny);

                using var hubBrush = new SolidBrush(Color.White);
                using var hubInner = new SolidBrush(sColor);
                g.FillEllipse(hubBrush, cx - 4, cy - 4, 8, 8);
                g.FillEllipse(hubInner, cx - 2, cy - 2, 4, 4);
            }

            using var font = new Font("Segoe UI", Math.Max(7.5f, R * 0.35f), FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string txt = $"{curVal:0.#}%";
            SizeF sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, brush, cx - sz.Width / 2f, cy + R * 0.28f);
        }

        private void RenderLollipopStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            bool isHorizontal = _config.LollipopOrientation == 1;
            float markerSize = Math.Clamp(_config.LollipopMarkerSize, 4, 14);

            if (isHorizontal)
            {
                float slotH = (float)plotArea.Height / sCount;
                for (int i = 0; i < sCount; i++)
                {
                    var sCfg = _config.Series[i];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float norm = Math.Clamp(curVal / max, 0f, 1f);
                    Color sColor = sCfg.GetColor();

                    float y = plotArea.Top + (i * slotH) + (slotH / 2f);
                    float x = plotArea.Left + norm * (plotArea.Width - markerSize - 2);

                    using (var stemPen = new Pen(Color.FromArgb(180, sColor), Math.Max(1.2f, _config.LineThickness)))
                    {
                        g.DrawLine(stemPen, plotArea.Left, y, x, y);
                    }

                    if (_config.LollipopGlowingMarker)
                    {
                        using var glowBrush = new SolidBrush(Color.FromArgb(60, sColor));
                        g.FillEllipse(glowBrush, x - markerSize * 0.8f, y - markerSize * 0.8f, markerSize * 1.6f, markerSize * 1.6f);
                    }
                    using (var discBrush = new SolidBrush(sColor))
                    using (var discCenter = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(discBrush, x - markerSize / 2f, y - markerSize / 2f, markerSize, markerSize);
                        g.FillEllipse(discCenter, x - markerSize / 4f, y - markerSize / 4f, markerSize / 2f, markerSize / 2f);
                    }
                }
            }
            else
            {
                float slotW = (float)plotArea.Width / sCount;
                for (int i = 0; i < sCount; i++)
                {
                    var sCfg = _config.Series[i];
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    float max = sCfg.MaxValue > 0 ? sCfg.MaxValue : 100f;
                    float norm = Math.Clamp(curVal / max, 0f, 1f);
                    Color sColor = sCfg.GetColor();

                    float x = plotArea.Left + (i * slotW) + (slotW / 2f);
                    float y = plotArea.Bottom - norm * (plotArea.Height - markerSize - 2);

                    using (var stemPen = new Pen(Color.FromArgb(180, sColor), Math.Max(1.2f, _config.LineThickness)))
                    {
                        g.DrawLine(stemPen, x, plotArea.Bottom, x, y);
                    }

                    if (_config.LollipopGlowingMarker)
                    {
                        using var glowBrush = new SolidBrush(Color.FromArgb(60, sColor));
                        g.FillEllipse(glowBrush, x - markerSize * 0.8f, y - markerSize * 0.8f, markerSize * 1.6f, markerSize * 1.6f);
                    }
                    using (var discBrush = new SolidBrush(sColor))
                    using (var discCenter = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(discBrush, x - markerSize / 2f, y - markerSize / 2f, markerSize, markerSize);
                        g.FillEllipse(discCenter, x - markerSize / 4f, y - markerSize / 4f, markerSize / 2f, markerSize / 2f);
                    }
                }
            }
        }

        private void RenderPieChartStyle(Graphics g, Rectangle plotArea)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float cx = plotArea.Left + plotArea.Width / 2f;
            float cy = plotArea.Top + plotArea.Height / 2f;
            float R = Math.Max(16f, Math.Min(plotArea.Width, plotArea.Height) / 2f - 6f);
            RectangleF pieRect = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            float total = 0f;
            float[] vals = new float[sCount];
            for (int i = 0; i < sCount; i++)
            {
                vals[i] = Math.Max(0.1f, HardwareMonitorService.Instance.GetCurrentValue(_config.Series[i].SensorId));
                total += vals[i];
            }
            if (total <= 0f) total = 1f;

            float curAngle = _config.PieRotationAngle - 90f;
            for (int i = 0; i < sCount; i++)
            {
                float sweep = (vals[i] / total) * 360f;
                Color c = _config.Series[i].GetColor();
                using (var fillBrush = new SolidBrush(Color.FromArgb(200, c)))
                using (var borderPen = new Pen(Color.FromArgb(40, 40, 40), 1.5f))
                {
                    if (sweep > 0.5f)
                    {
                        g.FillPie(fillBrush, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, curAngle, sweep);
                        g.DrawPie(borderPen, pieRect.X, pieRect.Y, pieRect.Width, pieRect.Height, curAngle, sweep);
                    }
                }
                curAngle += sweep;
            }

            if (_config.DonutHoleFraction > 0.05f)
            {
                float holeR = R * Math.Clamp(_config.DonutHoleFraction, 0.1f, 0.85f);
                using var holeBrush = new SolidBrush(Color.FromArgb(18, 18, 22));
                g.FillEllipse(holeBrush, cx - holeR, cy - holeR, holeR * 2, holeR * 2);
            }
        }

        private void RenderWaveformStyle(Graphics g, Rectangle plotArea, int historyCount, float xStep)
        {
            int sCount = _config.Series.Count;
            if (sCount == 0) return;

            float midY = plotArea.Top + plotArea.Height / 2f;
            float maxAmp = (plotArea.Height / 2f) - 4f;

            using (var centerPen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f) { DashStyle = DashStyle.Dot })
            {
                g.DrawLine(centerPen, plotArea.Left, midY, plotArea.Right, midY);
            }

            for (int sIdx = 0; sIdx < sCount; sIdx++)
            {
                var sCfg = _config.Series[sIdx];
                float[] history = HardwareMonitorService.Instance.GetHistory(sCfg.SensorId, historyCount);
                if (history.Length < 2) continue;

                Color baseColor = sCfg.GetColor();
                PointF[] topPoints = new PointF[history.Length];
                PointF[] botPoints = new PointF[history.Length];

                for (int i = 0; i < history.Length; i++)
                {
                    int pointIndex = _config.IsReversed ? (history.Length - 1 - i) : i;
                    float val = Math.Clamp(history[pointIndex], 0f, 100f);
                    float norm = val / 100f;
                    float amp = norm * maxAmp;
                    float px = plotArea.Left + (i * xStep);
                    topPoints[i] = new PointF(px, midY - amp);
                    botPoints[i] = new PointF(px, midY + amp);
                }

                using (var wavePath = new GraphicsPath())
                {
                    wavePath.AddCurve(topPoints, 0.3f);
                    for (int b = botPoints.Length - 1; b >= 0; b--)
                    {
                        wavePath.AddLine(topPoints[b].X, botPoints[b].Y, topPoints[b].X, botPoints[b].Y);
                    }
                    wavePath.CloseFigure();

                    using var fillBrush = new SolidBrush(Color.FromArgb(Math.Clamp((int)_config.AreaOpacity, 20, 160), baseColor));
                    g.FillPath(fillBrush, wavePath);
                }

                using (var pen = new Pen(baseColor, Math.Max(1.2f, _config.LineThickness)))
                {
                    g.DrawCurve(pen, topPoints, 0.3f);
                    g.DrawCurve(pen, botPoints, 0.3f);
                }
            }
        }

        private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            if (w <= 0 || h <= 0) return;
            r = Math.Min(r, Math.Min(w / 2f, h / 2f));
            using var path = new GraphicsPath();
            path.AddArc(x, y, r * 2, r * 2, 180, 90);
            path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }

        public static string GetCompactSeriesLabel(string rawLabel, string sensorId)
        {
            if (string.IsNullOrWhiteSpace(rawLabel)) return "";

            // Se tiver letra de unidade: "Disco C:\ Espaço Usado %" -> "C:"
            var mDrive = System.Text.RegularExpressions.Regex.Match(rawLabel, @"([A-Za-z]):");
            if (mDrive.Success)
            {
                return mDrive.Value.ToUpperInvariant();
            }

            if (sensorId.StartsWith("disk_") || sensorId.StartsWith("usb_"))
            {
                var parts = sensorId.Split('_');
                string last = parts[^1].ToUpperInvariant();
                if (last.Length == 1) return $"{last}:";
            }

            // Núcleos: "cpu_core_0" -> "C#0"
            if (sensorId.StartsWith("cpu_core_") && int.TryParse(sensorId.Substring(9), out int cNum))
            {
                return $"C#{cNum}";
            }

            if (sensorId == "cpu_total") return "Total";
            if (sensorId == "cpu_service") return "Serv.";
            if (sensorId.Contains("ram")) return "RAM";
            if (sensorId.Contains("down")) return "Down";
            if (sensorId.Contains("up")) return "Up";

            string clean = rawLabel
                .Replace("Disco", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Espaço Usado %", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Espaço Usado", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Usado %", "", StringComparison.OrdinalIgnoreCase)
                .Replace("Atividade %", "", StringComparison.OrdinalIgnoreCase)
                .Trim();

            return string.IsNullOrWhiteSpace(clean) ? rawLabel : clean;
        }

        private string BuildSeriesItemText(HudSeriesConfig sCfg)
        {
            float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
            string text = "";
            if (_config.ShowLabels)
            {
                text += GetCompactSeriesLabel(sCfg.Label, sCfg.SensorId);
            }
            if (_config.ShowLabels && _config.ShowValues)
            {
                text += text.EndsWith(":") ? " " : ": ";
            }
            if (_config.ShowValues)
            {
                text += $"{curVal:0.#}";
                if (sCfg.MaxValue == 100f) text += "%";
            }
            return text;
        }

        private int MeasureHorizontalLines(Graphics g, Font font, int maxW)
        {
            int lines = 1;
            int curX = 4;
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                curX += (int)g.MeasureString(_config.Title, font).Width + 8;
            }
            for (int i = 0; i < _config.Series.Count; i++)
            {
                string txt = BuildSeriesItemText(_config.Series[i]);
                int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 10 : 0) + 6;
                if (curX + itemW > maxW - 4 && curX > 4)
                {
                    lines++;
                    curX = 4 + itemW;
                }
                else
                {
                    curX += itemW;
                }
            }
            return lines;
        }

        private (Rectangle plotArea, Rectangle legendArea) CalculateLayout(Graphics g, Font font, int w, int h)
        {
            bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
            bool hasHeader = hasTitleInLegend || _config.ShowLabels || _config.ShowLegendBoxes || _config.ShowValues;
            
            int topOffset = 4;
            int bottomOffset = 4;
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title) && _config.TitlePosition != 8)
            {
                if (_config.TitlePosition is 0 or 1 or 2) topOffset = 20;
                else if (_config.TitlePosition is 5 or 6 or 7) bottomOffset = 20;
            }

            int usableH = Math.Max(20, h - topOffset - bottomOffset);

            if (!hasHeader)
            {
                return (new Rectangle(4, topOffset, w - 8, usableH), Rectangle.Empty);
            }

            if (_config.LegendPosition == 1) // Esquerda (Vertical, um embaixo do outro)
            {
                int maxW = 40;
                if (hasTitleInLegend)
                    maxW = Math.Max(maxW, (int)g.MeasureString(_config.Title, font).Width);

                for (int i = 0; i < _config.Series.Count; i++)
                {
                    string txt = BuildSeriesItemText(_config.Series[i]);
                    int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 12 : 2);
                    if (itemW > maxW) maxW = itemW;
                }
                int colW = Math.Clamp(maxW + 10, 60, Math.Max(70, (int)(w * 0.45f)));
                Rectangle plot = new Rectangle(colW + 4, topOffset, Math.Max(20, w - colW - 8), usableH);
                Rectangle leg = new Rectangle(4, topOffset, colW - 4, usableH);
                return (plot, leg);
            }
            else if (_config.LegendPosition == 2) // Direita (Vertical, um embaixo do outro)
            {
                int maxW = 40;
                if (hasTitleInLegend)
                    maxW = Math.Max(maxW, (int)g.MeasureString(_config.Title, font).Width);

                for (int i = 0; i < _config.Series.Count; i++)
                {
                    string txt = BuildSeriesItemText(_config.Series[i]);
                    int itemW = (int)g.MeasureString(txt, font).Width + (_config.ShowLegendBoxes ? 12 : 2);
                    if (itemW > maxW) maxW = itemW;
                }
                int colW = Math.Clamp(maxW + 10, 60, Math.Max(70, (int)(w * 0.45f)));
                Rectangle plot = new Rectangle(4, topOffset, Math.Max(20, w - colW - 8), usableH);
                Rectangle leg = new Rectangle(w - colW + 2, topOffset, colW - 4, usableH);
                return (plot, leg);
            }
            else if (_config.LegendPosition == 3) // Inferior (Horizontal)
            {
                int footerH = 18;
                if (_config.LegendWrap)
                {
                    int lines = MeasureHorizontalLines(g, font, w);
                    footerH = Math.Min(usableH / 2, lines * 16 + 2);
                }
                Rectangle plot = new Rectangle(2, topOffset, w - 4, Math.Max(20, usableH - footerH - 4));
                Rectangle leg = new Rectangle(2, topOffset + usableH - footerH, w - 4, footerH);
                return (plot, leg);
            }
            else // 0 = Topo (Horizontal)
            {
                int headerH = 18;
                if (_config.LegendWrap)
                {
                    int lines = MeasureHorizontalLines(g, font, w);
                    headerH = Math.Min(usableH / 2, lines * 16 + 2);
                }
                Rectangle plot = new Rectangle(2, topOffset + headerH, w - 4, Math.Max(20, usableH - headerH - 2));
                Rectangle leg = new Rectangle(2, topOffset, w - 4, headerH);
                return (plot, leg);
            }
        }

        private void RenderIndependentTitle(Graphics g, Font font, int w, int h)
        {
            if (!_config.ShowTitle || string.IsNullOrWhiteSpace(_config.Title) || _config.TitlePosition == 8)
                return;

            using var titleBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
            SizeF sz = g.MeasureString(_config.Title, font);

            float tx = 6;
            float ty = 4;

            switch (_config.TitlePosition)
            {
                case 0: // Topo Esquerda
                    tx = 6; ty = 4; break;
                case 1: // Topo Centro
                    tx = Math.Max(4, (w - sz.Width) / 2f); ty = 4; break;
                case 2: // Topo Direita
                    tx = Math.Max(4, w - sz.Width - 6); ty = 4; break;
                case 3: // Esquerda
                    tx = 6; ty = Math.Max(4, (h - sz.Height) / 2f); break;
                case 4: // Direita
                    tx = Math.Max(4, w - sz.Width - 6); ty = Math.Max(4, (h - sz.Height) / 2f); break;
                case 5: // Inferior Esquerda
                    tx = 6; ty = Math.Max(4, h - sz.Height - 4); break;
                case 6: // Inferior Centro
                    tx = Math.Max(4, (w - sz.Width) / 2f); ty = Math.Max(4, h - sz.Height - 4); break;
                case 7: // Inferior Direita
                    tx = Math.Max(4, w - sz.Width - 6); ty = Math.Max(4, h - sz.Height - 4); break;
            }

            g.DrawString(_config.Title, font, titleBrush, tx, ty);
        }

        private void RenderLegend(Graphics g, Rectangle legendArea, Font font)
        {
            bool isVertical = _config.LegendPosition is 1 or 2;
            using var textBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));

            if (isVertical)
            {
                int curY = legendArea.Top;
                bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
                if (hasTitleInLegend)
                {
                    g.DrawString(_config.Title, font, textBrush, legendArea.Left, curY);
                    curY += 16;

                    if (_config.TextShowDividers)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, legendArea.Left, curY, legendArea.Right - 2, curY);
                        curY += 4;
                    }
                }

                int sCount = _config.Series.Count;
                if (sCount > 0)
                {
                    // Distribuição vertical uniforme / justificada do topo à base da moldura
                    int availableH = Math.Max(0, legendArea.Bottom - curY - 14);
                    float step = sCount > 1 ? (float)availableH / (sCount - 1) : 0f;
                    if (step < 16f) step = 16f;

                    for (int sIdx = 0; sIdx < sCount; sIdx++)
                    {
                        float itemY = sCount > 1 ? (curY + (sIdx * step)) : curY;
                        if (itemY + 12 > legendArea.Bottom) break;

                        var sCfg = _config.Series[sIdx];
                        int textX = legendArea.Left;

                        if (_config.ShowLegendBoxes)
                        {
                            using var badgeBrush = new SolidBrush(sCfg.GetColor());
                            g.FillRectangle(badgeBrush, legendArea.Left + 2, (int)itemY + 3, 6, 6);
                            textX += 12;
                        }

                        string text = BuildSeriesItemText(sCfg);
                        if (!string.IsNullOrEmpty(text))
                        {
                            g.DrawString(text, font, textBrush, textX, (int)itemY);
                        }
                    }
                }
            }
            else
            {
                int curX = legendArea.Left + 2;
                int curY = legendArea.Top;

                bool hasTitleInLegend = _config.ShowTitle && _config.TitlePosition == 8 && !string.IsNullOrWhiteSpace(_config.Title);
                if (hasTitleInLegend)
                {
                    g.DrawString(_config.Title, font, textBrush, curX, curY);
                    curX += (int)g.MeasureString(_config.Title, font).Width + 8;
                }

                for (int sIdx = 0; sIdx < _config.Series.Count; sIdx++)
                {
                    var sCfg = _config.Series[sIdx];
                    string text = BuildSeriesItemText(sCfg);
                    int textW = (int)g.MeasureString(text, font).Width;
                    int itemW = textW + (_config.ShowLegendBoxes ? 10 : 0) + 6;

                    if (_config.LegendWrap && curX + itemW > legendArea.Right && curX > legendArea.Left + 2)
                    {
                        curX = legendArea.Left + 2;
                        curY += 16;
                        if (curY + 14 > legendArea.Bottom) break;
                    }

                    if (_config.ShowLegendBoxes)
                    {
                        using var badgeBrush = new SolidBrush(sCfg.GetColor());
                        g.FillRectangle(badgeBrush, curX, curY + 4, 6, 6);
                        curX += 8;
                    }

                    if (!string.IsNullOrEmpty(text))
                    {
                        g.DrawString(text, font, textBrush, curX, curY);
                        curX += textW + 6;
                    }
                }
            }
        }

        private int HitTestBorder(Point pt)
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            const int grip = 10;

            bool onRight = pt.X >= w - grip && pt.X <= w;
            bool onBottom = pt.Y >= h - grip && pt.Y <= h;

            if (onRight && onBottom) return 3; // Canto inferior direito
            if (onRight) return 1;             // Borda direita
            if (onBottom) return 2;            // Borda inferior
            return 0;
        }

        public void SetWidgetSize(int newW, int newH)
        {
            newW = Math.Max(120, newW);
            newH = Math.Max(40, newH);
            this.Size = new Size(newW, newH);
            _config.Width = newW;
            _config.Height = newH;
            JsonConfigService.SaveSettings();
            this.Invalidate();
        }

        public void ResizeWidgetBy(int deltaW, int deltaH)
        {
            SetWidgetSize(this.Width + deltaW, this.Height + deltaH);
        }

        public void AutoFitSize()
        {
            int sCount = _config.Series.Count;
            int optimalW;
            int optimalH;

            if (_config.GraphStyle == HudGraphStyle.TextTableConky)
            {
                optimalW = 280;
                optimalH = Math.Max(100, 42 + sCount * (int)(_config.TextFontSize * 1.8f + _config.TextLineSpacing));
            }
            else if (_config.GraphStyle is HudGraphStyle.RadarSpider or HudGraphStyle.CircleProgress or HudGraphStyle.DonutChart or HudGraphStyle.PieChart)
            {
                optimalW = 240;
                optimalH = 240;
            }
            else
            {
                optimalW = Math.Max(210, 180 + sCount * 8);
                optimalH = 85;
            }

            SetWidgetSize(optimalW, optimalH);
        }

        private void OnWidgetMouseDown(object? sender, MouseEventArgs e)
        {
            if (_config.IsFrozen) return;

            if (e.Button == MouseButtons.Left)
            {
                // Multi-seleção com tecla Ctrl
                if ((Control.ModifierKeys & Keys.Control) == Keys.Control)
                {
                    DesktopHudManager.ToggleWidgetSelection(this);
                    return;
                }

                int hit = HitTestBorder(e.Location);
                if (hit > 0)
                {
                    _isResizing = true;
                    _resizeMode = hit;
                    _dragStartCursor = Cursor.Position;
                    _dragStartSize = this.Size;
                    this.Capture = true;
                }
                else
                {
                    _isDragging = true;
                    _dragStartCursor = Cursor.Position;
                    _dragStartForm = this.Location;

                    // Se fizer parte da multi-seleção, arrasta todos os selecionados juntos
                    if (DesktopHudManager.IsWidgetSelected(_config.Id))
                    {
                        _groupDragStartLocations = DesktopHudManager.GetSelectedForms().ToDictionary(f => f, f => f.Location);
                    }
                    else
                    {
                        _groupDragStartLocations = null;
                    }
                }
            }
        }

        private void OnWidgetMouseMove(object? sender, MouseEventArgs e)
        {
            if (_config.IsFrozen) return;

            if (_isResizing)
            {
                int deltaX = Cursor.Position.X - _dragStartCursor.X;
                int deltaY = Cursor.Position.Y - _dragStartCursor.Y;

                int newW = _dragStartSize.Width;
                int newH = _dragStartSize.Height;

                if (_resizeMode == 1 || _resizeMode == 3)
                    newW = Math.Max(60, _dragStartSize.Width + deltaX);
                if (_resizeMode == 2 || _resizeMode == 3)
                    newH = Math.Max(25, _dragStartSize.Height + deltaY);

                if (newW != this.Width || newH != this.Height)
                {
                    this.Size = new Size(newW, newH);
                    _config.Width = newW;
                    _config.Height = newH;
                    this.Invalidate();
                }
                return;
            }

            if (_isDragging)
            {
                Point diff = Point.Subtract(Cursor.Position, new Size(_dragStartCursor));
                if (_groupDragStartLocations != null && _groupDragStartLocations.Count > 1)
                {
                    foreach (var (form, startLoc) in _groupDragStartLocations)
                    {
                        form.Location = Point.Add(startLoc, new Size(diff));
                        form.Config.X = form.Left;
                        form.Config.Y = form.Top;
                    }
                }
                else
                {
                    this.Location = Point.Add(_dragStartForm, new Size(diff));
                }
                return;
            }

            // Atualiza cursor conforme a posição do mouse sobre a borda
            int hitPos = HitTestBorder(e.Location);
            this.Cursor = hitPos switch
            {
                3 => Cursors.SizeNWSE,
                1 => Cursors.SizeWE,
                2 => Cursors.SizeNS,
                _ => Cursors.Default
            };
        }

        private void OnWidgetMouseUp(object? sender, MouseEventArgs e)
        {
            if (_isResizing)
            {
                _isResizing = false;
                _resizeMode = 0;
                this.Capture = false;
                _config.Width = this.Width;
                _config.Height = this.Height;
                JsonConfigService.SaveSettings();
                this.Cursor = Cursors.Default;
            }
            if (_isDragging)
            {
                _isDragging = false;
                if (_groupDragStartLocations != null && _groupDragStartLocations.Count > 1)
                {
                    foreach (var form in _groupDragStartLocations.Keys)
                    {
                        form.Config.X = form.Left;
                        form.Config.Y = form.Top;
                    }
                    _groupDragStartLocations = null;
                }
                else
                {
                    _config.X = this.Left;
                    _config.Y = this.Top;
                }
                JsonConfigService.SaveSettings();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_isResizing)
                this.Cursor = Cursors.Default;
        }

        private void RenderTextTableConkyStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            FontStyle fStyle = FontStyle.Regular;
            if (_config.TextFontStyleBold) fStyle |= FontStyle.Bold;
            if (_config.TextFontItalic) fStyle |= FontStyle.Italic;
            if (_config.TextFontUnderline) fStyle |= FontStyle.Underline;
            if (_config.TextFontStrikeout) fStyle |= FontStyle.Strikeout;

            string fontFamily = string.IsNullOrWhiteSpace(_config.TextFontFamily) ? "Segoe UI" : _config.TextFontFamily;
            float fontSize = _config.TextFontSize > 0 ? _config.TextFontSize : 9.5f;

            if (_config.TextAutoScaleFont && _config.Series.Count > 0)
            {
                int totalRows = _config.Series.Count + (_config.ShowTitle ? 1 : 0);
                float availH = Math.Max(20f, h - 14f - (totalRows * _config.TextLineSpacing));
                float calcSize = Math.Max(7f, Math.Min(24f, (availH / totalRows) * 0.70f));
                fontSize = calcSize;
            }

            using var font = new Font(fontFamily, fontSize, fStyle);
            using var fontTitle = new Font(fontFamily, Math.Max(8f, fontSize + 0.5f), FontStyle.Bold);

            int padX = 8;
            int curY = 6;

            // Cabeçalho de Logo ASCII Estilo Neofetch / Terminal
            if (_config.ShowAsciiLogoHeader)
            {
                var logoLines = AsciiArtService.PrLogoCompact;
                using var asciiFont = new Font("Consolas", 6.5f, FontStyle.Bold);
                Color logoCol = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 255, 204);
                using var asciiBrush = new SolidBrush(ApplyTextGlow(logoCol));
                foreach (var l in logoLines)
                {
                    if (curY >= h - 4) break;
                    g.DrawString(l, asciiFont, asciiBrush, padX, curY);
                    curY += 10;
                }
                curY += 2;
            }

            // Título Conky
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                using var titleBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
                string dispTitle = _config.TextForceUpperCase ? _config.Title.ToUpperInvariant() : _config.Title;
                var titleSize = g.MeasureString(dispTitle, fontTitle);
                g.DrawString(dispTitle, fontTitle, titleBrush, padX, curY);

                if (_config.TextShowDividers)
                {
                    float lineY = curY + titleSize.Height / 2f;
                    float lineStartX = padX + titleSize.Width + 8;
                    if (lineStartX < w - padX)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, lineStartX, lineY, w - padX, lineY);
                    }
                }
                curY += (int)titleSize.Height + _config.TextLineSpacing + 2;
            }

            Color defaultLabelCol = Color.FromArgb(128, 216, 255);
            try { defaultLabelCol = ColorTranslator.FromHtml(_config.TextLabelColorHex); } catch { }
            Color defaultValueCol = Color.White;
            try { defaultValueCol = ColorTranslator.FromHtml(_config.TextValueColorHex); } catch { }

            using var labelBrush = new SolidBrush(ApplyTextGlow(defaultLabelCol));

            for (int i = 0; i < _config.Series.Count; i++)
            {
                var sCfg = _config.Series[i];
                string label = _config.TextForceUpperCase ? sCfg.Label.ToUpperInvariant() : sCfg.Label;
                string valStr;

                // 1. Checa se é sensor de texto de hardware
                string hwText = SystemInfoService.GetHardwareStringValue(sCfg.SensorId);
                if (!string.IsNullOrEmpty(hwText))
                {
                    valStr = hwText;
                }
                else if (sCfg.SensorId.StartsWith("disk_space_") || sCfg.SensorId.StartsWith("usb_space_"))
                {
                    string driveLetter = sCfg.SensorId.Replace("disk_space_", "").Replace("usb_space_", "").ToUpperInvariant();
                    var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase));
                    if (drive != null)
                    {
                        double totalGb = drive.TotalSize / (1024.0 * 1024 * 1024);
                        double freeGb = drive.TotalFreeSpace / (1024.0 * 1024 * 1024);
                        double usedGb = Math.Max(0, totalGb - freeGb);
                        double pct = totalGb > 0 ? (usedGb / totalGb * 100.0) : 0;
                        valStr = $"{usedGb:0.#} GB / {totalGb:0.#} GB ({pct:0.#}%)";
                    }
                    else
                    {
                        float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                        valStr = $"{curVal:0.#}%";
                    }
                }
                else if (sCfg.SensorId.StartsWith("disk_read_") || sCfg.SensorId.StartsWith("disk_write_") || 
                         sCfg.SensorId.StartsWith("usb_transfer_") || sCfg.SensorId.Contains("_down") || sCfg.SensorId.Contains("_up"))
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    if (curVal >= 1024 * 1024) valStr = $"{curVal / (1024 * 1024):0.1} MB/s";
                    else if (curVal >= 1024) valStr = $"{curVal / 1024:0.1} KB/s";
                    else valStr = $"{curVal:0.#} B/s";
                }
                else if (sCfg.SensorId == "ram_used_gb")
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    valStr = $"{curVal:0.1} GB";
                }
                else
                {
                    float curVal = HardwareMonitorService.Instance.GetCurrentValue(sCfg.SensorId);
                    valStr = $"{curVal:0.#}%";
                }

                if (_config.TextForceUpperCase)
                {
                    valStr = valStr.ToUpperInvariant();
                }

                var lblSize = g.MeasureString(label, font);
                var valSize = g.MeasureString(valStr, font);
                float rowH = Math.Max(lblSize.Height, valSize.Height);

                if (curY + rowH > h - 4) break;

                // Desenha rótulo
                g.DrawString(label, font, labelBrush, padX, curY);

                // Desenha valor
                Color valColor = _config.TextUseSeriesColors ? sCfg.GetColor() : defaultValueCol;
                using var valBrush = new SolidBrush(ApplyTextGlow(valColor));

                float valX;
                if (_config.TextValueAlign == 0) // Direita
                {
                    valX = w - padX - valSize.Width;
                }
                else // Esquerda
                {
                    valX = padX + lblSize.Width + 14;
                }

                g.DrawString(valStr, font, valBrush, valX, curY);

                curY += (int)rowH + _config.TextLineSpacing;
            }

            if (_config.TextShowDividers && curY < h - 4)
            {
                using var divPen = new Pen(_config.GetDividerColor(), 1f);
                g.DrawLine(divPen, padX, curY + 2, w - padX, curY + 2);
            }

            // Moldura estilo form principal e efeito de glow
            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderNotesCheatSheetStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            FontStyle fStyle = FontStyle.Regular;
            if (_config.TextFontStyleBold) fStyle |= FontStyle.Bold;
            if (_config.TextFontItalic) fStyle |= FontStyle.Italic;
            if (_config.TextFontUnderline) fStyle |= FontStyle.Underline;
            if (_config.TextFontStrikeout) fStyle |= FontStyle.Strikeout;

            string fontFamily = string.IsNullOrWhiteSpace(_config.TextFontFamily) ? "Segoe UI" : _config.TextFontFamily;
            float fontSize = _config.TextFontSize > 0 ? _config.TextFontSize : 9.5f;

            using var font = new Font(fontFamily, fontSize, fStyle);
            using var fontTitle = new Font(fontFamily, Math.Max(8f, fontSize + 0.5f), FontStyle.Bold);
            using var keyFont = new Font("Consolas", Math.Max(7.5f, fontSize - 0.5f), FontStyle.Bold);

            int padX = 8;
            int curY = 6;

            // Título
            if (_config.ShowTitle && !string.IsNullOrWhiteSpace(_config.Title))
            {
                using var titleBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
                string dispTitle = _config.TextForceUpperCase ? _config.Title.ToUpperInvariant() : _config.Title;
                var titleSize = g.MeasureString(dispTitle, fontTitle);
                g.DrawString(dispTitle, fontTitle, titleBrush, padX, curY);

                if (_config.TextShowDividers)
                {
                    float lineY = curY + titleSize.Height / 2f;
                    float lineStartX = padX + titleSize.Width + 8;
                    if (lineStartX < w - padX)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, lineStartX, lineY, w - padX, lineY);
                    }
                }
                curY += (int)titleSize.Height + _config.TextLineSpacing + 2;
            }

            Color leftColor = _config.GetNotesLeftColor();
            Color rightColor = _config.GetNotesRightColor();
            using var leftBrush = new SolidBrush(ApplyTextGlow(leftColor));
            using var rightBrush = new SolidBrush(ApplyTextGlow(rightColor));

            string rawText = _config.NotesRawText ?? "";
            string[] lines = rawText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            if (_config.NotesDisplayMode == 0) // Cheat Sheet / Atalhos em 2 colunas
            {
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (curY >= h - 4) break;

                    string keyPart = line.Trim();
                    string descPart = "";

                    string[] seps = new[] { "->", "=", ":", "|" };
                    foreach (var sep in seps)
                    {
                        if (line.Contains(sep))
                        {
                            int idx = line.IndexOf(sep);
                            keyPart = line.Substring(0, idx).Trim();
                            descPart = line.Substring(idx + sep.Length).Trim();
                            break;
                        }
                    }

                    if (_config.TextForceUpperCase)
                    {
                        keyPart = keyPart.ToUpperInvariant();
                        descPart = descPart.ToUpperInvariant();
                    }

                    var keySz = g.MeasureString(keyPart, keyFont);
                    var descSz = g.MeasureString(descPart, font);
                    float rowH = Math.Max(keySz.Height + 4, descSz.Height);

                    // Desenha badge da tecla / atalho
                    float keyBadgeW = keySz.Width + 8;
                    var badgeRect = new RectangleF(padX, curY, keyBadgeW, keySz.Height + 2);
                    using var badgeFill = new SolidBrush(Color.FromArgb(35, leftColor.R, leftColor.G, leftColor.B));
                    using var badgeBorder = new Pen(Color.FromArgb(120, leftColor.R, leftColor.G, leftColor.B), 1f);
                    g.FillRectangle(badgeFill, badgeRect);
                    g.DrawRectangle(badgeBorder, badgeRect.X, badgeRect.Y, badgeRect.Width, badgeRect.Height);

                    g.DrawString(keyPart, keyFont, leftBrush, padX + 4, curY + 1);

                    // Descrição da ação
                    float descX = padX + keyBadgeW + 8;
                    float maxDescW = Math.Max(20f, w - padX - descX);
                    var descRect = new RectangleF(descX, curY + 1, maxDescW, rowH);
                    g.DrawString(descPart, font, rightBrush, descRect);

                    curY += (int)rowH + _config.TextLineSpacing + 2;

                    if (_config.TextShowDividers && curY < h - 4)
                    {
                        using var divPen = new Pen(_config.GetDividerColor(), 1f);
                        g.DrawLine(divPen, padX, curY - 1, w - padX, curY - 1);
                    }
                }
            }
            else // Modo 1: Bloco de Notas Livre / Multiline Notes
            {
                float remainH = Math.Max(20f, h - curY - 4);
                var textRect = new RectangleF(padX, curY, w - (padX * 2), remainH);
                string textToDraw = _config.TextForceUpperCase ? rawText.ToUpperInvariant() : rawText;
                g.DrawString(textToDraw, font, leftBrush, textRect);
            }

            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderAsciiLogoNeofetchStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            var lines = AsciiArtService.GetLogoLines(_config.AsciiLogoVariant);
            if (lines.Length == 0) return;

            string fontFamily = "Consolas";
            int maxLineLen = lines.Max(l => l.Length);
            float fontWApprox = (w - 16f) / Math.Max(10, maxLineLen);
            float fontHApprox = (h - 16f) / Math.Max(5, lines.Length);
            float fontSize = Math.Max(5.5f, Math.Min(14f, Math.Min(fontWApprox * 1.6f, fontHApprox * 0.75f)));

            using var asciiFont = new Font(fontFamily, fontSize, FontStyle.Bold);

            Color logoCol = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 230, 255);
            using var asciiBrush = new SolidBrush(ApplyTextGlow(logoCol));

            float curY = 6;
            foreach (var line in lines)
            {
                if (curY >= h - 4) break;
                g.DrawString(line, asciiFont, asciiBrush, 8, curY);
                curY += fontSize * 1.25f;
            }

            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderDateTimeDigitalStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            DateTime now = DateTime.Now;
            var ci = new System.Globalization.CultureInfo("pt-BR");

            bool showTime = _config.DateTimeShowTime;
            bool showDay = _config.DateTimeShowDayOfWeek;
            bool showDate = _config.DateTimeShowDate;
            if (!showTime && !showDay && !showDate)
            {
                showTime = true;
                showDay = true;
                showDate = true;
            }

            string dayOfWeekStr = char.ToUpper(now.ToString("dddd", ci)[0]) + now.ToString("dddd", ci).Substring(1);
            string dateStr = now.ToString("dd 'de' MMMM 'de' yyyy", ci);

            Color primeColor = _config.Series.Count > 0 ? _config.Series[0].GetColor() : Color.FromArgb(0, 255, 204);
            using var timeBrush = new SolidBrush(ApplyTextGlow(primeColor));
            using var titleBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
            using var subtitleBrush = new SolidBrush(ApplyTextGlow(Color.FromArgb(200, 255, 255, 255)));

            string fontFam = string.IsNullOrWhiteSpace(_config.DateTimeFontFamily) ? "Segoe UI" : _config.DateTimeFontFamily;

            FontStyle baseStyle = FontStyle.Regular;
            if (_config.DateTimeFontBold) baseStyle |= FontStyle.Bold;
            if (_config.DateTimeFontItalic) baseStyle |= FontStyle.Italic;
            if (_config.DateTimeFontUnderline) baseStyle |= FontStyle.Underline;
            if (_config.DateTimeFontStrikeout) baseStyle |= FontStyle.Strikeout;

            int spacing = Math.Max(0, _config.DateTimeLineSpacing);
            int align = Math.Clamp(_config.DateTimeTextAlign, 0, 2); // 0 = Centro, 1 = Esquerda, 2 = Direita

            // Preparar linhas brutas com seus identificadores de tipo (0 = hora, 1 = dia, 2 = data)
            var rawItems = new List<(string text, int type)>();

            if (showTime)
            {
                if (_config.DateTimeStackHourMinute)
                {
                    string hourStr = now.ToString(_config.DateTime24HourFormat ? "HH" : "hh", ci);
                    string minStr = _config.DateTimeShowSeconds ? now.ToString("mm:ss") : now.ToString("mm");
                    if (!_config.DateTime24HourFormat) minStr += " " + now.ToString("tt", ci);
                    rawItems.Add((hourStr, 0));
                    rawItems.Add((minStr, 0));
                }
                else
                {
                    string timeFormat = _config.DateTime24HourFormat 
                        ? (_config.DateTimeShowSeconds ? "HH:mm:ss" : "HH:mm") 
                        : (_config.DateTimeShowSeconds ? "hh:mm:ss tt" : "hh:mm tt");
                    string timeStr = now.ToString(timeFormat, ci);
                    rawItems.Add((timeStr, 0));
                }
            }

            if (showDay)
            {
                rawItems.Add((dayOfWeekStr, 1));
            }

            if (showDate)
            {
                rawItems.Add((dateStr, 2));
            }

            if (_config.DateTimeForceUpperCase)
            {
                for (int k = 0; k < rawItems.Count; k++)
                {
                    rawItems[k] = (rawItems[k].text.ToUpperInvariant(), rawItems[k].type);
                }
            }

            float availW = Math.Max(20f, w - 16f);
            float availH = Math.Max(20f, h - 12f - ((rawItems.Count - 1) * spacing));

            // Cálculo dinâmico ou fixo do tamanho da fonte
            float timeFontSize = _config.DateTimeFontSize > 0 ? _config.DateTimeFontSize : 22f;

            if (_config.DateTimeAutoScaleFont && rawItems.Count > 0)
            {
                if (rawItems.Count == 1)
                {
                    // 1 único texto isolado (ex: apenas Sexta-feira ou apenas 17:26): ocupa até 70% da altura da caixa
                    float targetSize = Math.Max(9f, Math.Min(160f, availH * 0.70f));
                    using (var fTest = new Font(fontFam, targetSize, baseStyle))
                    {
                        var sz = g.MeasureString(rawItems[0].text, fTest);
                        if (sz.Width > availW && sz.Width > 0)
                        {
                            targetSize = Math.Max(8f, targetSize * (availW / sz.Width));
                        }
                    }
                    timeFontSize = targetSize;
                }
                else
                {
                    // Múltiplas linhas: calcula tamanho proporcional harmônico
                    float perLineH = availH / rawItems.Count;
                    float targetSize = Math.Max(8f, Math.Min(120f, perLineH * 0.62f));

                    for (int iter = 0; iter < 3; iter++)
                    {
                        float maxLineW = 0f;
                        float totalLinesH = 0f;
                        using (var fTest = new Font(fontFam, targetSize, baseStyle))
                        {
                            foreach (var item in rawItems)
                            {
                                var sz = g.MeasureString(item.text, fTest);
                                if (sz.Width > maxLineW) maxLineW = sz.Width;
                                totalLinesH += sz.Height;
                            }
                        }

                        if (maxLineW > availW && maxLineW > 0)
                            targetSize *= (availW / maxLineW) * 0.96f;
                        if (totalLinesH > availH && totalLinesH > 0)
                            targetSize *= (availH / totalLinesH) * 0.96f;
                    }
                    timeFontSize = Math.Max(8f, Math.Min(120f, targetSize));
                }
            }

            // Define as fontes para cada tipo de elemento
            bool onlyDayOrDate = !showTime;
            using var timeFont = new Font(fontFam, timeFontSize, baseStyle);
            using var dayFont = new Font(fontFam, onlyDayOrDate && showDay && !showDate ? timeFontSize : Math.Max(8f, timeFontSize * (showTime ? 0.45f : 0.85f)), baseStyle);
            using var dateFont = new Font(fontFam, onlyDayOrDate && showDate && !showDay ? timeFontSize : Math.Max(7.5f, timeFontSize * (showTime ? 0.38f : 0.75f)), baseStyle);

            // Lista final de linhas a desenhar
            var lines = new List<(string text, Font font, Brush brush)>();
            foreach (var item in rawItems)
            {
                if (item.type == 0) lines.Add((item.text, timeFont, timeBrush));
                else if (item.type == 1) lines.Add((item.text, dayFont, titleBrush));
                else lines.Add((item.text, dateFont, subtitleBrush));
            }

            // Calcular alturas e centrar verticalmente
            float totalContentH = 0;
            var lineSizes = new List<SizeF>();
            for (int i = 0; i < lines.Count; i++)
            {
                var sz = g.MeasureString(lines[i].text, lines[i].font);
                lineSizes.Add(sz);
                totalContentH += sz.Height;
                if (i > 0) totalContentH += spacing;
            }

            float curY = Math.Max(4f, (h - totalContentH) / 2f);

            for (int i = 0; i < lines.Count; i++)
            {
                var (text, font, brush) = lines[i];
                var sz = lineSizes[i];

                float x;
                if (align == 1) // Esquerda
                    x = 8f;
                else if (align == 2) // Direita
                    x = Math.Max(4f, w - sz.Width - 8f);
                else // Centro
                    x = Math.Max(4f, (w - sz.Width) / 2f);

                g.DrawString(text, font, brush, x, curY);
                curY += sz.Height + spacing;
            }

            // Moldura estilo form principal e efeito de glow
            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderCalendarMonthStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            DateTime today = DateTime.Today;
            var ci = new System.Globalization.CultureInfo("pt-BR");
            string monthYearStr = today.ToString("MMMM yyyy", ci).ToUpperInvariant();

            using var titleBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
            using var titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var headerFont = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var dayFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            using var todayFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            // Cabeçalho Mês / Ano
            var mySz = g.MeasureString(monthYearStr, titleFont);
            float headerX = Math.Max(6f, (w - mySz.Width) / 2f);
            g.DrawString(monthYearStr, titleFont, titleBrush, headerX, 6);

            float curY = 6 + mySz.Height + 2;

            if (_config.TextShowDividers)
            {
                using var divPen = new Pen(_config.GetDividerColor(), 1f);
                g.DrawLine(divPen, 8, curY, w - 8, curY);
                curY += 4;
            }

            // Dias da semana (DOM SEG TER QUA QUI SEX SAB)
            string[] weekDays = { "D", "S", "T", "Q", "Q", "S", "S" };
            float colW = (float)(w - 16) / 7f;

            Color weekendCol = Color.FromArgb(255, 82, 82);
            try { if (!string.IsNullOrWhiteSpace(_config.CalendarWeekendColorHex)) weekendCol = ColorTranslator.FromHtml(_config.CalendarWeekendColorHex); } catch { }
            using var weekendBrush = new SolidBrush(ApplyTextGlow(weekendCol));
            using var weekdayBrush = new SolidBrush(ApplyTextGlow(Color.FromArgb(170, 200, 220)));

            for (int i = 0; i < 7; i++)
            {
                var brush = (i == 0 || i == 6) ? weekendBrush : weekdayBrush;
                var sz = g.MeasureString(weekDays[i], headerFont);
                float x = 8 + (i * colW) + (colW - sz.Width) / 2f;
                g.DrawString(weekDays[i], headerFont, brush, x, curY);
            }

            curY += 15;

            // Matriz dos Dias do Mês
            DateTime firstOfMonth = new DateTime(today.Year, today.Month, 1);
            int startDayOfWeek = (int)firstOfMonth.DayOfWeek; // 0 = Sunday
            int daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);

            int availableH = Math.Max(60, h - (int)curY - 8);
            float rowH = Math.Max(14f, availableH / 6f);

            Color todayHighlightColor = _config.GetCalendarTodayColor();
            using var todayBgBrush = new SolidBrush(todayHighlightColor);
            using var todayTextBrush = new SolidBrush(Color.FromArgb(10, 10, 10));
            using var normalDayBrush = new SolidBrush(ApplyTextGlow(Color.FromArgb(235, 235, 235)));

            int dayCounter = 1;
            for (int row = 0; row < 6; row++)
            {
                if (dayCounter > daysInMonth) break;

                for (int col = 0; col < 7; col++)
                {
                    if (row == 0 && col < startDayOfWeek) continue;
                    if (dayCounter > daysInMonth) break;

                    float cx = 8 + (col * colW);
                    float cy = curY + (row * rowH);

                    string dStr = dayCounter.ToString();
                    bool isToday = (dayCounter == today.Day);

                    if (isToday)
                    {
                        // Círculo ou pílula de destaque no dia de hoje
                        float badgeSize = Math.Min(colW - 2, rowH - 2);
                        float bx = cx + (colW - badgeSize) / 2f;
                        float by = cy + (rowH - badgeSize) / 2f;
                        g.FillEllipse(todayBgBrush, bx, by, badgeSize, badgeSize);

                        var sz = g.MeasureString(dStr, todayFont);
                        float tx = cx + (colW - sz.Width) / 2f;
                        float ty = cy + (rowH - sz.Height) / 2f;
                        g.DrawString(dStr, todayFont, todayTextBrush, tx, ty);
                    }
                    else
                    {
                        var brush = (col == 0 || col == 6) ? weekendBrush : normalDayBrush;
                        var sz = g.MeasureString(dStr, dayFont);
                        float tx = cx + (colW - sz.Width) / 2f;
                        float ty = cy + (rowH - sz.Height) / 2f;
                        g.DrawString(dStr, dayFont, brush, tx, ty);
                    }

                    dayCounter++;
                }
            }

            // Moldura estilo form principal e efeito de glow
            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void RenderWeatherForecastStyle(Graphics g, int w, int h)
        {
            if (_config.FilledArea && _config.AreaOpacity > 0)
            {
                using var bgBrush = new SolidBrush(Color.FromArgb(_config.AreaOpacity, 16, 20, 26));
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            var forecast = WeatherService.GetCachedOrFallback(_config.WeatherCity, _config.WeatherDaysCount);
            int count = Math.Clamp(_config.WeatherDaysCount, 1, Math.Min(7, forecast.Days.Count));
            if (count == 0) count = 4;

            float colW = (float)(w - 16) / count;
            using var dayFont = new Font("Segoe UI", 9f, FontStyle.Bold);
            using var tempFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var ppFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);

            using var dayBrush = new SolidBrush(ApplyTextGlow(_config.GetTitleColor()));
            using var maxTempBrush = new SolidBrush(ApplyTextGlow(Color.White));
            using var minTempBrush = new SolidBrush(ApplyTextGlow(Color.FromArgb(170, 190, 205)));
            using var ppBrush = new SolidBrush(ApplyTextGlow(Color.FromArgb(0, 230, 255)));

            for (int i = 0; i < count; i++)
            {
                var day = forecast.Days[i];
                float colX = 8 + (i * colW);

                // 1. Nome do Dia (ex: Sat, Sun, Mon, Hoje)
                var daySz = g.MeasureString(day.DayName, dayFont);
                float dayX = colX + (colW - daySz.Width) / 2f;
                g.DrawString(day.DayName, dayFont, dayBrush, dayX, 8);

                // 2. Ícone Climático Vetorial GDI+
                float iconY = 8 + daySz.Height + 2;
                float tempY = iconY;
                if (_config.WeatherShowIcons)
                {
                    float iconSize = Math.Max(24f, Math.Min(colW * 0.55f, h * 0.35f));
                    float iconX = colX + (colW - iconSize) / 2f;
                    DrawWeatherIcon(g, day.WeatherCode, new RectangleF(iconX, iconY, iconSize, iconSize));
                    tempY = iconY + iconSize + 3;
                }

                // 3. Temperaturas (Máx / Mín: 24° / 16°)
                if (_config.WeatherShowMinMax)
                {
                    bool isFahr = string.Equals(_config.WeatherUnit, "°F", StringComparison.OrdinalIgnoreCase);
                    float tMax = isFahr ? (day.TempMax * 9f / 5f + 32f) : day.TempMax;
                    float tMin = isFahr ? (day.TempMin * 9f / 5f + 32f) : day.TempMin;
                    string tempStr = $"{tMax:0}° / {tMin:0}°";
                    var tempSz = g.MeasureString(tempStr, tempFont);
                    float tempX = colX + (colW - tempSz.Width) / 2f;
                    g.DrawString(tempStr, tempFont, maxTempBrush, tempX, tempY);

                    // 4. Precipitação (PP 90%)
                    if (_config.WeatherShowPrecipitation)
                    {
                        string ppStr = $"PP {day.PrecipitationProbability}%";
                        var ppSz = g.MeasureString(ppStr, ppFont);
                        float ppX = colX + (colW - ppSz.Width) / 2f;
                        float ppY = tempY + tempSz.Height;
                        if (ppY + ppSz.Height <= h - 4)
                        {
                            g.DrawString(ppStr, ppFont, ppBrush, ppX, ppY);
                        }
                    }
                }
            }

            // Moldura estilo form principal e efeito de glow
            DrawWidgetBorderAndGlow(g, w, h);
        }

        private void DrawWeatherIcon(Graphics g, int weatherCode, RectangleF rect)
        {
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float r = rect.Width * 0.35f;

            // 0 = Ensolarado
            if (weatherCode == 0)
            {
                using var sunBrush = new SolidBrush(Color.FromArgb(255, 213, 79));
                g.FillEllipse(sunBrush, cx - r, cy - r, r * 2, r * 2);

                // Raios do sol
                using var rayPen = new Pen(Color.FromArgb(255, 213, 79), 1.5f);
                for (int a = 0; a < 8; a++)
                {
                    double angle = a * (Math.PI / 4.0);
                    float x1 = (float)(cx + Math.Cos(angle) * (r + 2));
                    float y1 = (float)(cy + Math.Sin(angle) * (r + 2));
                    float x2 = (float)(cx + Math.Cos(angle) * (r + 5));
                    float y2 = (float)(cy + Math.Sin(angle) * (r + 5));
                    g.DrawLine(rayPen, x1, y1, x2, y2);
                }
                return;
            }

            // Parcialmente Nublado (Sol atrás da nuvem)
            if (weatherCode is 1 or 2)
            {
                using var sunBrush = new SolidBrush(Color.FromArgb(255, 213, 79));
                g.FillEllipse(sunBrush, cx - r * 0.4f, cy - r * 0.9f, r * 1.3f, r * 1.3f);

                DrawCloudShape(g, cx - r * 0.3f, cy + r * 0.1f, r * 1.2f, Color.FromArgb(220, 235, 245));
                return;
            }

            // Chuva ou Pancadas (61, 63, 65, 80, 81, 82)
            if (weatherCode is 51 or 53 or 55 or 61 or 63 or 65 or 80 or 81 or 82)
            {
                DrawCloudShape(g, cx, cy - r * 0.3f, r * 1.4f, Color.FromArgb(176, 190, 205));

                // Gotas de chuva diagonais
                using var rainPen = new Pen(Color.FromArgb(64, 196, 255), 1.5f);
                float dropY = cy + r * 0.6f;
                g.DrawLine(rainPen, cx - r * 0.6f, dropY, cx - r * 0.8f, dropY + r * 0.6f);
                g.DrawLine(rainPen, cx - r * 0.1f, dropY + 2, cx - r * 0.3f, dropY + r * 0.6f + 2);
                g.DrawLine(rainPen, cx + r * 0.4f, dropY, cx + r * 0.2f, dropY + r * 0.6f);
                return;
            }

            // Tempestade / Trovoadas (95, 96, 99)
            if (weatherCode is 95 or 96 or 99)
            {
                DrawCloudShape(g, cx, cy - r * 0.35f, r * 1.4f, Color.FromArgb(100, 115, 130));

                // Raio amarelo em zig-zag
                using var boltPen = new Pen(Color.FromArgb(255, 235, 59), 2f);
                float bx = cx;
                float by = cy + r * 0.4f;
                PointF[] bolt = {
                    new PointF(bx, by),
                    new PointF(bx - 4, by + 6),
                    new PointF(bx + 1, by + 6),
                    new PointF(bx - 3, by + 13)
                };
                g.DrawLines(boltPen, bolt);
                return;
            }

            // Neve (71, 73, 75)
            if (weatherCode is 71 or 73 or 75)
            {
                DrawCloudShape(g, cx, cy - r * 0.3f, r * 1.4f, Color.FromArgb(200, 220, 240));
                using var snowBrush = new SolidBrush(Color.White);
                g.FillEllipse(snowBrush, cx - 6, cy + r * 0.6f, 3, 3);
                g.FillEllipse(snowBrush, cx, cy + r * 0.8f, 3, 3);
                g.FillEllipse(snowBrush, cx + 6, cy + r * 0.6f, 3, 3);
                return;
            }

            // Padrão: Nublado
            DrawCloudShape(g, cx, cy, r * 1.5f, Color.FromArgb(207, 216, 220));
        }

        private void DrawCloudShape(Graphics g, float cx, float cy, float scale, Color color)
        {
            using var brush = new SolidBrush(color);
            float baseW = scale * 1.6f;
            float baseH = scale * 0.7f;
            g.FillEllipse(brush, cx - baseW * 0.5f, cy, baseW, baseH);
            g.FillEllipse(brush, cx - scale * 0.6f, cy - scale * 0.35f, scale * 0.8f, scale * 0.8f);
            g.FillEllipse(brush, cx - scale * 0.15f, cy - scale * 0.55f, scale * 0.95f, scale * 0.95f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                HardwareMonitorService.Instance.OnMetricsUpdated -= OnHardwareMetricsUpdated;
                Master.Services.Hardware.SystemInfoService.OnSnapshotReady -= OnSystemSnapshotReady;
                _blinkTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
