namespace JustPractise.Core.Exercises;

/// <summary>Die Rhythmen, in denen man eine Tonleiter spielt.</summary>
public enum Rhythm
{
    Quarters,
    Eighths,
    SwingEighths,
    Triplets,
    Sixteenths,
    DottedEighthSixteenth,
    QuarterTwoEighths,
}

/// <summary>Wie man die Töne verbindet oder betont.</summary>
public enum Phrasing
{
    AllSlurred,
    AllTongued,
    TwoSlurredTwoTongued,
    TwoTonguedTwoSlurred,
    OneTonguedThreeSlurred,
    ThreeSlurredOneTongued,
    AccentEverySecond,
    AccentEveryThird,
    AccentEveryFourth,
}

/// <summary>In welcher Folge man durch die Tonleiter geht.</summary>
public enum ScalePattern
{
    UpDown,
    Thirds,
    GroupsOfFour,
}

/// <summary>Was zu Rhythmen und Phrasierungen gehört, und welche zusammenpassen.</summary>
public static class Rhythms
{
    public static IReadOnlyList<Rhythm> All { get; } = Enum.GetValues<Rhythm>();

    public static IReadOnlyList<Phrasing> AllPhrasings { get; } = Enum.GetValues<Phrasing>();

    public static IReadOnlyList<ScalePattern> AllPatterns { get; } = Enum.GetValues<ScalePattern>();

    /// <summary>Ohne eigene Wahl nur „auf und ab“.</summary>
    public static IReadOnlyList<ScalePattern> DefaultPatterns { get; } = [ScalePattern.UpDown];

    /// <summary>Die Notenwerte eines 4/4-Takts in Sechzehnteln; bei Triolen in Zwölfteln eines Viertels.</summary>
    public static IReadOnlyList<NoteValue> Bar(Rhythm rhythm) => rhythm switch
    {
        Rhythm.Quarters => Repeat(NoteValue.Quarter, 4),
        Rhythm.Eighths or Rhythm.SwingEighths => Repeat(NoteValue.Eighth, 8),
        Rhythm.Triplets => Repeat(NoteValue.TripletEighth, 12),
        Rhythm.Sixteenths => Repeat(NoteValue.Sixteenth, 16),
        Rhythm.DottedEighthSixteenth => [.. Enumerable.Range(0, 4).SelectMany(_ => new[] { NoteValue.DottedEighth, NoteValue.Sixteenth })],
        _ => [.. Enumerable.Range(0, 2).SelectMany(_ => new[] { NoteValue.Quarter, NoteValue.Eighth, NoteValue.Eighth })],
    };

    /// <summary>
    /// So viele Töne bilden eine Einheit des Rhythmus: eine Zählzeit bei Achteln, Triolen und Sechzehnteln, ein halber
    /// Takt bei Viertel mit zwei Achteln. Bögen und Akzente müssen sich daran ausrichten.
    /// </summary>
    public static int Unit(Rhythm rhythm) => rhythm switch
    {
        Rhythm.Quarters => 1,
        Rhythm.Triplets or Rhythm.QuarterTwoEighths => 3,
        Rhythm.Sixteenths => 4,
        _ => 2,
    };

    /// <summary>Nach so vielen Tönen wiederholt sich die Phrasierung; 1 heißt: jeder Ton gleich.</summary>
    public static int Period(Phrasing phrasing) => phrasing switch
    {
        Phrasing.AllSlurred or Phrasing.AllTongued => 1,
        Phrasing.AccentEverySecond => 2,
        Phrasing.AccentEveryThird => 3,
        _ => 4,
    };

    /// <summary>
    /// Passen Rhythmus und Phrasierung zusammen? Die Phrasierung muss im Takt aufgehen und sich an den Zählzeiten
    /// ausrichten: Bei Triolen gibt es z. B. keine Gruppen von zwei oder vier, bei Achteln keine Akzente auf jedem
    /// dritten Ton.
    /// </summary>
    public static bool Fit(Rhythm rhythm, Phrasing phrasing)
    {
        var period = Period(phrasing);
        var unit = Unit(rhythm);
        return Bar(rhythm).Count % period == 0 && (period % unit == 0 || unit % period == 0);
    }

    private static NoteValue[] Repeat(NoteValue value, int count) => [.. Enumerable.Repeat(value, count)];
}

/// <summary>Ein Notenwert in der Rhythmuszeile.</summary>
public enum NoteValue
{
    Quarter,
    Eighth,
    DottedEighth,
    Sixteenth,

    /// <summary>Eine Achtel in einer Triole: drei davon dauern ein Viertel.</summary>
    TripletEighth,
}
