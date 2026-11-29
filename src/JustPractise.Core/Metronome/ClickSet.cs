namespace JustPractise.Core.Metronome;

/// <summary>Die mitgelieferten Klangsets des Metronoms; jedes hat einen Klang für Betonung, Schlag und Unterteilung.</summary>
public enum ClickSet
{
    /// <summary>Der elektronische Klick, wie bisher.</summary>
    Click,

    /// <summary>Holzblock: trocken und warm, setzt sich gut gegen Bläser durch.</summary>
    Woodblock,

    /// <summary>Claves: hell, kurz und sehr präzise.</summary>
    Claves,

    /// <summary>Cowbell: metallisch und durchdringend.</summary>
    Cowbell,

    /// <summary>Geschlossene Hi-Hat, die Betonung etwas offener.</summary>
    HiHat,

    /// <summary>Ein reiner Ton, sehr unaufdringlich.</summary>
    Beep,

    /// <summary>Tick-Tack wie ein Pendelmetronom, die Eins mit Glöckchen.</summary>
    Mechanical,

    /// <summary>Eigene Audiodateien für Betonung, Schlag und Unterteilung; wo eine fehlt, klingt der Klick.</summary>
    Custom,
}
