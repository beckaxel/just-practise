namespace JustPractise.Core.Metronome;

/// <summary>Die italienische Tempobezeichnung zu einem Tempo, z. B. Andante oder Allegro.</summary>
/// <remarks>
/// Die Grenzen sind Konvention und schwanken zwischen Quellen und Metronomen; hier eine gängige Einteilung ohne
/// Überschneidungen, jeweils ab der genannten Untergrenze. Die Namen sind in jeder Sprache italienisch und werden
/// deshalb nicht übersetzt.
/// </remarks>
public static class TempoName
{
    private static readonly (int FromBpm, string Name)[] Names =
    [
        (0, "Grave"),
        (40, "Largo"),
        (60, "Larghetto"),
        (66, "Adagio"),
        (76, "Andante"),
        (108, "Moderato"),
        (120, "Allegro"),
        (156, "Vivace"),
        (176, "Presto"),
        (200, "Prestissimo"),
    ];

    /// <summary>Alle Bezeichnungen von langsam nach schnell.</summary>
    public static IReadOnlyList<string> All { get; } = [.. Names.Select(entry => entry.Name)];

    public static string For(int bpm) => Names[IndexOf(bpm)].Name;

    /// <summary>Die Stelle der Bezeichnung zu diesem Tempo in <see cref="All"/>.</summary>
    public static int IndexOf(int bpm) => Math.Max(0, Array.FindLastIndex(Names, entry => bpm >= entry.FromBpm));

    /// <summary>Das mittlere Tempo einer Bezeichnung, innerhalb dessen, was das Metronom kann.</summary>
    public static int MiddleBpm(int index)
    {
        var from = Math.Max(Names[index].FromBpm, BeatClock.MinBpm);
        var to = index + 1 < Names.Length ? Names[index + 1].FromBpm - 1 : BeatClock.MaxBpm;
        return (from + to + 1) / 2;
    }
}
