using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Keys;

namespace JustPractise.Core.Exercises;

/// <summary>Die Übungen in <c>settings.json</c>, jede in ihrem eigenen Abschnitt.</summary>
public sealed record ExerciseSettings : IDataSection
{
    public static ExerciseSettings Default { get; } = new();

    public ScaleExerciseSettings Scales { get; init; } = ScaleExerciseSettings.Default;

    public IntervalExerciseSettings Intervals { get; init; } = IntervalExerciseSettings.Default;

    public ChordExerciseSettings Chords { get; init; } = ChordExerciseSettings.Default;

    /// <summary>Die Töne zum Anhören, gemeinsam für Intervall- und Akkordübung; gelesen über <see cref="EffectiveTones"/>.</summary>
    public ToneSettings Tones { get; init; } = ToneSettings.Default;

    /// <summary>Der Schlüssel, in dem man Noten einträgt, <c>treble</c>, <c>bass</c>, <c>alto</c> oder <c>tenor</c>; ohne Angabe der übliche für das Instrument.</summary>
    public string? Clef { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault =>
        Scales.IsDefault && Intervals.IsDefault && Chords.IsDefault && Tones.IsDefault && Clef is null && Unknown is not { Count: > 0 };

    /// <summary>Die Töne zum Anhören; bis 0.1.0-rc.10 standen sie bei der Intervallübung, von dort gelten sie weiter.</summary>
    [JsonIgnore]
    public ToneSettings EffectiveTones => Tones.IsDefault ? Intervals.OldTones : Tones;

    /// <summary>Speichert die Töne am gemeinsamen Ort und räumt den alten auf.</summary>
    public ExerciseSettings WithTones(ToneSettings tones) => this with { Tones = tones, Intervals = Intervals.WithoutOldTones() };
}

/// <summary>Die Grundtöne zur Auswahl, wie die Übungen sie speichern.</summary>
internal static class RootKeys
{
    /// <summary>Die gespeicherten Namen als Tonklassen im Quintenzirkel; leer heißt alle zwölf.</summary>
    public static IReadOnlyList<int> Effective(IReadOnlyList<string> keys)
    {
        var chosen = keys.Select(KeyName.FromFile).OfType<int>().ToHashSet();
        return chosen.Count == 0 ? KeyDeck.Circle : [.. KeyDeck.Circle.Where(chosen.Contains)];
    }

    /// <summary>Zum Speichern; alle zwölf oder keiner ergibt eine leere Liste.</summary>
    public static IReadOnlyList<string> Store(IEnumerable<int> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var chosen = keys.Select(key => ((key % 12) + 12) % 12).ToHashSet();
        return chosen.Count is 0 or 12 ? [] : [.. KeyDeck.Circle.Where(chosen.Contains).Select(key => KeyName.ToFile(key, flatSixth: false))];
    }
}

/// <summary>
/// Die Intervallübung: woher der Grundton kommt, welche Intervalle gefragt werden und ob die Klaviertastatur zu sehen
/// ist. Eine leere Liste heißt Standard (die Intervalle der Stufe 2); die Namen stehen englisch in der Datei.
/// </summary>
public sealed record IntervalExerciseSettings : IDataSection, ITaskSettings<IntervalExerciseSettings, IntervalKind>
{
    public static IntervalExerciseSettings Default { get; } = new();

    /// <summary>Wie bei der Tonleiterübung: fester Grundton wie <c>Eb</c>, <c>week</c> oder <c>null</c> für zufällig.</summary>
    public string? Root { get; init; }

    /// <summary>Die Grundtöne zur Auswahl wie <c>Eb</c>; leer heißt alle zwölf.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>Die Intervalle wie <c>flatSeventh</c>; leer heißt die der Stufe 2.</summary>
    public IReadOnlyList<string> Intervals { get; init; } = [];

    /// <summary>Die Klaviertastatur unter der Aufgabe; ohne Angabe aus.</summary>
    public bool? Keyboard { get; init; }

    /// <summary>
    /// Was in der neuen Oberfläche statt der Klaviertastatur unter der Aufgabe steht: <c>noteNames</c> oder
    /// <c>staff</c>; ohne Angabe gilt <see cref="Keyboard"/>.
    /// </summary>
    public string? Entry { get; init; }

    /// <summary>Den Grundton bei jeder neuen Aufgabe von selbst spielen; ohne Angabe nicht.</summary>
    public bool? PlayRoot { get; init; }

    /// <summary>
    /// Was in der neuen Oberfläche vorgespielt wird: <c>root</c>, <c>target</c>, <c>inSequence</c> oder
    /// <c>together</c>; gelesen über <see cref="EffectiveSound"/>. Ob es von selbst klingt, sagt <see cref="PlayRoot"/>.
    /// </summary>
    public string? Play { get; init; }

    /// <summary>Der Durchlauf in der neuen Oberfläche, der läuft oder unterbrochen ist.</summary>
    public PracticeRun Run { get; init; } = PracticeRun.None;

    /// <summary>Bis 0.1.0-rc.10 hier, jetzt in <see cref="ToneSettings"/>; nur noch gelesen.</summary>
    public string? Range { get; init; }

    /// <inheritdoc cref="Range"/>
    public double? VolumeDb { get; init; }

    /// <inheritdoc cref="Range"/>
    public bool? KeyboardSound { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public RootSelection Roots => new(Root, Keys);

    [JsonIgnore]
    public IReadOnlyList<IntervalKind> EffectiveIntervals
    {
        get
        {
            var chosen = Exercises.Intervals.FromFile(Intervals);
            return chosen.Count == 0 ? Exercises.Intervals.ForLevel(Exercises.Intervals.DefaultLevel) : chosen;
        }
    }

    /// <summary>Die Stufe, deren Intervalle gewählt sind; <c>null</c> bei einer eigenen Auswahl.</summary>
    [JsonIgnore]
    public int? Level => Exercises.Intervals.LevelOf([.. EffectiveIntervals]);

    IReadOnlyList<IntervalKind> ITaskSettings<IntervalExerciseSettings, IntervalKind>.Kinds => EffectiveIntervals;

    [JsonIgnore]
    public bool ShowsKeyboard => EffectiveInput == ScreenInput.Keyboard;

    /// <summary>Was unter der Aufgabe steht; ein unbekannter Wert (z. B. aus einer neueren Version) zählt als nichts.</summary>
    [JsonIgnore]
    public ScreenInput EffectiveInput => ScreenInputs.Read(Entry, Keyboard);

    [JsonIgnore]
    public bool PlaysRoot => PlayRoot ?? false;

    /// <summary>Was vorgespielt wird, auf Knopfdruck oder, wenn <see cref="PlaysRoot"/>, von selbst.</summary>
    [JsonIgnore]
    public TaskSound EffectiveSound => TaskSounds.Read(Play, PlayRoot);

    [JsonIgnore]
    internal ToneSettings OldTones => new() { Range = Range, VolumeDb = VolumeDb, KeyboardSound = KeyboardSound };

    [JsonIgnore]
    public bool IsDefault =>
        Root is null && Keys.Count == 0 && Intervals.Count == 0 && Keyboard is null && Entry is null && PlayRoot is null && Play is null && Range is null
        && VolumeDb is null && KeyboardSound is null
        && Run.IsDefault && Unknown is not { Count: > 0 };

    /// <summary>
    /// Wie die neue Oberfläche sie liest: Die eigenen Grundtöne sind immer eine Auswahl aus einem oder mehreren, ein
    /// fester ist der einzige darin; den Ton aus dem Grundton-Generator gibt es nicht mehr.
    /// </summary>
    public IntervalExerciseSettings ForPractice() => Roots.FixedRoot is { } root
        ? WithRoots(roots => roots.WithKeys([root]).WithRandomRoot())
        : this with { Root = null };

    internal IntervalExerciseSettings WithoutOldTones() => this with { Range = null, VolumeDb = null, KeyboardSound = null };

    public IntervalExerciseSettings WithRoots(Func<RootSelection, RootSelection> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var roots = change(Roots);
        return this with { Root = roots.Root, Keys = roots.Keys };
    }

    /// <summary>Die Intervalle; ohne eines bleibt die bisherige Wahl, die der Stufe 2 wird nicht gespeichert.</summary>
    public IntervalExerciseSettings WithIntervals(IEnumerable<IntervalKind> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);
        var chosen = intervals.ToHashSet();
        var ordered = Exercises.Intervals.All.Where(chosen.Contains).ToList();
        if (ordered.Count == 0)
        {
            return this;
        }

        return this with
        {
            Intervals = ordered.SequenceEqual(Exercises.Intervals.ForLevel(Exercises.Intervals.DefaultLevel))
                ? []
                : Exercises.Intervals.ToFile(ordered),
        };
    }

    IntervalExerciseSettings ITaskSettings<IntervalExerciseSettings, IntervalKind>.WithKinds(IEnumerable<IntervalKind> kinds) => WithIntervals(kinds);

    public IntervalExerciseSettings WithLevel(int level) => WithIntervals(Exercises.Intervals.ForLevel(level));

    public IntervalExerciseSettings WithKeyboard(bool shown) => WithInput(shown ? ScreenInput.Keyboard : ScreenInput.None);

    public IntervalExerciseSettings WithInput(ScreenInput input)
    {
        var (keyboard, entry) = ScreenInputs.Write(input);
        return this with { Keyboard = keyboard, Entry = entry };
    }

    public IntervalExerciseSettings WithPlayRoot(bool play) => this with { PlayRoot = play ? true : null };

    public IntervalExerciseSettings WithSound(TaskSound sound) => this with { Play = TaskSounds.Write(sound) };
}

/// <summary>
/// Die Tonleiterübung: woher Grundton und Tonleiter kommen, Umfang, Stufe, Elemente und Vorzeichen. Eine leere Liste
/// heißt Standard; die Namen stehen englisch in der Datei, unbekannte (z. B. aus einer neueren Version) zählen nicht.
/// </summary>
public sealed record ScaleExerciseSettings : IDataSection
{
    /// <summary>Der Wert von <see cref="Root"/> für den Ton aus dem Grundton-Generator.</summary>
    public const string RootGeneratorRoot = "week";

    public static ScaleExerciseSettings Default { get; } = new();

    /// <summary>
    /// Der Grundton: ein fester wie <c>Eb</c>, <c>week</c> für den Ton aus dem Grundton-Generator; <c>null</c> heißt zufällig
    /// aus <see cref="Keys"/>.
    /// </summary>
    public string? Root { get; init; }

    /// <summary>Die Grundtöne zur Auswahl wie <c>Eb</c>; leer heißt alle zwölf.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>Eine feste Tonleiter wie <c>dorian</c>; <c>null</c> heißt zufällig aus <see cref="Scales"/>.</summary>
    public string? Scale { get; init; }

    /// <summary>Die Arten von Tonleitern; leer heißt Dur und die drei Moll.</summary>
    public IReadOnlyList<string> Scales { get; init; } = [];

    /// <summary>Eine oder zwei Oktaven; ohne Angabe eine.</summary>
    public int? Octaves { get; init; }

    /// <summary>Wie es durch die Tonleiter geht: ein Name aus <see cref="ScaleMotion"/> wie <c>thirds</c>; ohne Angabe Ton für Ton.</summary>
    public string? Motion { get; init; }

    /// <summary>Die Stufe von 1 (einfach) bis 5; ohne Angabe 2.</summary>
    public int? Level { get; init; }

    /// <summary>Die rhythmischen Elemente; leer heißt alle.</summary>
    public IReadOnlyList<string> Elements { get; init; } = [];

    /// <summary>Moll melodisch abwärts wie aufwärts (<c>asUp</c>, Jazz); ohne Angabe abwärts natürlich (klassisch).</summary>
    public string? MelodicMinorDown { get; init; }

    /// <summary>Vorzeichen vor den Noten statt als Vorzeichnung; ohne Angabe die Vorzeichnung.</summary>
    public bool? AccidentalsAtNotes { get; init; }

    /// <summary>In der neuen Oberfläche: alle Tonleitern zur Wahl; ohne Angabe nur die einfachen.</summary>
    public bool? Expert { get; init; }

    /// <summary>Der unterbrochene Durchlauf der neuen Oberfläche; ohne Angabe keiner.</summary>
    public PracticeRun Run { get; init; } = PracticeRun.None;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public RootSelection Roots => new(Root, Keys);

    [JsonIgnore]
    public bool UsesRootGenerator => Root == RootGeneratorRoot;

    /// <summary>Der feste Grundton als Tonklasse; <c>null</c>, wenn er zufällig ist oder vom Grundton-Generator kommt.</summary>
    [JsonIgnore]
    public int? FixedRoot => UsesRootGenerator ? null : KeyName.FromFile(Root);

    [JsonIgnore]
    public IReadOnlyList<int> EffectiveKeys => RootKeys.Effective(Keys);

    /// <summary>Die feste Tonleiter; <c>null</c>, wenn sie zufällig ist.</summary>
    [JsonIgnore]
    public ScaleKind? FixedScale =>
        Enum.TryParse<ScaleKind>(Scale, ignoreCase: true, out var kind) && Enum.IsDefined(kind) ? kind : null;

    [JsonIgnore]
    public IReadOnlyList<ScaleKind> EffectiveScales => Parse(Scales, ScaleKinds.All, ScaleKinds.Default);

    [JsonIgnore]
    public int EffectiveOctaves => Math.Clamp(Octaves ?? 1, 1, 2);

    [JsonIgnore]
    public int EffectiveLevel => Math.Clamp(Level ?? ScaleRhythm.DefaultLevel, ScaleRhythm.MinLevel, ScaleRhythm.MaxLevel);

    /// <summary>Die gewählten Elemente; ohne einen Notenwert darunter alle.</summary>
    [JsonIgnore]
    public IReadOnlyList<RhythmElement> EffectiveElements
    {
        get
        {
            var elements = Parse(Elements, ScaleRhythm.AllElements, ScaleRhythm.AllElements);
            return elements.Any(IsNoteValue) ? elements : [.. ScaleRhythm.AllElements];
        }
    }

    [JsonIgnore]
    public MelodicMinorDown EffectiveMelodicMinorDown =>
        Enum.TryParse<MelodicMinorDown>(MelodicMinorDown, ignoreCase: true, out var down) && Enum.IsDefined(down) ? down : Exercises.MelodicMinorDown.Natural;

    [JsonIgnore]
    public ScaleMotion EffectiveMotion =>
        Enum.TryParse<ScaleMotion>(Motion, ignoreCase: true, out var motion) && Enum.IsDefined(motion) ? motion : ScaleMotion.Steps;

    [JsonIgnore]
    public bool EffectiveAccidentalsAtNotes => AccidentalsAtNotes ?? false;

    [JsonIgnore]
    public bool IsDefault =>
        Root is null && Keys.Count == 0 && Scale is null && Scales.Count == 0 && Octaves is null && Motion is null && Level is null
        && Elements.Count == 0 && MelodicMinorDown is null && AccidentalsAtNotes is null && Expert is null
        && Run.IsDefault && Unknown is not { Count: > 0 };

    public static bool IsNoteValue(RhythmElement element) =>
        element is RhythmElement.Half or RhythmElement.Quarter or RhythmElement.Eighth;

    /// <summary>
    /// Wie die neue Oberfläche sie liest: Grundtöne und Tonleitern sind immer eine Auswahl aus einer oder mehreren. Was
    /// vorher fest eingestellt war, ist die einzige in der Auswahl; den Ton aus dem Grundton-Generator, einzelne
    /// rhythmische Elemente und Vorzeichen vor den Noten statt einer Vorzeichnung gibt es nicht mehr.
    /// </summary>
    public ScaleExerciseSettings ForPractice()
    {
        var settings = this with { Root = null, Scale = null, Elements = [], AccidentalsAtNotes = null };
        settings = FixedRoot is { } root ? settings.WithKeys([root]) : settings;
        return FixedScale is { } scale ? settings.WithScales([scale]) : settings;
    }

    /// <summary>Grundton zufällig aus <see cref="Keys"/>.</summary>
    public ScaleExerciseSettings WithRandomRoot() => this with { Root = null };

    public ScaleExerciseSettings WithRootGeneratorRoot() => this with { Root = RootGeneratorRoot };

    public ScaleExerciseSettings WithFixedRoot(int root, bool flatSixth) => this with { Root = KeyName.ToFile(root, flatSixth) };

    /// <summary>Die Grundtöne; alle zwölf oder keiner wird nicht gespeichert.</summary>
    public ScaleExerciseSettings WithKeys(IEnumerable<int> keys) => this with { Keys = RootKeys.Store(keys) };

    /// <summary>Eine feste Tonleiter, oder <c>null</c> für zufällig aus <see cref="Scales"/>.</summary>
    public ScaleExerciseSettings WithFixedScale(ScaleKind? kind) =>
        this with { Scale = kind is { } value ? JsonNamingPolicy.CamelCase.ConvertName(value.ToString()) : null };

    public ScaleExerciseSettings WithScales(IEnumerable<ScaleKind> scales) =>
        this with { Scales = Store(scales, ScaleKinds.All, ScaleKinds.Default) };

    public ScaleExerciseSettings WithOctaves(int octaves) =>
        this with { Octaves = Math.Clamp(octaves, 1, 2) == 1 ? null : 2 };

    public ScaleExerciseSettings WithMotion(ScaleMotion motion) =>
        this with { Motion = motion == ScaleMotion.Steps ? null : JsonNamingPolicy.CamelCase.ConvertName(motion.ToString()) };

    public ScaleExerciseSettings WithLevel(int level)
    {
        var clamped = Math.Clamp(level, ScaleRhythm.MinLevel, ScaleRhythm.MaxLevel);
        return this with { Level = clamped == ScaleRhythm.DefaultLevel ? null : clamped };
    }

    /// <summary>Die Elemente; ohne einen Notenwert darunter bleibt die bisherige Wahl.</summary>
    public ScaleExerciseSettings WithElements(IEnumerable<RhythmElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        var chosen = elements.ToList();
        return chosen.Any(IsNoteValue) ? this with { Elements = Store(chosen, ScaleRhythm.AllElements, ScaleRhythm.AllElements) } : this;
    }

    public ScaleExerciseSettings WithMelodicMinorDown(MelodicMinorDown down) =>
        this with { MelodicMinorDown = down == Exercises.MelodicMinorDown.Natural ? null : JsonNamingPolicy.CamelCase.ConvertName(down.ToString()) };

    public ScaleExerciseSettings WithRoots(Func<RootSelection, RootSelection> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var roots = change(Roots);
        return this with { Root = roots.Root, Keys = roots.Keys };
    }

    public ScaleExerciseSettings WithExpert(bool expert) => this with { Expert = expert ? true : null };

    public ScaleExerciseSettings WithAccidentalsAtNotes(bool atNotes) => this with { AccidentalsAtNotes = atNotes ? true : null };

    private static List<T> Parse<T>(IReadOnlyList<string> names, IReadOnlyList<T> all, IReadOnlyList<T> fallback)
        where T : struct, Enum
    {
        var chosen = names
            .Select(name => Enum.TryParse<T>(name, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value : (T?)null)
            .OfType<T>()
            .ToHashSet();
        return chosen.Count == 0 ? [.. fallback] : [.. all.Where(chosen.Contains)];
    }

    /// <summary>In der Reihenfolge von <paramref name="all"/>; der Standard und eine leere Wahl werden nicht gespeichert.</summary>
    private static List<string> Store<T>(IEnumerable<T> values, IReadOnlyList<T> all, IReadOnlyList<T> fallback)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(values);
        var chosen = values.ToHashSet();
        var ordered = all.Where(chosen.Contains).ToList();
        return ordered.Count == 0 || ordered.SequenceEqual(fallback)
            ? []
            : [.. ordered.Select(value => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()))];
    }
}
