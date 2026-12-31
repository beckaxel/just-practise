using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Graph;

public enum AudioCommandKind
{
    None,
    MetronomeStart,
    MetronomeStop,
    MetronomeTempo,
    MetronomeMeter,
    MetronomeVolume,
    MetronomeSubdivisions,
    MetronomeAccents,
    MetronomeSwing,
    MetronomeSkipChance,
    MetronomeSound,
    MetronomePreview,
    PlayerLoad,
    PlayerPlay,
    PlayerPause,
    PlayerSeek,
    PlayerTempo,
    PlayerPitch,
    PlayerVolume,
    PlayerRange,
    PlayerLoop,
    TonePlay,
    ToneVolume,
    KeyPress,
    KeyRelease,
    KeyReleaseAll,
    AlarmPlay,
    AlarmVolume,
    MasterVolume,
}

/// <summary>
/// Ein Befehl an den Audio-Thread. Ein Struct, damit beim Einstellen und Abholen kein Speicher entsteht.
/// <see cref="Payload"/> trägt nur fertig angelegte Objekte hinein, etwa eine geladene Datei.
/// </summary>
public readonly record struct AudioCommand(AudioCommandKind Kind, long Number = 0, int Second = 0, double Value = 0, object? Payload = null, long Until = 0)
{
    public static AudioCommand MetronomeStart() => new(AudioCommandKind.MetronomeStart);

    public static AudioCommand MetronomeStop() => new(AudioCommandKind.MetronomeStop);

    public static AudioCommand MetronomeTempo(int bpm) => new(AudioCommandKind.MetronomeTempo, bpm);

    public static AudioCommand MetronomeMeter(Meter meter) => new(AudioCommandKind.MetronomeMeter, meter.Beats, meter.NoteValue);

    public static AudioCommand MetronomeVolume(ClickLevel level, double volumeDb) => new(AudioCommandKind.MetronomeVolume, (long)level, Value: volumeDb);

    /// <summary>Klicks pro Schlag, 1 ohne Unterteilung bis 6 (Sextolen).</summary>
    /// <summary>Die betonten Schläge, ein Bit pro Schlag.</summary>
    public static AudioCommand MetronomeAccents(BeatAccents accents) => new(AudioCommandKind.MetronomeAccents, accents.Mask);

    /// <summary>Swing als Anteil von 0,5 (gerade) bis 0,75 (punktiert).</summary>
    /// <summary>Setzt ein fertig berechnetes Klangset ein.</summary>
    public static AudioCommand MetronomeSound(ClickSound sound) => new(AudioCommandKind.MetronomeSound, Payload: sound);

    /// <summary>Spielt den Probeklick, wenn das Metronom steht.</summary>
    public static AudioCommand MetronomePreview() => new(AudioCommandKind.MetronomePreview);

    /// <summary>
    /// Spielt einen fertig berechneten Ton (Mono-Samples) der Übungen. Die vorigen verstummen über
    /// <paramref name="dampingFrames"/> Frames; bei 0 klingen sie daneben aus.
    /// </summary>
    public static AudioCommand TonePlay(float[] samples, int dampingFrames = 0) =>
        new(AudioCommandKind.TonePlay, Second: dampingFrames, Payload: samples);

    /// <summary>Schlägt eine Taste an: ihre Aufnahme, der Vorschub darin je Frame und die Anschlagstärke.</summary>
    public static AudioCommand KeyPress(int key, int velocity, float[] samples, double step) =>
        new(AudioCommandKind.KeyPress, key, velocity, step, samples);

    public static AudioCommand KeyRelease(int key) => new(AudioCommandKind.KeyRelease, key);

    public static AudioCommand KeyReleaseAll() => new(AudioCommandKind.KeyReleaseAll);

    /// <summary>Die Lautstärke der Töne und der gespielten Tasten.</summary>
    public static AudioCommand ToneVolume(double volumeDb) => new(AudioCommandKind.ToneVolume, Value: volumeDb);

    /// <summary>Spielt den Klang des Übetimers (Mono-Samples); <c>null</c> hält ihn an.</summary>
    public static AudioCommand AlarmPlay(float[]? samples) => new(AudioCommandKind.AlarmPlay, Payload: samples);

    public static AudioCommand AlarmVolume(double volumeDb) => new(AudioCommandKind.AlarmVolume, Value: volumeDb);

    /// <summary>Die Gesamtlautstärke über allem; −∞ ist stumm.</summary>
    public static AudioCommand MasterVolume(double volumeDb) => new(AudioCommandKind.MasterVolume, Value: volumeDb);

    public static AudioCommand MetronomeSwing(double swing) => new(AudioCommandKind.MetronomeSwing, Value: swing);

    /// <summary>Mit welcher Wahrscheinlichkeit ein Schlag ausfällt, 0 bis 1.</summary>
    public static AudioCommand MetronomeSkipChance(double chance) => new(AudioCommandKind.MetronomeSkipChance, Value: chance);

    public static AudioCommand MetronomeSubdivisions(int subdivisions) => new(AudioCommandKind.MetronomeSubdivisions, subdivisions);

    /// <summary>Setzt eine Datei ein oder nimmt sie mit <c>null</c> heraus. Die bisherige kommt über die Rückgabe zurück.</summary>
    public static AudioCommand PlayerLoad(LoadedTrack? track) => new(AudioCommandKind.PlayerLoad, Payload: track);

    public static AudioCommand PlayerPlay() => new(AudioCommandKind.PlayerPlay);

    public static AudioCommand PlayerPause() => new(AudioCommandKind.PlayerPause);

    public static AudioCommand PlayerSeek(long frame) => new(AudioCommandKind.PlayerSeek, frame);

    public static AudioCommand PlayerTempo(double tempo) => new(AudioCommandKind.PlayerTempo, Value: tempo);

    /// <summary>Verschiebt die Tonhöhe um Halbtöne, auch um Bruchteile davon.</summary>
    public static AudioCommand PlayerPitch(double semitones) => new(AudioCommandKind.PlayerPitch, Value: semitones);

    public static AudioCommand PlayerVolume(double volumeDb) => new(AudioCommandKind.PlayerVolume, Value: volumeDb);

    /// <summary>Begrenzt die Wiedergabe auf die Frames ab <paramref name="start"/> bis vor <paramref name="end"/>.</summary>
    public static AudioCommand PlayerRange(long start, long end) => new(AudioCommandKind.PlayerRange, start, Until: end);

    /// <summary>Wiederholt den Bereich nahtlos (1) oder nicht (0).</summary>
    public static AudioCommand PlayerLoop(bool loop) => new(AudioCommandKind.PlayerLoop, loop ? 1 : 0);
}

/// <summary>Eine Datei, die der Audio-Thread nicht mehr braucht und die außerhalb freigegeben wird.</summary>
public readonly record struct RetiredTrack(LoadedTrack Track);
