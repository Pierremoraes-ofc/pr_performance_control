namespace Master.Models;

// Compatibility with the earlier standalone media widget.
public sealed class MediaWidgetSettings
{
    public bool ShowOnDesktop { get; set; }
    public int? Left { get; set; }
    public int? Top { get; set; }

    internal MediaWidgetSettings Copy() => (MediaWidgetSettings)MemberwiseClone();
}
