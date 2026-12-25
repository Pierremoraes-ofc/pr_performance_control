using System.Diagnostics.Eventing.Reader;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Master.Services;

internal sealed class GameWindowsEvents : IDisposable
{
    private const string GraphicsAndPower = "*[System[Provider[@Name='Display' or @Name='nvlddmkm' or @Name='amdwddmg' " +
        "or @Name='amdkmdag' or @Name='igfx' or @Name='Microsoft-Windows-WHEA-Logger' " +
        "or @Name='Microsoft-Windows-Power-Troubleshooter' or @Name='Microsoft-Windows-Resource-Exhaustion-Detector' " +
        "or @Name='Microsoft-Windows-DxgKrnl'] or (Provider[@Name='Microsoft-Windows-Kernel-Power'] " +
        "and (EventID=42 or EventID=107 or EventID=105 or EventID=506 or EventID=507))]]";
    private const string AppFailures = "*[System[(Provider[@Name='Application Error' or @Name='Application Hang'] " +
        "and (EventID=1000 or EventID=1002)) or (Provider[@Name='Windows Error Reporting'] and EventID=1001)]]";
    private readonly List<EventLogWatcher> _watchers = new();
    private readonly Action<GameWindowsEvent> _onEvent;
    private readonly Action<string, string?> _onState;
    private readonly Dictionary<string, string> _coverage = new();
    private volatile bool _disposed;
    private bool _displaySubscribed;

    public IReadOnlyDictionary<string, string> Coverage => _coverage;

    public GameWindowsEvents(Action<GameWindowsEvent> onEvent, Action<string, string?> onState)
    {
        _onEvent = onEvent;
        _onState = onState;
        Watch("System", GraphicsAndPower);
        Watch("Application", AppFailures);
        Watch("Microsoft-Windows-DxgKrnl/Operational", "*");
        Watch("Microsoft-Windows-Dwm-Core/Operational", "*");
        Watch("Microsoft-Windows-PushNotification-Platform/Operational", "*");
        Watch("Microsoft-Windows-PushNotification-Platform/Admin", "*");

        try
        {
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
            _displaySubscribed = true;
            _coverage["displaySettingsChanged"] = "subscribed";
        }
        catch (InvalidOperationException ex) { _coverage["displaySettingsChanged"] = ex.GetType().Name; }
    }

    private void Watch(string channel, string filter)
    {
        EventLogWatcher? watcher = null;
        try
        {
            using var configuration = new EventLogConfiguration(channel);
            if (!configuration.IsEnabled)
            {
                _coverage[channel] = "disabled";
                return;
            }
            watcher = new EventLogWatcher(new EventLogQuery(channel, PathType.LogName, filter));
            watcher.EventRecordWritten += (_, e) => OnRecord(channel, e);
            watcher.Enabled = true;
            _watchers.Add(watcher);
            _coverage[channel] = "subscribed";
        }
        catch (Exception ex) when (ex is EventLogException or UnauthorizedAccessException or InvalidOperationException)
        {
            watcher?.Dispose();
            _coverage[channel] = ex.GetType().Name;
        }
    }

    private void OnRecord(string channel, EventRecordWrittenEventArgs args)
    {
        using var record = args.EventRecord;
        if (_disposed) return;
        if (args.EventException != null)
        {
            _onState("windowsEventSourceError", $"{channel}: {args.EventException.GetType().Name}");
            return;
        }
        try
        {
            if (record?.TimeCreated is not DateTime timestamp) return;
            Dictionary<string, string>? details = channel == "Application" ? ReadApplicationDetails(record) : null;
            _onEvent(new(channel, record.ProviderName, record.Id, record.Level, record.RecordId, record.ProcessId,
                new DateTimeOffset(timestamp).ToUniversalTime(), details));
        }
        catch (Exception ex) when (ex is EventLogException or System.Xml.XmlException)
        {
            _onState("windowsEventReadError", $"{channel}: {ex.GetType().Name}");
        }
    }

    private static Dictionary<string, string> ReadApplicationDetails(EventRecord record)
    {
        var details = new Dictionary<string, string>();
        var xml = XDocument.Parse(record.ToXml());
        foreach (var field in xml.Descendants().Where(element => element.Name.LocalName == "Data"))
        {
            string? name = field.Attribute("Name")?.Value;
            if (name is "AppName" or "ModuleName" or "FaultingApplicationName" or "FaultingModuleName" or "ProcessId" or "ExceptionCode" or "EventName")
                details.TryAdd(name, field.Value.Length <= 256 ? field.Value : field.Value[..256]);
        }
        return details;
    }

    private void DisplayChanged(object? sender, EventArgs e)
    {
        if (!_disposed) _onState("displaySettingsChanged", null);
    }

    public void Dispose()
    {
        _disposed = true;
        if (_displaySubscribed) SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        foreach (var watcher in _watchers) watcher.Dispose();
        _watchers.Clear();
    }
}
