namespace JustPractise.Core.Metronome;

/// <summary>Welche Klicks eine Lautstärke betrifft.</summary>
public enum ClickLevel
{
    /// <summary>Die normalen Schläge; zugleich die Lautstärke des Metronoms.</summary>
    Beat,

    /// <summary>Die betonte Eins.</summary>
    Accent,

    /// <summary>Die Klicks der Unterteilung zwischen den Schlägen.</summary>
    Subdivision,
}

/// <summary>Bereich und Standard der drei Lautstärken in dB, auf einer gemeinsamen Skala.</summary>
/// <remarks>
/// Die drei Klänge haben dieselbe Grundlautstärke; erst diese Werte machen die Betonung lauter und die Unterteilung
/// leiser. So zeigt die Lage der drei Knöpfe auf dem Regler, wie laut die Klicks wirklich sind.
/// </remarks>
public static class ClickLevels
{
    public const double MinDb = -30;
    public const double MaxDb = 10;

    public static double DefaultDb(ClickLevel level) => level switch
    {
        ClickLevel.Accent => 4,
        ClickLevel.Subdivision => -6,
        _ => 0,
    };
}
