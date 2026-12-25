namespace Master.Services;

internal static class DesktopAudioWave
{
    private static readonly MediaAudioWave Capture = new();
    private static readonly HashSet<Action> Listeners = [];
    private static System.Windows.Forms.Timer? _timer;

    public static AudioWaveLevel[] Current { get; private set; } = [];

    public static void Subscribe(Action listener)
    {
        if (!Listeners.Add(listener) || Listeners.Count != 1) return;
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = 33 };
            _timer.Tick += (_, _) => Update();
        }
        _timer.Start();
    }

    public static void Unsubscribe(Action listener)
    {
        if (!Listeners.Remove(listener) || Listeners.Count != 0) return;
        _timer?.Stop();
        Capture.SetActive(false);
        Current = [];
    }

    private static void Update()
    {
        Capture.SetActive(true);
        var levels = Capture.ReadLevels();
        if (Current.Length == 0 && levels.Length == 0) return;
        Current = levels;
        foreach (var listener in Listeners.ToArray()) listener();
    }
}
