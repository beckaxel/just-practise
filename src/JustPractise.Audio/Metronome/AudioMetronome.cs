using JustPractise.Audio.Graph;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Metronome;

/// <summary>Das Metronom für die Oberfläche: schickt Befehle an den Audio-Thread.</summary>
public sealed class AudioMetronome(AudioSession session) : IMetronome
{
    public bool IsRunning => session.MetronomeRunning;

    public int Bpm => session.Bpm;

    public Meter Meter => session.Meter;

    public int Subdivisions => session.Subdivisions;

    public bool AccentFirst => session.AccentFirst;

    public double Swing => session.Swing;

    public BeatInfo? LastBeat => session.Status.LastBeat;

    public void SetRunning(bool running) => session.SetMetronomeRunning(running);

    public void SetTempo(int bpm) => session.SetMetronomeTempo(bpm);

    public void SetMeter(Meter meter) => session.SetMetronomeMeter(meter);

    public void SetSubdivisions(int subdivisions) => session.SetMetronomeSubdivisions(subdivisions);

    public void SetAccentFirst(bool accent) => session.SetMetronomeAccentFirst(accent);

    public void SetSwing(double swing) => session.SetMetronomeSwing(swing);

    public void SetVolume(ClickLevel level, double volumeDb) => session.SetMetronomeVolume(level, volumeDb);
}
