namespace JustPractise.Core.Trainings;

/// <summary>Die Arten von Tonleitern im Tonleiter-Training.</summary>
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
    public static SpelledNote Root(int root, ScaleKind kind, bool flatSixth)
    {
        var degree = ParentDegree(kind);
        SpelledNote? best = null;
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
                best = note;
                bestScore = score;
            }
        }

        return best ?? SpelledNote.On(0, root);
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
