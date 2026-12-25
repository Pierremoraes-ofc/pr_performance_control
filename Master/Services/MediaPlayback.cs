namespace Master.Services;

internal enum MediaCommand { Play, Pause, Stop, Previous, Next }
internal enum MediaPlaybackState { Stopped, Playing, Paused }
internal enum MediaPlayerSource { WindowsMediaPlayer, Vlc }

[Flags]
internal enum MediaControls { None = 0, Play = 1, Pause = 2, Stop = 4, Previous = 8, Next = 16 }

internal sealed record MediaPlayback(string Title, string Artist, MediaPlaybackState State,
    double Position, double Duration, MediaControls Controls, MediaPlayerSource Source,
    string? Session = null, nint Window = 0, int ProcessId = 0)
{
    public string PlayerName => Source == MediaPlayerSource.Vlc ? "VLC" : "Media Player do Windows";
    public bool Can(MediaCommand command) => (Controls & (command switch
    {
        MediaCommand.Play => MediaControls.Play,
        MediaCommand.Pause => MediaControls.Pause,
        MediaCommand.Stop => MediaControls.Stop,
        MediaCommand.Previous => MediaControls.Previous,
        _ => MediaControls.Next
    })) != 0;
}
