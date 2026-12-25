using System.Drawing.Drawing2D;
using FontAwesome.Sharp;
using Master.Controls;
using Master.Models;
using Master.Services;

namespace Master.Forms;

internal sealed class DesktopCardForm : DesktopHudWidgetForm
{
    private static readonly Font TitleFont = new("Segoe UI", 9f, FontStyle.Bold);
    private static readonly Font StatusFont = new("Segoe UI", 8f);
    private readonly DesktopCardConfig _card;
    private readonly CardActionInfo _action;
    private readonly bool _preview;
    private readonly Action? _positionChanged;
    private readonly System.Windows.Forms.Timer? _timer;
    private readonly ToolTip? _tip;
    private readonly Bitmap? _icon;
    private readonly bool _customIcon;
    private CardState _state;
    private string? _message;
    private long _messageUntil;
    private bool _refreshing;
    private bool _executing;
    private Point? _dragCursor;
    private Point _dragOrigin;
    private int? _pendingLevel;
    private bool _adjustingLevel;
    private bool _writingLevel;
    private long _nextRead;
    private CardPart _hoverPart;
    private CardPart _pressedPart;
    private bool IsVolume => _action.Action == DesktopCardAction.Volume;
    private bool IsSlider => _action.Interaction == CardInteraction.Slider;

    private enum CardPart { None, Grip, Level, Primary }

    internal DesktopCardForm(DesktopCardConfig card, HudWidgetConfig? previewAppearance = null,
        Action? positionChanged = null, Action? openSettings = null)
        : base(previewAppearance ?? card.Appearance, isPreview: previewAppearance != null, isInteractiveOverlay: true)
    {
        _card = card;
        _action = WindowsCardActions.Describe(card.Action);
        _preview = previewAppearance != null;
        _positionChanged = positionChanged;
        if (_action.Interaction == CardInteraction.Shortcut || !string.IsNullOrEmpty(card.Shortcut.IconPng))
            _icon = ShortcutTargets.LoadIcon(card.Shortcut, allowInstalledApp: true);
        _customIcon = _icon != null;
        _icon ??= DrawGlyph(_action.Icon);

        if (_preview)
        {
            _state = _action.Interaction switch
            {
                CardInteraction.Slider => new(64, true),
                CardInteraction.Toggle => new(Active: true),
                _ => default
            };
            return;
        }

        Text = card.Appearance.Title;
        AccessibleName = card.Appearance.Title;
        _tip = new ToolTip { InitialDelay = 600, ReshowDelay = 150 };
        _tip.SetToolTip(this, card.Appearance.Title);
        AutoScaleMode = AutoScaleMode.None;
        ControlBox = false;
        var menu = new ContextMenuStrip();
        menu.Items.Add("Configurar card", null, (_, _) => openSettings?.Invoke());
        if (_action.SettingsPage != null)
            menu.Items.Add("Abrir no Windows", null, (_, _) => OpenWindowsPanel());
        menu.Opening += (_, _) => DarkMenuRenderer.ApplyTheme(menu, PanelTheme.IsDark);
        ContextMenuStrip = menu;
        _timer = new System.Windows.Forms.Timer { Interval = 1250 };
        _timer.Tick += async (_, _) =>
        {
            if (_message != null && Environment.TickCount64 >= _messageUntil)
            {
                _message = null;
                Invalidate();
            }
            if (WindowsCardActions.ReadsState(_card.Action) && Environment.TickCount64 >= _nextRead)
                await RefreshStateAsync();
        };
    }

    private static Bitmap? DrawGlyph(IconChar icon)
    {
        using var picture = new IconPictureBox
        {
            IconChar = icon,
            IconFont = icon == IconChar.BluetoothB ? IconFont.Brands : IconFont.Solid,
            IconColor = Color.White,
            Size = new Size(96, 96)
        };
        return picture.Image == null ? null : new Bitmap(picture.Image);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _timer?.Start();
        if (WindowsCardActions.ReadsState(_card.Action)) _ = RefreshStateAsync();
    }

    internal static Rectangle Place(HudWidgetConfig appearance)
    {
        var preferred = new Rectangle(appearance.X, appearance.Y, Math.Clamp(appearance.Width, 115, 600),
            Math.Clamp(appearance.Height, 96, 420));
        var area = Screen.FromRectangle(preferred).WorkingArea;
        preferred.Width = Math.Min(preferred.Width, area.Width);
        preferred.Height = Math.Min(preferred.Height, area.Height);
        preferred.X = Math.Clamp(preferred.X, area.Left, area.Right - preferred.Width);
        preferred.Y = Math.Clamp(preferred.Y, area.Top, area.Bottom - preferred.Height);
        return preferred;
    }

    private static Rectangle Grip(int width) => new(Math.Max(0, width - 29), 3, 24, 18);

    private Rectangle ControlBounds(int width, int height)
    {
        int top = 21;
        int space = Math.Max(1, height - (IsVolume ? _message == null ? 27 : 44 : 60));
        if (IsSlider)
        {
            int levelWidth = Math.Max(1, Math.Min(width - 20, space * 5 / 11));
            return new Rectangle((width - levelWidth) / 2, top, levelWidth, space);
        }

        int diameter = Math.Max(1, Math.Min(width - 20, space));
        return new Rectangle((width - diameter) / 2, top + (space - diameter) / 2, diameter, diameter);
    }

    protected override void RenderOverlayContent(Graphics graphics, int width, int height)
    {
        var control = ControlBounds(width, height);
        Color text = ApplyTextGlow(Config.GetTitleColor());
        Color icon = ChartColor(Config.GetElementColor(HudColorRole.ShortcutIcon, Color.FromArgb(30, 30, 30)));
        Color highlight = ChartColor(Config.GetElementColor(HudColorRole.ShortcutHover, Color.FromArgb(153, 153, 153)));
        Color surface = ChartColor(Config.GetElementColor(HudColorRole.ChartTrack, Color.FromArgb(93, 93, 93)));

        if (!_preview)
        {
            // Keep the tile clickable even with a fully transparent background.
            var (tl, tr, br, bl) = Config.GetCornerRadii();
            using var shape = CreateRoundedRectanglePath(new RectangleF(0, 0, width, height), tl, tr, br, bl);
            using var hitArea = new SolidBrush(Color.FromArgb(1, 0, 0, 0));
            graphics.FillPath(hitArea, shape);
        }

        if (IsSlider)
            DrawLevel(graphics, control, surface, highlight, icon);
        else
            DrawButton(graphics, control, _state.Active == true ? highlight : surface, icon);

        if (!_preview && (_hoverPart != CardPart.None || _dragCursor != null))
        {
            using var grip = new SolidBrush(Color.FromArgb((int)(text.A * .53f), text));
            var gripBox = Grip(width);
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                    graphics.FillEllipse(grip, gripBox.X + 6 + 5 * col, gripBox.Y + 5 + 5 * row, 2, 2);
        }

        if (!IsVolume && Config.ShowTitle)
            DrawText(graphics, Config.Title, TitleFont, text, new Rectangle(7, height - 40, width - 14, 20));
        if ((!IsVolume && Config.ShowValues) || _message != null)
            DrawText(graphics, StatusText(), StatusFont, text, new Rectangle(6, height - 20, width - 12, 17));
    }

    private void DrawButton(Graphics graphics, Rectangle bounds, Color surface, Color icon)
    {
        using var background = new SolidBrush(InteractiveColor(surface, CardPart.Primary));
        graphics.FillEllipse(background, bounds);
        int size = Math.Max(1, (int)(bounds.Width * .55f));
        var iconBounds = new Rectangle(bounds.X + (bounds.Width - size) / 2, bounds.Y + (bounds.Height - size) / 2, size, size);
        DrawIcon(graphics, _icon, iconBounds, icon, _customIcon);
    }

    private void DrawLevel(Graphics graphics, Rectangle bounds, Color surface, Color highlight, Color icon)
    {
        float radius = bounds.Width / 2f;
        using var capsule = CreateRoundedRectanglePath(bounds, radius, radius, radius, radius);
        using var background = new SolidBrush(InteractiveColor(surface, CardPart.Level));
        graphics.FillPath(background, capsule);
        if (_state.Percent is > 0 and int percent)
        {
            var state = graphics.Save();
            graphics.SetClip(capsule, CombineMode.Intersect);
            float amount = bounds.Height * percent / 100f;
            using var fill = new SolidBrush(InteractiveColor(highlight, CardPart.Level));
            graphics.FillRectangle(fill, bounds.Left, bounds.Bottom - amount, bounds.Width, amount);
            graphics.Restore(state);
        }
        int size = Math.Max(1, bounds.Width / 3);
        var iconBounds = new Rectangle(bounds.X + (bounds.Width - size) / 2, bounds.Bottom - size - Math.Max(3, bounds.Width / 5), size, size);
        DrawIcon(graphics, _icon, iconBounds, icon, _customIcon);
    }

    private Color InteractiveColor(Color background, CardPart part)
    {
        if (_hoverPart != part) return background;
        int light = _pressedPart == part ? 28 : 15;
        return Color.FromArgb(background.A, Math.Min(255, background.R + light),
            Math.Min(255, background.G + light), Math.Min(255, background.B + light));
    }

    private static void DrawIcon(Graphics graphics, Bitmap? source, Rectangle bounds, Color tint, bool preserveColor)
    {
        if (source == null) return;
        float ratio = Math.Min((float)bounds.Width / source.Width, (float)bounds.Height / source.Height);
        var image = new RectangleF(bounds.X + (bounds.Width - source.Width * ratio) / 2,
            bounds.Y + (bounds.Height - source.Height * ratio) / 2, source.Width * ratio, source.Height * ratio);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix
        {
            Matrix00 = preserveColor ? 1f : tint.R / 255f,
            Matrix11 = preserveColor ? 1f : tint.G / 255f,
            Matrix22 = preserveColor ? 1f : tint.B / 255f,
            Matrix33 = tint.A / 255f
        });
        graphics.DrawImage(source, Rectangle.Round(image), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
    }

    private string StatusText()
    {
        if (_message != null) return _message;
        if (_executing) return "Aguarde…";
        if (_action.Interaction == CardInteraction.Slider)
            return _state.Percent is int level ? (_state.Active == false ? $"Sem som · {level}%" : $"{level}%") : "Abrir no Windows";
        if (_action.Interaction != CardInteraction.Toggle) return "";
        if (_state.Active is not bool enabled) return "Abrir no Windows";

        return _card.Action switch
        {
            DesktopCardAction.Mute or DesktopCardAction.MicrophoneMute => enabled ? "Silenciado" : "Com som",
            DesktopCardAction.BalancedPower or DesktopCardAction.PerformancePower => enabled ? "Ativo" : "Selecionar plano",
            _ => enabled ? "Ativado" : "Desativado"
        };
    }

    private static void DrawText(Graphics graphics, string value, Font font, Color color, Rectangle bounds)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter
        };
        graphics.DrawString(value, font, brush, bounds, format);
    }

    private CardPart HitTest(Point point)
    {
        if (!ClientRectangle.Contains(point)) return CardPart.None;
        if (Grip(Width).Contains(point)) return CardPart.Grip;
        var bounds = ControlBounds(ClientSize.Width, ClientSize.Height);
        if (IsSlider && bounds.Contains(point)) return CardPart.Level;
        if (!IsSlider && InsideCircle(bounds, point)) return CardPart.Primary;
        return CardPart.None;
    }

    private static bool InsideCircle(Rectangle circle, Point point)
    {
        if (!circle.Contains(point)) return false;
        float radius = circle.Width / 2f;
        float x = point.X - circle.Left - radius;
        float y = point.Y - circle.Top - radius;
        return x * x + y * y <= radius * radius;
    }

    private void SetHover(CardPart part)
    {
        if (_hoverPart == part) return;
        _hoverPart = part;
        Cursor = part switch
        {
            CardPart.Grip => Cursors.SizeAll,
            CardPart.None => Cursors.Default,
            _ => Cursors.Hand
        };
        UpdateTip();
        Invalidate();
    }

    private void UpdateTip()
    {
        _tip?.SetToolTip(this, _hoverPart switch
        {
            CardPart.Grip => "Arrastar card",
            CardPart.Level when Config.ShowValues => $"{Config.Title} · {StatusText()}",
            _ => Config.Title
        });
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_preview || e.Button != MouseButtons.Left) return;
        _pressedPart = HitTest(e.Location);
        SetHover(_pressedPart);
        if (_pressedPart == CardPart.Grip)
        {
            _dragCursor = Cursor.Position;
            _dragOrigin = Location;
            Capture = true;
        }
        else if (!_executing && _state.Percent != null && _pressedPart == CardPart.Level)
        {
            _adjustingLevel = true;
            Capture = true;
            SetLevelAt(e.Y);
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragCursor is Point origin)
        {
            Point current = Cursor.Position;
            Location = new Point(_dragOrigin.X + current.X - origin.X, _dragOrigin.Y + current.Y - origin.Y);
            return;
        }

        if (_adjustingLevel) SetLevelAt(e.Y);
        SetHover(HitTest(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(CardPart.None);
    }

    protected override async void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_preview || e.Button != MouseButtons.Left) return;

        var pressed = _pressedPart;
        _pressedPart = CardPart.None;
        Invalidate();
        if (_dragCursor != null)
        {
            FinishDrag();
            Capture = false;
            return;
        }
        if (_adjustingLevel)
        {
            _adjustingLevel = false;
            Capture = false;
            return;
        }
        var part = HitTest(e.Location);
        if (part == CardPart.None || part != pressed || _executing) return;
        if (part == CardPart.Level || (_state.Active == null &&
            _card.Action is DesktopCardAction.Mute or DesktopCardAction.MicrophoneMute))
        {
            OpenWindowsPanel();
            return;
        }

        _executing = true;
        Invalidate();
        try
        {
            var message = await WindowsCardActions.ExecuteAsync(_card);
            if (message != null) ShowStatus(message);
            await RefreshStateAsync();
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { ShowStatus("Ação indisponível"); }
        finally
        {
            _executing = false;
            if (!IsDisposed) Invalidate();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (Capture || Disposing || IsDisposed) return;
        _adjustingLevel = false;
        if (_dragCursor != null) FinishDrag();
    }

    private void FinishDrag()
    {
        _dragCursor = null;
        Config.X = Left;
        Config.Y = Top;
        Location = Place(Config).Location;
        Config.X = Left;
        Config.Y = Top;
        _positionChanged?.Invoke();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (IsSlider && _state.Percent is int percent)
            QueueLevel(percent + 4 * Math.Sign(e.Delta));
    }

    private void SetLevelAt(int y)
    {
        var level = ControlBounds(ClientSize.Width, ClientSize.Height);
        QueueLevel((int)Math.Round((level.Bottom - 1 - y) * 100d / Math.Max(1, level.Height - 1)));
    }

    private async void QueueLevel(int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        if (_state.Percent == percent) return;
        _pendingLevel = percent;
        _state = _state with { Percent = percent };
        Invalidate();
        if (_writingLevel) return;

        _writingLevel = true;
        try
        {
            while (!IsDisposed && _pendingLevel is int queued)
            {
                _pendingLevel = null;
                if (!await WindowsCardActions.SetLevelAsync(_card.Action, queued))
                {
                    _pendingLevel = null;
                    _state = _state with { Percent = null };
                    ShowStatus("Ajuste indisponível");
                }
            }
        }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex))
        {
            _pendingLevel = null;
            ShowStatus("Ajuste indisponível");
        }
        finally
        {
            _writingLevel = false;
            if (!IsDisposed) _ = RefreshStateAsync();
        }
    }

    private async Task RefreshStateAsync()
    {
        if (IsDisposed || _refreshing || _writingLevel || !WindowsCardActions.ReadsState(_card.Action)) return;
        _refreshing = true;
        _nextRead = Environment.TickCount64 + (_card.Action is DesktopCardAction.Wifi or DesktopCardAction.Bluetooth or
            DesktopCardAction.Brightness ? 3500 : 1200);
        try
        {
            var updated = await WindowsCardActions.ReadAsync(_card.Action);
            if (!IsDisposed && !_writingLevel && !_adjustingLevel && updated != _state)
            {
                _state = updated;
                UpdateTip();
                Invalidate();
            }
        }
        finally { _refreshing = false; }
    }

    private void OpenWindowsPanel()
    {
        try { WindowsCardActions.OpenSettings(_action); }
        catch (Exception ex) when (WindowsCardActions.IsWindowsError(ex)) { ShowStatus("Painel indisponível"); }
    }

    private void ShowStatus(string message)
    {
        if (IsDisposed) return;
        _message = message;
        _messageUntil = Environment.TickCount64 + 3300;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer?.Dispose();
            _tip?.Dispose();
            ContextMenuStrip?.Dispose();
            _icon?.Dispose();
        }
        base.Dispose(disposing);
    }
}
