namespace JustPractise.Core.Exercises;

/// <summary>Die Intervalle der Intervallübung, aufwärts vom Grundton bis zur Tredezime, benannt nach der Stufe.</summary>
public enum IntervalKind
{
    FlatSecond,
    Second,
    FlatThird,
    Third,
    Fourth,
    SharpFourth,
    FlatFifth,
    Fifth,
    SharpFifth,
    FlatSixth,
    Sixth,
    FlatSeventh,
    Seventh,
    FlatNinth,
    Ninth,
    SharpNinth,
    Eleventh,
    SharpEleventh,
    FlatThirteenth,
    Thirteenth,
}

/// <summary>Was zu jedem Intervall gehört: wie viele Stammtöne und Halbtöne es umfasst, seine Stufe und die Stufen der Übung.</summary>
public static class Intervals
{
    public const int MinLevel = 1;
    public const int MaxLevel = 5;
    public const int DefaultLevel = 2;

    /// <summary>Alle Intervalle in der Reihenfolge der Einstellungen.</summary>
    public static IReadOnlyList<IntervalKind> All { get; } = Enum.GetValues<IntervalKind>();

    /// <summary>
    /// Stammtöne und Halbtöne über dem Grundton. Die Stammtöne sorgen für die richtige Schreibweise: ♯4 von C ist F♯,
    /// ♭5 ist G♭, obwohl beide gleich klingen.
    /// </summary>
    public static (int Letters, int Semitones) Step(IntervalKind kind) => kind switch
    {
        IntervalKind.FlatSecond => (1, 1),
        IntervalKind.Second => (1, 2),
        IntervalKind.FlatThird => (2, 3),
        IntervalKind.Third => (2, 4),
        IntervalKind.Fourth => (3, 5),
        IntervalKind.SharpFourth => (3, 6),
        IntervalKind.FlatFifth => (4, 6),
        IntervalKind.Fifth => (4, 7),
        IntervalKind.SharpFifth => (4, 8),
        IntervalKind.FlatSixth => (5, 8),
        IntervalKind.Sixth => (5, 9),
        IntervalKind.FlatSeventh => (6, 10),
        IntervalKind.Seventh => (6, 11),
        IntervalKind.FlatNinth => (8, 13),
        IntervalKind.Ninth => (8, 14),
        IntervalKind.SharpNinth => (8, 15),
        IntervalKind.Eleventh => (10, 17),
        IntervalKind.SharpEleventh => (10, 18),
        IntervalKind.FlatThirteenth => (12, 20),
        _ => (12, 21),
    };

    /// <summary>Die Stufe als Akkordton, z. B. „♭7“ oder „♯11“.</summary>
    public static string Symbol(IntervalKind kind) => kind switch
    {
        IntervalKind.FlatSecond => "♭2",
        IntervalKind.Second => "2",
        IntervalKind.FlatThird => "♭3",
        IntervalKind.Third => "3",
        IntervalKind.Fourth => "4",
        IntervalKind.SharpFourth => "♯4",
        IntervalKind.FlatFifth => "♭5",
        IntervalKind.Fifth => "5",
        IntervalKind.SharpFifth => "♯5",
        IntervalKind.FlatSixth => "♭6",
        IntervalKind.Sixth => "6",
        IntervalKind.FlatSeventh => "♭7",
        IntervalKind.Seventh => "7",
        IntervalKind.FlatNinth => "♭9",
        IntervalKind.Ninth => "9",
        IntervalKind.SharpNinth => "♯9",
        IntervalKind.Eleventh => "11",
        IntervalKind.SharpEleventh => "♯11",
        IntervalKind.FlatThirteenth => "♭13",
        _ => "13",
    };

    /// <summary>
    /// Die Intervalle einer Stufe, jede schließt die vorigen ein: 1 Dreiklangstöne, 2 dazu die Töne der Vierklänge,
    /// 3 alle bis zur Oktave, 4 dazu 9, 11 und 13, 5 dazu die alterierten Optionen.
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
        2 => [IntervalKind.Sixth, IntervalKind.FlatSeventh, IntervalKind.Seventh],
        3 =>
        [
            IntervalKind.FlatSecond, IntervalKind.Second, IntervalKind.Fourth, IntervalKind.SharpFourth,
            IntervalKind.FlatFifth, IntervalKind.SharpFifth, IntervalKind.FlatSixth,
        ],
        4 => [IntervalKind.Ninth, IntervalKind.Eleventh, IntervalKind.Thirteenth],
        _ => [IntervalKind.FlatNinth, IntervalKind.SharpNinth, IntervalKind.SharpEleventh, IntervalKind.FlatThirteenth],
    };
}
