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

    public BeatAccents Accents => session.Accents;

    public double Swing => session.Swing;

    public double SkipChance => session.SkipChance;

    public ClickSet Sound => session.ClickSet;

    public BeatInfo? LastBeat => session.Status.LastBeat;

    public void SetRunning(bool running) => session.SetMetronomeRunning(running);

    public void SetTempo(int bpm) => session.SetMetronomeTempo(bpm);

    public void SetMeter(Meter meter) => session.SetMetronomeMeter(meter);

    public void SetSubdivisions(int subdivisions) => session.SetMetronomeSubdivisions(subdivisions);

    public void SetAccents(BeatAccents accents) => session.SetMetronomeAccents(accents);

    public void SetSwing(double swing) => session.SetMetronomeSwing(swing);

    public void SetSkipChance(double chance) => session.SetMetronomeSkipChance(chance);

    public void SetSound(ClickSet sounds) => session.SetMetronomeSound(sounds);

    public void Preview() => session.PreviewMetronome();

    public Task<IReadOnlyList<ClickLevel>> SetCustomSoundAsync(CustomClickFiles files) => session.SetMetronomeCustomSoundAsync(files);

    public void SetVolume(ClickLevel level, double volumeDb) => session.SetMetronomeVolume(level, volumeDb);
}
