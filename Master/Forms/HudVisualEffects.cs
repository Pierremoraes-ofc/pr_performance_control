using System.Diagnostics;
using Master.Models;

namespace Master.Forms;

internal sealed class HudVisualEffects
{
    // All desktop widgets animate on the WinForms UI thread.
    private static WeakReference<HudVisualEffects>? _desktopFlickerOwner;
    private readonly long _origin = Stopwatch.GetTimestamp();
    private double _lastTime;
    private double _hoverPhase;
    private double _breathingStart = double.NaN;
    private double _nextBreathing = double.NaN;
    private double _nextFlicker = double.NaN;
    private double _nextFlickerStep;
    private int _breathingInterval;
    private int _flickerInterval;
    private bool _randomizeFlicker;
    private int _flickerSteps;
    private float _hover;
    private float _breathing = 1f;
    private float _flicker = 1f;

    public bool Update(HudWidgetConfig config, bool hovered, bool preview = false)
    {
        double time = Stopwatch.GetElapsedTime(_origin).TotalSeconds;
        double elapsed = Math.Min(.1, time - _lastTime);
        _lastTime = time;
        _hoverPhase = (_hoverPhase + elapsed / 2.4) % 1;
        float previousHover = _hover;
        float fade = (float)(elapsed * 6);
        _hover = config.EnableHoverGlowEffect ? Math.Clamp(_hover + (hovered ? fade : -fade), 0, 1) : 0;

        float previousBreathing = _breathing;
        UpdateBreathing(config, time, preview);
        float previousFlicker = _flicker;
        UpdateFlicker(config, time, preview);

        return _hover > 0 || previousHover != _hover || previousBreathing != _breathing || previousFlicker != _flicker;
    }

    private void UpdateBreathing(HudWidgetConfig config, double time, bool preview)
    {
        if (!config.EnableBreathingEffect)
        {
            _nextBreathing = _breathingStart = double.NaN;
            _breathing = 1;
            return;
        }

        int interval = config.GetBreathingIntervalSeconds();
        if (double.IsNaN(_nextBreathing) || interval != _breathingInterval)
        {
            _breathingInterval = interval;
            _nextBreathing = time + (preview ? 0 : Random.Shared.NextDouble() * interval);
            _breathingStart = double.NaN;
        }
        if (time >= _nextBreathing)
        {
            _breathingStart = time;
            _nextBreathing = time + interval;
        }

        double pulse = (time - _breathingStart) / Math.Min(2.4, interval);
        _breathing = pulse is >= 0 and < 1 ? (float)(.665 + .335 * Math.Cos(pulse * Math.Tau)) : 1;
    }

    private void UpdateFlicker(HudWidgetConfig config, double time, bool preview)
    {
        if (!config.EnableBadContactEffect)
        {
            ResetFlicker();
            return;
        }

        int interval = config.GetFlickerIntervalSeconds();
        if (double.IsNaN(_nextFlicker) || interval != _flickerInterval || config.RandomizeFlickerInterval != _randomizeFlicker)
        {
            _flickerInterval = interval;
            _randomizeFlicker = config.RandomizeFlickerInterval;
            // Stagger the first desktop burst even when multiple widgets share an interval.
            _nextFlicker = time + (preview ? 0 : interval * (.15 + Random.Shared.NextDouble() * .85));
        }
        if (_flickerSteps == 0 && _flicker == 1 && time >= _nextFlicker)
        {
            if (!preview && !TryStartDesktopFlicker())
            {
                _nextFlicker = time + .15 + Random.Shared.NextDouble() * .2;
                return;
            }
            _flickerSteps = Random.Shared.Next(2, 4) * 2;
            _nextFlickerStep = time;
            double jitter = _randomizeFlicker ? .85 + Random.Shared.NextDouble() * .30 : 1;
            _nextFlicker = time + interval * jitter;
        }
        if (time < _nextFlickerStep) return;
        if (_flickerSteps == 0)
        {
            if (_flicker != 1) ReleaseDesktopFlicker();
            _flicker = 1;
            return;
        }
        _flicker = _flickerSteps % 2 == 0 ? Random.Shared.Next(8, 40) / 100f : .95f;
        _flickerSteps--;
        _nextFlickerStep = time + Random.Shared.Next(65, 135) / 1000.0;
    }

    internal void Pause()
    {
        _hover = 0;
        _breathing = 1;
        _nextBreathing = _breathingStart = double.NaN;
        ResetFlicker();
    }

    private bool TryStartDesktopFlicker()
    {
        if (_desktopFlickerOwner != null && _desktopFlickerOwner.TryGetTarget(out var owner) && owner != this)
            return false;
        _desktopFlickerOwner = new WeakReference<HudVisualEffects>(this);
        return true;
    }

    private void ReleaseDesktopFlicker()
    {
        if (_desktopFlickerOwner != null && _desktopFlickerOwner.TryGetTarget(out var owner) && owner == this)
            _desktopFlickerOwner = null;
    }

    private void ResetFlicker()
    {
        if (_flicker != 1 || _flickerSteps > 0) ReleaseDesktopFlicker();
        _nextFlicker = double.NaN;
        _flickerSteps = 0;
        _flicker = 1;
    }

    public bool IsActive(HudWidgetConfig config, HudEffectTarget target) =>
        (config.EnableHoverGlowEffect && _hover > 0 && config.GetEffectTargets(config.HoverGlowTargets).HasFlag(target)) ||
        (config.EnableBreathingEffect && _breathing < 1 && config.GetEffectTargets(config.BreathingTargets).HasFlag(target)) ||
        (config.EnableBadContactEffect && _flicker != 1 && config.GetEffectTargets(config.BadContactTargets).HasFlag(target));

    public Color Apply(HudWidgetConfig config, HudEffectTarget target, Color color)
    {
        float factor = 1;
        float highlight = 0;
        float wave = (1f + (float)Math.Cos(_hoverPhase * Math.Tau)) * .5f;
        if (config.EnableHoverGlowEffect && config.GetEffectTargets(config.HoverGlowTargets).HasFlag(target))
        {
            factor *= 1 + _hover * (-.28f + .46f * wave);
            highlight = _hover * (.15f + .25f * wave);
        }
        if (config.EnableBreathingEffect && _breathing < 1 && config.GetEffectTargets(config.BreathingTargets).HasFlag(target))
            factor *= _breathing;
        if (config.EnableBadContactEffect && config.GetEffectTargets(config.BadContactTargets).HasFlag(target))
            factor *= _flicker;

        if (factor == 1 && highlight == 0) return color;
        return Color.FromArgb((int)Math.Clamp(color.A * factor, 0, 255),
            (int)(color.R + (255 - color.R) * highlight),
            (int)(color.G + (255 - color.G) * highlight),
            (int)(color.B + (255 - color.B) * highlight));
    }
}
