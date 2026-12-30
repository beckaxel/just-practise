namespace JustPractise.Core.Exercises;

/// <summary>Die Akkorde der Akkordübung.</summary>
public enum ChordKind
{
    Major,
    Minor,
    Diminished,
    Augmented,
    Sus4,
    MajorSeventh,
    DominantSeventh,
    MinorSeventh,
    HalfDiminished,
    DiminishedSeventh,
    MinorMajorSeventh,
    Sixth,
    MinorSixth,
}

/// <summary>Ein Akkordton: seine Stufe wie „♭7“ und wie viele Stammtöne und Halbtöne er über dem Grundton liegt.</summary>
public readonly record struct ChordStep(string Degree, int Letters, int Semitones);

/// <summary>Was zu jedem Akkord gehört: Symbol, Töne und die Stufen der Übung.</summary>
public static class Chords
{
    public const int MinLevel = 1;
    public const int MaxLevel = 5;
    public const int DefaultLevel = 2;

    private static readonly ChordStep Root = new("1", 0, 0);
    private static readonly ChordStep FlatThird = new("♭3", 2, 3);
    private static readonly ChordStep Third = new("3", 2, 4);
    private static readonly ChordStep Fourth = new("4", 3, 5);
    private static readonly ChordStep FlatFifth = new("♭5", 4, 6);
    private static readonly ChordStep Fifth = new("5", 4, 7);
    private static readonly ChordStep SharpFifth = new("♯5", 4, 8);
    private static readonly ChordStep Sixth = new("6", 5, 9);
    private static readonly ChordStep DoubleFlatSeventh = new("♭♭7", 6, 9);
    private static readonly ChordStep FlatSeventh = new("♭7", 6, 10);
    private static readonly ChordStep Seventh = new("7", 6, 11);

    /// <summary>Alle Akkorde in der Reihenfolge der Einstellungen.</summary>
    public static IReadOnlyList<ChordKind> All { get; } = Enum.GetValues<ChordKind>();

    /// <summary>
    /// Die Töne von unten nach oben. Die Stammtöne sorgen für die richtige Schreibweise: Die verminderte Septime von C
    /// ist H♭♭, nicht A.
    /// </summary>
    public static IReadOnlyList<ChordStep> Steps(ChordKind kind) => kind switch
    {
        ChordKind.Major => [Root, Third, Fifth],
        ChordKind.Minor => [Root, FlatThird, Fifth],
        ChordKind.Diminished => [Root, FlatThird, FlatFifth],
        ChordKind.Augmented => [Root, Third, SharpFifth],
        ChordKind.Sus4 => [Root, Fourth, Fifth],
        ChordKind.MajorSeventh => [Root, Third, Fifth, Seventh],
        ChordKind.DominantSeventh => [Root, Third, Fifth, FlatSeventh],
        ChordKind.MinorSeventh => [Root, FlatThird, Fifth, FlatSeventh],
        ChordKind.HalfDiminished => [Root, FlatThird, FlatFifth, FlatSeventh],
        ChordKind.DiminishedSeventh => [Root, FlatThird, FlatFifth, DoubleFlatSeventh],
        ChordKind.MinorMajorSeventh => [Root, FlatThird, Fifth, Seventh],
        ChordKind.Sixth => [Root, Third, Fifth, Sixth],
        _ => [Root, FlatThird, Fifth, Sixth],
    };

    /// <summary>Der Akkord in Noten, von unten nach oben ab diesem Grundton.</summary>
    public static IReadOnlyList<WrittenNote> Notes(WrittenNote root, ChordKind kind) =>
    [
        .. Steps(kind).Select(step =>
        {
            var natural = new WrittenNote(root.Step + step.Letters, 0);
            return natural with { Alter = root.Midi + step.Semitones - natural.Midi };
        }),
    ];

    /// <summary>Was im Akkordsymbol hinter dem Grundton steht, z. B. „m7♭5“; beim Dur-Dreiklang nichts.</summary>
    public static string Symbol(ChordKind kind) => Quality(kind) + Extension(kind);

    /// <summary>Was davon so groß wie der Grundton steht: das „m“ aller Mollakkorde.</summary>
    public static string Quality(ChordKind kind) => kind switch
    {
        ChordKind.Minor or ChordKind.MinorSeventh or ChordKind.HalfDiminished or ChordKind.MinorMajorSeventh or ChordKind.MinorSixth => "m",
        _ => "",
    };

    /// <summary>Was davon hochgestellt steht, z. B. „maj7“ oder „7♭5“.</summary>
    public static string Extension(ChordKind kind) => kind switch
    {
        ChordKind.Major or ChordKind.Minor => "",
        ChordKind.Diminished => "dim",
        ChordKind.Augmented => "aug",
        ChordKind.Sus4 => "sus4",
        ChordKind.MajorSeventh => "maj7",
        ChordKind.DominantSeventh or ChordKind.MinorSeventh => "7",
        ChordKind.HalfDiminished => "7♭5",
        ChordKind.DiminishedSeventh => "dim7",
        ChordKind.MinorMajorSeventh => "(maj7)",
        _ => "6",
    };

    /// <summary>Die Akkorde einer Stufe, jede schließt die vorigen ein.</summary>
    public static IReadOnlyList<ChordKind> ForLevel(int level)
    {
        var clamped = Math.Clamp(level, MinLevel, MaxLevel);
        return [.. All.Where(kind => LevelOf(kind) <= clamped)];
    }

    /// <summary>Die Stufe, deren Akkorde genau diese sind; sonst <c>null</c>.</summary>
    public static int? LevelOf(IReadOnlyCollection<ChordKind> chords)
    {
        ArgumentNullException.ThrowIfNull(chords);
        for (var level = MinLevel; level <= MaxLevel; level++)
        {
            var expected = ForLevel(level);
            if (expected.Count == chords.Count && expected.All(chords.Contains))
            {
                return level;
            }
        }

        return null;
    }

    private static int LevelOf(ChordKind kind) => kind switch
    {
        ChordKind.Major or ChordKind.Minor => 1,
        ChordKind.MajorSeventh or ChordKind.DominantSeventh or ChordKind.MinorSeventh => 2,
        ChordKind.Diminished or ChordKind.Augmented or ChordKind.Sus4 => 3,
        ChordKind.HalfDiminished or ChordKind.DiminishedSeventh or ChordKind.Sixth or ChordKind.MinorSixth => 4,
        _ => 5,
    };
}
