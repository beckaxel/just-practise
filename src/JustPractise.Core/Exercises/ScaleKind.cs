namespace JustPractise.Core.Exercises;

/// <summary>Die Arten von Tonleitern in der Tonleiterübung.</summary>
public enum ScaleKind
{
    Major,
    NaturalMinor,
    HarmonicMinor,
    MelodicMinor,
    Dorian,
    Phrygian,
    Lydian,
    Mixolydian,
    Locrian,
    MajorPentatonic,
    MinorPentatonic,
    Blues,
}

/// <summary>Wie Moll melodisch abwärts geht: klassisch wie Moll natürlich oder wie aufwärts, wie im Jazz.</summary>
public enum MelodicMinorDown
{
    Natural,
    AsUp,
}

/// <summary>Was zu jeder Art von Tonleiter gehört, z. B. wie ihr Grundton geschrieben wird.</summary>
public static class ScaleKinds
{
    /// <summary>Alle Arten in der Reihenfolge der Einstellungen.</summary>
    public static IReadOnlyList<ScaleKind> All { get; } = Enum.GetValues<ScaleKind>();

    /// <summary>Ohne eigene Wahl: Dur und die drei Moll.</summary>
    public static IReadOnlyList<ScaleKind> Default { get; } =
        [ScaleKind.Major, ScaleKind.NaturalMinor, ScaleKind.HarmonicMinor, ScaleKind.MelodicMinor];

    /// <summary>Die Halbtonschritte einer Durtonleiter ab dem Grundton.</summary>
    private static readonly int[] MajorSteps = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>
    /// Der Grundton, richtig geschrieben: so, wie er in der zugehörigen Dur-Tonart mit den wenigsten Vorzeichen heißt.
    /// G♯-Moll gehört zu H-Dur (5 ♯) statt zu C♭-Dur (7 ♭), F-Lokrisch zu G♭-Dur statt E♯-Lokrisch zu F♯-Dur. Bei
    /// gleich vielen Vorzeichen gewinnt der Grundton ohne Vorzeichen, danach entscheidet die Wahl F♯ oder G♭.
    /// </summary>
    /// <param name="root">der Grundton als Tonklasse, 0 = C</param>
    /// <param name="flatSixth">bei Gleichstand die B-Tonart (G♭-Dur, E♭-Moll) statt der Kreuz-Tonart</param>
    public static SpelledNote Root(int root, ScaleKind kind, bool flatSixth) => Parent(root, kind, flatSixth).Root;

    /// <summary>
    /// Die Vorzeichnung der zugehörigen Dur-Tonart als Quinten: positiv Kreuze, negativ Be. D-Dorisch hat keine,
    /// A-Moll harmonisch auch keine (das G♯ steht vor der Note), C-Blues die drei Be von C-Moll.
    /// </summary>
    public static int KeySignature(int root, ScaleKind kind, bool flatSixth) => Parent(root, kind, flatSixth).Fifths;

    /// <summary>
    /// Die Stufen der Tonleiter vom Grundton bis vor die Oktave: wie viele Stammtöne und Halbtöne über dem Grundton.
    /// Abwärts gilt beim Blues ♭5 statt ♯4 und bei Moll melodisch je nach <paramref name="melodicDown"/> Moll natürlich.
    /// </summary>
    public static IReadOnlyList<(int Letters, int Semitones)> Degrees(
        ScaleKind kind,
        bool descending,
        MelodicMinorDown melodicDown = MelodicMinorDown.Natural) => kind switch
    {
        ScaleKind.Major => Seven(0, 2, 4, 5, 7, 9, 11),
        ScaleKind.NaturalMinor => Seven(0, 2, 3, 5, 7, 8, 10),
        ScaleKind.HarmonicMinor => Seven(0, 2, 3, 5, 7, 8, 11),
        ScaleKind.MelodicMinor => descending && melodicDown == MelodicMinorDown.Natural ? Seven(0, 2, 3, 5, 7, 8, 10) : Seven(0, 2, 3, 5, 7, 9, 11),
        ScaleKind.Dorian => Seven(0, 2, 3, 5, 7, 9, 10),
        ScaleKind.Phrygian => Seven(0, 1, 3, 5, 7, 8, 10),
        ScaleKind.Lydian => Seven(0, 2, 4, 6, 7, 9, 11),
        ScaleKind.Mixolydian => Seven(0, 2, 4, 5, 7, 9, 10),
        ScaleKind.Locrian => Seven(0, 1, 3, 5, 6, 8, 10),
        ScaleKind.MajorPentatonic => [(0, 0), (1, 2), (2, 4), (4, 7), (5, 9)],
        ScaleKind.MinorPentatonic => [(0, 0), (2, 3), (3, 5), (4, 7), (6, 10)],
        _ => descending
            ? [(0, 0), (2, 3), (3, 5), (4, 6), (4, 7), (6, 10)]
            : [(0, 0), (2, 3), (3, 5), (3, 6), (4, 7), (6, 10)],
    };

    private static (int Letters, int Semitones)[] Seven(params int[] semitones) =>
        [.. semitones.Select((semitone, letter) => (letter, semitone))];

    private static (SpelledNote Root, int Fifths) Parent(int root, ScaleKind kind, bool flatSixth)
    {
        var degree = ParentDegree(kind);
        (SpelledNote Root, int Fifths)? best = null;
        var bestScore = int.MaxValue;
        for (var fifths = -7; fifths <= 7; fifths++)
        {
            var tonicPitch = Mod(7 * fifths, 12);
            if (Mod(tonicPitch + MajorSteps[degree], 12) != Mod(root, 12))
            {
                continue;
            }

            var tonicLetter = Mod(4 * fifths, 7);
            var note = SpelledNote.On(tonicLetter + degree, root);
            var tie = flatSixth ? (fifths < 0 ? 0 : 1) : (fifths > 0 ? 0 : 1);
            var score = (Math.Abs(fifths) * 100) + (Math.Abs(note.Alter) * 10) + tie;
            if (score < bestScore)
            {
                best = (note, fifths);
                bestScore = score;
            }
        }

        return best ?? (SpelledNote.On(0, root), 0);
    }

    /// <summary>Die Stufe in der zugehörigen Dur-Tonleiter, auf der die Tonleiter beginnt (Dorisch auf der 2.).</summary>
    private static int ParentDegree(ScaleKind kind) => kind switch
    {
        ScaleKind.Dorian => 1,
        ScaleKind.Phrygian => 2,
        ScaleKind.Lydian => 3,
        ScaleKind.Mixolydian => 4,
        ScaleKind.NaturalMinor or ScaleKind.HarmonicMinor or ScaleKind.MelodicMinor
            or ScaleKind.MinorPentatonic or ScaleKind.Blues => 5,
        ScaleKind.Locrian => 6,
        _ => 0,
    };

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}
