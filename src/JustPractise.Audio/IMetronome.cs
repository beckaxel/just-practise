using JustPractise.Audio.Graph;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio;

/// <summary>Das Metronom, wie es die Oberfläche sieht. Alle Aufrufe vom UI-Thread.</summary>
public interface IMetronome
{
    bool IsRunning { get; }

    int Bpm { get; }

    Meter Meter { get; }

    /// <summary>Klicks pro Schlag: 1 ohne Unterteilung, 2 Achtel, 3 Triolen, 4 Sechzehntel, 5 Quintolen, 6 Sextolen.</summary>
    int Subdivisions { get; }

    /// <summary>Die betonten Schläge; ab Werk nur die Eins.</summary>
    BeatAccents Accents { get; }

    /// <summary>Swing für Achtel und Sechzehntel, 0,5 (gerade) bis 0,75 (punktiert).</summary>
    double Swing { get; }

    /// <summary>Mit welcher Wahrscheinlichkeit ein Schlag ausfällt, 0 (nie) bis 1.</summary>
    double SkipChance { get; }

    /// <summary>Das Klangset, ab Werk der Klick.</summary>
    ClickSet Sound { get; }

    /// <summary>Der zuletzt berechnete Schlag für die Schlaganzeige, <c>null</c> wenn das Metronom steht.</summary>
    BeatInfo? LastBeat { get; }

    /// <summary>Startet (immer mit der Eins) oder hält an.</summary>
    void SetRunning(bool running);

    void SetTempo(int bpm);

    void SetMeter(Meter meter);

    void SetSubdivisions(int subdivisions);

    void SetAccents(BeatAccents accents);

    void SetSwing(double swing);

    void SetSkipChance(double chance);

    void SetSound(ClickSet sounds);

    /// <summary>
    /// Lädt eigene Audiodateien als Klänge und setzt sie ein. Liefert die Klänge, deren Datei sich nicht lesen ließ
    /// (fehlt oder kein Audio); dort klingt der Klick.
    /// </summary>
    Task<IReadOnlyList<ClickLevel>> SetCustomSoundAsync(CustomClickFiles files);

    /// <summary>Spielt zum Anhören einmal Betonung, Unterteilung und Schlag, wenn das Metronom steht.</summary>
    void Preview();

    /// <summary>Die Lautstärke der Schläge, der Betonung oder der Unterteilung, in dB auf einer gemeinsamen Skala.</summary>
    void SetVolume(ClickLevel level, double volumeDb);
}
