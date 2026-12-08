namespace JustPractise.Core.Exercises;

/// <summary>
/// Eine Tonleiter im Rhythmus, so wie die Übung sie zeigt: klingender Grundton und Art, dazu Name und Noten in der
/// Stimmung des Instruments.
/// </summary>
/// <param name="SoundingRoot">der klingende Grundton als Tonklasse, 0 = C</param>
/// <param name="Transposition">Halbtöne, die der notierte Ton über dem klingenden liegt (E♭-Instrument: 9)</param>
/// <param name="WrittenRoot">der Grundton, wie das Instrument ihn liest</param>
public sealed record ScaleExercise(
    int SoundingRoot,
    ScaleKind Kind,
    int Transposition,
    SpelledNote WrittenRoot,
    IReadOnlyList<RhythmEvent> Rhythm,
    ScaleScore Score)
{
    /// <summary>
    /// Zieht, was zufällig ist, und erzeugt einen neuen Rhythmus. Grundton und Art sind nach Möglichkeit nicht beide
    /// dieselben wie vorher, der Rhythmus nie derselbe.
    /// </summary>
    /// <param name="keyOfTheWeek">der Ton der offenen Karte der Tonart der Woche, falls eine offen liegt</param>
    public static ScaleExercise Next(
        ScaleExerciseSettings settings,
        int? keyOfTheWeek,
        int transposition,
        bool flatSixth,
        ScaleExercise? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        IReadOnlyList<int> roots = settings.FixedRoot is { } fixedRoot ? [fixedRoot]
            : settings.UsesKeyOfTheWeek && keyOfTheWeek is { } week ? [Mod(week)]
            : settings.EffectiveKeys;
        IReadOnlyList<ScaleKind> kinds = settings.FixedScale is { } fixedScale ? [fixedScale] : settings.EffectiveScales;

        var count = roots.Count * kinds.Count;
        var index = random.Next(count);
        if (previous is not null && count > 1 && roots[index / kinds.Count] == previous.SoundingRoot && kinds[index % kinds.Count] == previous.Kind)
        {
            index = (index + 1 + random.Next(count - 1)) % count;
        }

        return Create(roots[index / kinds.Count], kinds[index % kinds.Count], settings, transposition, flatSixth, previous?.Rhythm, keep: false, random);
    }

    /// <summary>
    /// Dieselbe Tonleiter neu geschrieben, z. B. nach einer anderen Stimmung oder Vorzeichen vor den Noten. Der
    /// Rhythmus bleibt, solange die Zahl der Töne gleich ist.
    /// </summary>
    public ScaleExercise Rewrite(ScaleExerciseSettings settings, int transposition, bool flatSixth, Random random) =>
        Create(SoundingRoot, Kind, settings, transposition, flatSixth, Rhythm, keep: true, random);

    private static ScaleExercise Create(
        int soundingRoot,
        ScaleKind kind,
        ScaleExerciseSettings settings,
        int transposition,
        bool flatSixth,
        IReadOnlyList<RhythmEvent>? rhythm,
        bool keep,
        Random random)
    {
        var written = Mod(soundingRoot + transposition);
        var root = ScaleKinds.Root(written, kind, flatSixth);
        var notes = ScaleNotes.UpAndDown(root, kind, settings.EffectiveOctaves, settings.EffectiveMelodicMinorDown);
        var fits = rhythm is not null && rhythm.Count(item => !item.IsRest) == notes.Count;
        var events = keep && fits
            ? rhythm!
            : ScaleRhythm.Generate([notes.Count / 2, notes.Count / 2], [.. settings.EffectiveElements], settings.EffectiveLevel, fits ? rhythm : null, random);
        var fifths = settings.EffectiveAccidentalsAtNotes ? 0 : ScaleKinds.KeySignature(written, kind, flatSixth);
        return new ScaleExercise(Mod(soundingRoot), kind, transposition, root, events, ScaleScore.Build(notes, events, fifths));
    }

    private static int Mod(int value) => ((value % 12) + 12) % 12;
}
