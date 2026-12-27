using System.Text.Json;

namespace JustPractise.Core.Exercises;

/// <summary>Die Intervalle der Intervallübung, von der Prime (dem Grundton selbst) aufwärts bis zur Quartdezime, benannt nach der Stufe.</summary>
public enum IntervalKind
{
    Prime,
    SharpPrime,
    DoubleFlatSecond,
    FlatSecond,
    Second,
    SharpSecond,
    DoubleFlatThird,
    FlatThird,
    Third,
    SharpThird,
    FlatFourth,
    Fourth,
    SharpFourth,
    FlatFifth,
    Fifth,
    SharpFifth,
    DoubleFlatSixth,
    FlatSixth,
    Sixth,
    SharpSixth,
    DoubleFlatSeventh,
    FlatSeventh,
    Seventh,
    SharpSeventh,
    FlatOctave,
    Octave,
    SharpOctave,
    DoubleFlatNinth,
    FlatNinth,
    Ninth,
    SharpNinth,
    DoubleFlatTenth,
    FlatTenth,
    Tenth,
    SharpTenth,
    FlatEleventh,
    Eleventh,
    SharpEleventh,
    FlatTwelfth,
    Twelfth,
    SharpTwelfth,
    DoubleFlatThirteenth,
    FlatThirteenth,
    Thirteenth,
    SharpThirteenth,
    DoubleFlatFourteenth,
    FlatFourteenth,
    Fourteenth,
    SharpFourteenth,
}

/// <summary>Was zu jedem Intervall gehört: wie viele Stammtöne und Halbtöne es umfasst, seine Stufe und die Stufen der Übung.</summary>
public static class Intervals
{
    public const int MinLevel = 1;
    public const int MaxLevel = 5;
    public const int DefaultLevel = 2;

    /// <summary>Alle Intervalle in der Reihenfolge der Einstellungen.</summary>
    public static IReadOnlyList<IntervalKind> All { get; } = Enum.GetValues<IntervalKind>();

    /// <summary>Was die einfache Auswahl zeigt: die großen, kleinen und reinen Intervalle von der Prime bis zur Oktave.</summary>
    public static IReadOnlyList<IntervalKind> Simple { get; } =
    [
        IntervalKind.Prime, IntervalKind.FlatSecond, IntervalKind.Second, IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.Fourth, IntervalKind.Fifth,
        IntervalKind.FlatSixth, IntervalKind.Sixth, IntervalKind.FlatSeventh, IntervalKind.Seventh, IntervalKind.Octave,
    ];

    /// <summary>
    /// Stammtöne und Halbtöne über dem Grundton. Die Stammtöne sorgen für die richtige Schreibweise: ♯4 von C ist F♯,
    /// ♭5 ist G♭, obwohl beide gleich klingen.
    /// </summary>
    public static (int Letters, int Semitones) Step(IntervalKind kind) => kind switch
    {
        IntervalKind.Prime => (0, 0),
        IntervalKind.SharpPrime => (0, 1),
        IntervalKind.DoubleFlatSecond => (1, 0),
        IntervalKind.FlatSecond => (1, 1),
        IntervalKind.Second => (1, 2),
        IntervalKind.SharpSecond => (1, 3),
        IntervalKind.DoubleFlatThird => (2, 2),
        IntervalKind.FlatThird => (2, 3),
        IntervalKind.Third => (2, 4),
        IntervalKind.SharpThird => (2, 5),
        IntervalKind.FlatFourth => (3, 4),
        IntervalKind.Fourth => (3, 5),
        IntervalKind.SharpFourth => (3, 6),
        IntervalKind.FlatFifth => (4, 6),
        IntervalKind.Fifth => (4, 7),
        IntervalKind.SharpFifth => (4, 8),
        IntervalKind.DoubleFlatSixth => (5, 7),
        IntervalKind.FlatSixth => (5, 8),
        IntervalKind.Sixth => (5, 9),
        IntervalKind.SharpSixth => (5, 10),
        IntervalKind.DoubleFlatSeventh => (6, 9),
        IntervalKind.FlatSeventh => (6, 10),
        IntervalKind.Seventh => (6, 11),
        IntervalKind.SharpSeventh => (6, 12),
        IntervalKind.FlatOctave => (7, 11),
        IntervalKind.Octave => (7, 12),
        IntervalKind.SharpOctave => (7, 13),
        IntervalKind.DoubleFlatNinth => (8, 12),
        IntervalKind.FlatNinth => (8, 13),
        IntervalKind.Ninth => (8, 14),
        IntervalKind.SharpNinth => (8, 15),
        IntervalKind.DoubleFlatTenth => (9, 14),
        IntervalKind.FlatTenth => (9, 15),
        IntervalKind.Tenth => (9, 16),
        IntervalKind.SharpTenth => (9, 17),
        IntervalKind.FlatEleventh => (10, 16),
        IntervalKind.Eleventh => (10, 17),
        IntervalKind.SharpEleventh => (10, 18),
        IntervalKind.FlatTwelfth => (11, 18),
        IntervalKind.Twelfth => (11, 19),
        IntervalKind.SharpTwelfth => (11, 20),
        IntervalKind.DoubleFlatThirteenth => (12, 19),
        IntervalKind.FlatThirteenth => (12, 20),
        IntervalKind.Thirteenth => (12, 21),
        IntervalKind.SharpThirteenth => (12, 22),
        IntervalKind.DoubleFlatFourteenth => (13, 21),
        IntervalKind.FlatFourteenth => (13, 22),
        IntervalKind.Fourteenth => (13, 23),
        IntervalKind.SharpFourteenth => (13, 24),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Die Stufe als Akkordton, z. B. „♭7“ oder „♯11“.</summary>
    public static string Symbol(IntervalKind kind) => kind switch
    {
        IntervalKind.Prime => "1",
        IntervalKind.SharpPrime => "♯1",
        IntervalKind.DoubleFlatSecond => "♭♭2",
        IntervalKind.FlatSecond => "♭2",
        IntervalKind.Second => "2",
        IntervalKind.SharpSecond => "♯2",
        IntervalKind.DoubleFlatThird => "♭♭3",
        IntervalKind.FlatThird => "♭3",
        IntervalKind.Third => "3",
        IntervalKind.SharpThird => "♯3",
        IntervalKind.FlatFourth => "♭4",
        IntervalKind.Fourth => "4",
        IntervalKind.SharpFourth => "♯4",
        IntervalKind.FlatFifth => "♭5",
        IntervalKind.Fifth => "5",
        IntervalKind.SharpFifth => "♯5",
        IntervalKind.DoubleFlatSixth => "♭♭6",
        IntervalKind.FlatSixth => "♭6",
        IntervalKind.Sixth => "6",
        IntervalKind.SharpSixth => "♯6",
        IntervalKind.DoubleFlatSeventh => "♭♭7",
        IntervalKind.FlatSeventh => "♭7",
        IntervalKind.Seventh => "7",
        IntervalKind.SharpSeventh => "♯7",
        IntervalKind.FlatOctave => "♭8",
        IntervalKind.Octave => "8",
        IntervalKind.SharpOctave => "♯8",
        IntervalKind.DoubleFlatNinth => "♭♭9",
        IntervalKind.FlatNinth => "♭9",
        IntervalKind.Ninth => "9",
        IntervalKind.SharpNinth => "♯9",
        IntervalKind.DoubleFlatTenth => "♭♭10",
        IntervalKind.FlatTenth => "♭10",
        IntervalKind.Tenth => "10",
        IntervalKind.SharpTenth => "♯10",
        IntervalKind.FlatEleventh => "♭11",
        IntervalKind.Eleventh => "11",
        IntervalKind.SharpEleventh => "♯11",
        IntervalKind.FlatTwelfth => "♭12",
        IntervalKind.Twelfth => "12",
        IntervalKind.SharpTwelfth => "♯12",
        IntervalKind.DoubleFlatThirteenth => "♭♭13",
        IntervalKind.FlatThirteenth => "♭13",
        IntervalKind.Thirteenth => "13",
        IntervalKind.SharpThirteenth => "♯13",
        IntervalKind.DoubleFlatFourteenth => "♭♭14",
        IntervalKind.FlatFourteenth => "♭14",
        IntervalKind.Fourteenth => "14",
        IntervalKind.SharpFourteenth => "♯14",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>
    /// Die Intervalle einer Stufe, jede schließt die vorigen ein: 1 Dreiklangstöne, 2 dazu die Septimen,
    /// 3 die übrigen gebräuchlichen bis zur Oktave, 4 dazu 9, 11 und 13, 5 dazu die alterierten Optionen. Seltene wie
    /// ♭♭3 oder ♯6 und Prime, Oktave, Dezime, Duodezime und Quartdezime gehören zu keiner Stufe.
    /// </summary>
    public static IReadOnlyList<IntervalKind> ForLevel(int level)
    {
        var clamped = Math.Clamp(level, MinLevel, MaxLevel);
        var chosen = new HashSet<IntervalKind>();
        for (var step = MinLevel; step <= clamped; step++)
        {
            chosen.UnionWith(Added(step));
        }

        return [.. All.Where(chosen.Contains)];
    }

    /// <summary>Liest Namen wie <c>flatSeventh</c>, kleinste zuerst; unbekannte fallen weg.</summary>
    public static IReadOnlyList<IntervalKind> FromFile(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var chosen = names
            .Select(name => Enum.TryParse<IntervalKind>(name, ignoreCase: true, out var kind) && Enum.IsDefined(kind) ? kind : (IntervalKind?)null)
            .OfType<IntervalKind>()
            .ToHashSet();
        return [.. All.Where(chosen.Contains)];
    }

    public static IReadOnlyList<string> ToFile(IEnumerable<IntervalKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        var chosen = kinds.ToHashSet();
        return [.. All.Where(chosen.Contains).Select(kind => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()))];
    }

    /// <summary>Die Stufe, deren Intervalle genau diese sind; sonst <c>null</c>.</summary>
    public static int? LevelOf(IReadOnlyCollection<IntervalKind> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);
        for (var level = MinLevel; level <= MaxLevel; level++)
        {
            var expected = ForLevel(level);
            if (expected.Count == intervals.Count && expected.All(intervals.Contains))
            {
                return level;
            }
        }

        return null;
    }

    private static IntervalKind[] Added(int level) => level switch
    {
        1 => [IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.Fifth],
        2 => [IntervalKind.FlatSeventh, IntervalKind.Seventh],
        3 =>
        [
            IntervalKind.FlatSecond, IntervalKind.Second, IntervalKind.Fourth, IntervalKind.SharpFourth,
            IntervalKind.FlatFifth, IntervalKind.SharpFifth, IntervalKind.FlatSixth, IntervalKind.Sixth,
        ],
        4 => [IntervalKind.Ninth, IntervalKind.Eleventh, IntervalKind.Thirteenth],
        _ => [IntervalKind.FlatNinth, IntervalKind.SharpNinth, IntervalKind.SharpEleventh, IntervalKind.FlatThirteenth],
    };
}
