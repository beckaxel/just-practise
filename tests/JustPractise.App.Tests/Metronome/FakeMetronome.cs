using JustPractise.Audio;
using JustPractise.Audio.Graph;
using JustPractise.Core.Metronome;

namespace JustPractise.App.Tests.Metronome;

/// <summary>Ein Metronom ohne Audio. Den Schlag setzt der Test.</summary>
internal sealed class FakeMetronome : IMetronome
{
    public bool IsRunning { get; private set; }

    public int Bpm { get; private set; }

    public Meter Meter { get; private set; }

    public double VolumeDb { get; private set; }

    public BeatInfo? LastBeat { get; set; }

    public void SetRunning(bool running)
    {
        IsRunning = running;
        if (!running)
        {
            LastBeat = null;
        }
    }

    public void SetTempo(int bpm) => Bpm = bpm;

    public void SetMeter(Meter meter) => Meter = meter;

    public int Subdivisions { get; private set; } = 1;

    public void SetSubdivisions(int subdivisions) => Subdivisions = subdivisions;

    public BeatAccents Accents { get; private set; } = BeatAccents.First;

    public void SetAccents(BeatAccents accents) => Accents = accents;

    public double Swing { get; private set; } = 0.5;

    public void SetSwing(double swing) => Swing = swing;

    public double SkipChance { get; private set; }

    public void SetSkipChance(double chance) => SkipChance = chance;

    public ClickSet Sound { get; private set; }

    public int Previews { get; private set; }

    public void SetSound(ClickSet sounds) => Sound = sounds;

    public void Preview() => Previews++;

    public CustomClickFiles? CustomFiles { get; private set; }

    /// <summary>Diese Pfade „lassen sich nicht lesen“.</summary>
    public HashSet<string> Unreadable { get; } = [];

    public Task<IReadOnlyList<ClickLevel>> SetCustomSoundAsync(CustomClickFiles files)
    {
        Sound = ClickSet.Custom;
        CustomFiles = files;
        IReadOnlyList<ClickLevel> failed = [.. Enum.GetValues<ClickLevel>().Where(level => files.For(level) is { } path && Unreadable.Contains(path))];
        return Task.FromResult(failed);
    }

    public double AccentVolumeDb { get; private set; }

    public double SubdivisionVolumeDb { get; private set; }

    public void SetVolume(ClickLevel level, double volumeDb)
    {
        switch (level)
        {
            case ClickLevel.Accent:
                AccentVolumeDb = volumeDb;
                break;
            case ClickLevel.Subdivision:
                SubdivisionVolumeDb = volumeDb;
                break;
            case ClickLevel.Beat:
            default:
                VolumeDb = volumeDb;
                break;
        }
    }
}
