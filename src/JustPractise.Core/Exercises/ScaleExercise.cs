using JustPractise.Core.Instruments;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Eine Tonleiter im Rhythmus, so wie die Übung sie zeigt. Der gewählte Grundton ist der notierte, so wie das
/// Instrument ihn liest; die Stimmung sagt nur, wie er klingt.
/// </summary>
/// <param name="Root">der notierte Grundton als Tonklasse, 0 = C</param>
/// <param name="Transposition">Halbtöne, die der notierte Ton über dem klingenden liegt (E♭-Instrument: 9)</param>
/// <param name="WrittenRoot">der notierte Grundton mit Vorzeichen</param>
public sealed record ScaleExercise(
    int Root,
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
    /// <param name="rootGenerator">der Ton der offenen Karte des Grundton-Generators, falls eine offen liegt</param>
    public static ScaleExercise Next(
        ScaleExerciseSettings settings,
        int? rootGenerator,
        int transposition,
        bool flatSixth,
        ScaleExercise? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        IReadOnlyList<int> roots = settings.FixedRoot is { } fixedRoot ? [fixedRoot]
            : settings.UsesRootGenerator && rootGenerator is { } week ? [Mod(week)]
            : settings.EffectiveKeys;
        IReadOnlyList<ScaleKind> kinds = settings.FixedScale is { } fixedScale ? [fixedScale] : settings.EffectiveScales;

        var count = roots.Count * kinds.Count;
        var index = random.Next(count);
        if (previous is not null && count > 1 && roots[index / kinds.Count] == previous.Root && kinds[index % kinds.Count] == previous.Kind)
        {
            index = (index + 1 + random.Next(count - 1)) % count;
        }

        return Create(roots[index / kinds.Count], kinds[index % kinds.Count], settings, transposition, flatSixth, previous?.Rhythm, keep: false, random);
    }

    /// <summary>Eine bestimmte Tonart und Tonleiter in einem neuen Rhythmus, der zufällig auch derselbe wie vorher sein darf.</summary>
    public static ScaleExercise ForTask(ScaleTask task, ScaleExerciseSettings settings, int transposition, bool flatSixth, Random random, NoteRange? range = null, Clef clef = Clef.Treble)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        return Create(task.Root, task.Kind, settings, transposition, flatSixth, rhythm: null, keep: false, random, range, clef);
    }

    /// <summary>Ob die Tonleiter mit der eingestellten Bewegung über zwei Oktaven in den Tonumfang passt.</summary>
    public static bool FitsTwoOctaves(ScaleTask task, ScaleExerciseSettings settings, bool flatSixth, NoteRange? range)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return range is not { } holds
            || ScaleNotes.Fits(ScaleKinds.Root(task.Root, task.Kind, flatSixth), task.Kind, 2, settings.EffectiveMelodicMinorDown, settings.EffectiveMotion, holds);
    }

    /// <summary>
    /// Dieselbe Tonleiter neu geschrieben, z. B. mit Vorzeichen vor den Noten oder nach einer anderen Stimmung (dann
    /// ändert sich nur, wie sie klingt). Der
    /// Rhythmus bleibt, solange die Zahl der Töne gleich ist.
    /// </summary>
    public ScaleExercise Rewrite(ScaleExerciseSettings settings, int transposition, bool flatSixth, Random random, NoteRange? range = null, Clef clef = Clef.Treble) =>
        Create(Root, Kind, settings, transposition, flatSixth, Rhythm, keep: true, random, range, clef);

    private static ScaleExercise Create(
        int writtenRoot,
        ScaleKind kind,
        ScaleExerciseSettings settings,
        int transposition,
        bool flatSixth,
        IReadOnlyList<RhythmEvent>? rhythm,
        bool keep,
        Random random,
        NoteRange? range = null,
        Clef clef = Clef.Treble)
    {
        var written = Mod(writtenRoot);
        var root = ScaleKinds.Root(written, kind, flatSixth);

        // Was über zwei Oktaven nicht in den Tonumfang passt, kommt über eine.
        var octaves = settings.EffectiveOctaves > 1 && FitsTwoOctaves(new ScaleTask(written, kind), settings, flatSixth, range) ? 2 : 1;
        var notes = ScaleNotes.UpAndDown(root, kind, octaves, settings.EffectiveMelodicMinorDown, settings.EffectiveMotion, range, clef);
        var fits = rhythm is not null && rhythm.Count(item => !item.IsRest) == notes.Count;
        var events = keep && fits
            ? rhythm!
            : ScaleRhythm.Generate([notes.Count / 2, notes.Count / 2], [.. settings.EffectiveElements], settings.EffectiveLevel, fits ? rhythm : null, random);
        var fifths = settings.EffectiveAccidentalsAtNotes ? 0 : ScaleKinds.KeySignature(written, kind, flatSixth);
        return new ScaleExercise(written, kind, transposition, root, events, ScaleScore.Build(notes, events, fifths, notes.Count / 2));
    }

    private static int Mod(int value) => ((value % 12) + 12) % 12;
}
