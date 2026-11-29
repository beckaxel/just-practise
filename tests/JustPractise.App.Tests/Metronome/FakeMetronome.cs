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

    public bool AccentFirst { get; private set; } = true;

    public void SetAccentFirst(bool accent) => AccentFirst = accent;

    public double Swing { get; private set; } = 0.5;

    public void SetSwing(double swing) => Swing = swing;

    public ClickSet Sound { get; private set; }

    public int Previews { get; private set; }

    public void SetSound(ClickSet sounds) => Sound = sounds;

    public void Preview() => Previews++;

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
