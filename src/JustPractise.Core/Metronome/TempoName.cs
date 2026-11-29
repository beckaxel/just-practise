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

    public static string For(int bpm)
    {
        var name = Names[0].Name;
        foreach (var (fromBpm, candidate) in Names)
        {
            if (bpm >= fromBpm)
            {
                name = candidate;
            }
        }

        return name;
    }
}
