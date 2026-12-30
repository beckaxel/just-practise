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

    /// <summary>Über alterierte Dominanten: C D♭ E♭ F♭ G♭ A♭ B♭, die siebte Stufe von Moll melodisch.</summary>
    Altered,

    /// <summary>Mixolydisch ♯11: C D E F♯ G A B♭.</summary>
    LydianDominant,

    /// <summary>Mixolydisch mit der großen Septime als Durchgang: C D E F G A B♭ H.</summary>
    BebopDominant,

    /// <summary>Phrygisch-Dominant (HM5): C D♭ E F G A♭ B♭, die fünfte Stufe von Moll harmonisch.</summary>
    PhrygianDominant,

    WholeTone,
    HalfWhole,
    WholeHalf,
    Chromatic,
}

/// <summary>Wie die Übung durch die Tonleiter geht, auf und ab.</summary>
public enum ScaleMotion
{
    /// <summary>Ton für Ton: C D E F …</summary>
    Steps,

    /// <summary>Jeder Ton zweimal: C C D D …</summary>
    Repeated,

    /// <summary>Jeder Ton viermal: C C C C D D D D …</summary>
    RepeatedFour,

    /// <summary>Immer der übernächste Ton und einer zurück: C E D F …</summary>
    Thirds,

    /// <summary>C F D G E A …</summary>
    Fourths,

    /// <summary>C D E F, D E F G, …</summary>
    GroupsOfFour,

    /// <summary>Auf jedem Ton ein Dreiklang aus der Tonleiter: C E G, D F A, …</summary>
    Triads,

    /// <summary>Auf jedem Ton ein Vierklang aus der Tonleiter: C E G H, D F A C, …</summary>
    SeventhChords,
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

    /// <summary>Dur und die drei Moll.</summary>
    public static IReadOnlyList<ScaleKind> MajorAndMinor => Default;

    public static IReadOnlyList<ScaleKind> PentatonicAndBlues { get; } =
        [ScaleKind.MajorPentatonic, ScaleKind.MinorPentatonic, ScaleKind.Blues];

    /// <summary>Die einfachen, mit denen man anfängt: Dur, Moll, Pentatonik und Blues.</summary>
    public static IReadOnlyList<ScaleKind> Simple { get; } = [.. MajorAndMinor, .. PentatonicAndBlues];

    /// <summary>Alle sieben Kirchentonleitern; Ionisch ist dasselbe wie Dur, Äolisch dasselbe wie Moll (natürlich).</summary>
    public static IReadOnlyList<ScaleKind> Modes { get; } =
    [
        ScaleKind.Major, ScaleKind.Dorian, ScaleKind.Phrygian, ScaleKind.Lydian, ScaleKind.Mixolydian, ScaleKind.NaturalMinor,
        ScaleKind.Locrian,
    ];

    public static IReadOnlyList<ScaleKind> JazzAndSymmetric { get; } =
    [
        ScaleKind.Altered, ScaleKind.LydianDominant, ScaleKind.BebopDominant, ScaleKind.PhrygianDominant,
        ScaleKind.WholeTone, ScaleKind.Chromatic, ScaleKind.HalfWhole, ScaleKind.WholeHalf,
    ];

    /// <summary>Ganzton-, verminderte und chromatische Tonleiter gehören zu keiner Dur-Tonart und haben keine Vorzeichnung.</summary>
    private static bool IsSymmetric(ScaleKind kind) =>
        kind is ScaleKind.WholeTone or ScaleKind.HalfWhole or ScaleKind.WholeHalf or ScaleKind.Chromatic;

    /// <summary>
    /// Doppelvorzeichen werden durch den einfacheren Ton ersetzt (G statt F♯♯). Wo die Stufe wichtig ist, z. B. der
    /// Leitton F♯♯ in G♯-Moll, bleiben sie.
    /// </summary>
    public static bool AvoidsDoubleAccidentals(ScaleKind kind) => kind == ScaleKind.Altered || IsSymmetric(kind);

    /// <summary>Die Halbtonschritte einer Durtonleiter ab dem Grundton.</summary>
    private static readonly int[] MajorSteps = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>
    /// Im Quintenzirkel steht die Tonleiter innen bei Moll: Sie hat die kleine Terz und nicht auch noch die große.
    /// </summary>
    public static bool IsMinor(ScaleKind kind)
    {
        var degrees = Degrees(kind, descending: false);
        return degrees.Any(degree => degree.Semitones == 3) && degrees.All(degree => degree.Semitones != 4);
    }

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
    public static int KeySignature(int root, ScaleKind kind, bool flatSixth) =>
        IsSymmetric(kind) ? 0 : Parent(root, kind, flatSixth).Fifths;

    /// <summary>
    /// Die Stufen der Tonleiter vom Grundton bis vor die Oktave: wie viele Stammtöne und Halbtöne über dem Grundton.
    /// Abwärts gilt beim Blues ♭5 statt ♯4, bei der Ganztonleiter ♭5 ♭6 statt ♯4 ♯5 und bei Moll melodisch je nach <paramref name="melodicDown"/> Moll natürlich.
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
        ScaleKind.Altered => Seven(0, 1, 3, 4, 6, 8, 10),
        ScaleKind.LydianDominant => Seven(0, 2, 4, 6, 7, 9, 10),
        ScaleKind.BebopDominant => [(0, 0), (1, 2), (2, 4), (3, 5), (4, 7), (5, 9), (6, 10), (6, 11)],
        ScaleKind.PhrygianDominant => Seven(0, 1, 4, 5, 7, 8, 10),
        ScaleKind.WholeTone => descending
            ? [(0, 0), (1, 2), (2, 4), (4, 6), (5, 8), (6, 10)]
            : [(0, 0), (1, 2), (2, 4), (3, 6), (4, 8), (6, 10)],
        ScaleKind.HalfWhole => [(0, 0), (1, 1), (2, 3), (2, 4), (3, 6), (4, 7), (5, 9), (6, 10)],
        ScaleKind.WholeHalf => [(0, 0), (1, 2), (2, 3), (3, 5), (4, 6), (5, 8), (5, 9), (6, 11)],

        // Wie sie geschrieben wird, hängt nicht von der Stufe ab, sondern vom Ton: aufwärts ♯, abwärts ♭ (siehe ScaleNotes).
        ScaleKind.Chromatic => [.. Enumerable.Range(0, 12).Select(semitone => (semitone * 7 / 12, semitone))],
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
        ScaleKind.Phrygian or ScaleKind.PhrygianDominant => 2,
        ScaleKind.Lydian => 3,
        ScaleKind.Mixolydian or ScaleKind.LydianDominant or ScaleKind.BebopDominant => 4,
        ScaleKind.NaturalMinor or ScaleKind.HarmonicMinor or ScaleKind.MelodicMinor
            or ScaleKind.MinorPentatonic or ScaleKind.Blues => 5,
        ScaleKind.Locrian or ScaleKind.Altered => 6,
        _ => 0,
    };

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}

/// <summary>Die Bewegungen, in Gruppen von leicht nach schwer.</summary>
public static class ScaleMotions
{
    /// <summary>Je öfter jeder Ton kommt, desto mehr Zeit bleibt für den nächsten: Das Leichteste steht vorn.</summary>
    public static IReadOnlyList<ScaleMotion> Stepwise { get; } = [ScaleMotion.RepeatedFour, ScaleMotion.Repeated, ScaleMotion.Steps];

    public static IReadOnlyList<ScaleMotion> Intervals { get; } = [ScaleMotion.Thirds, ScaleMotion.Fourths, ScaleMotion.GroupsOfFour];

    public static IReadOnlyList<ScaleMotion> Chords { get; } = [ScaleMotion.Triads, ScaleMotion.SeventhChords];
}
