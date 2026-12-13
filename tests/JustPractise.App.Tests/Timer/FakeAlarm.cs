using JustPractise.Audio;
using JustPractise.Core.Timer;

namespace JustPractise.App.Tests.Timer;

/// <summary>Spielt nichts und merkt sich, was klingen sollte.</summary>
internal sealed class FakeAlarm : IAlarm
{
    public static readonly TimeSpan Length = TimeSpan.FromSeconds(4);

    public List<string> Calls { get; } = [];

    public double VolumeDb { get; private set; }

    /// <summary>Eigene Dateien lassen sich nicht lesen.</summary>
    public bool FileFails { get; set; }

    public Task<AlarmStart?> PlayAsync(TimerSound sound, string? file)
    {
        Calls.Add(sound == TimerSound.Custom ? $"play {file}" : $"play {sound}");
        return Task.FromResult<AlarmStart?>(new AlarmStart(Length, FileFails && sound == TimerSound.Custom));
    }

    public void Silence() => Calls.Add("silence");

    public void SetVolume(double volumeDb) => VolumeDb = volumeDb;
}
