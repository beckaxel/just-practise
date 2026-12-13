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

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Scales.IsDefault && Intervals.IsDefault && Unknown is not { Count: > 0 };
}

/// <summary>Die Grundtöne zur Auswahl, wie Tonleiter- und Intervallübung sie speichern.</summary>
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
public sealed record IntervalExerciseSettings : IDataSection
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

    /// <summary>Den Grundton bei jeder neuen Aufgabe von selbst spielen; ohne Angabe nicht.</summary>
    public bool? PlayRoot { get; init; }

    /// <summary>Die Lage der Töne zum Anhören: <c>low</c> (C3 bis H3); ohne Angabe hoch (C4 bis H4).</summary>
    public string? Range { get; init; }

    /// <summary>Die Lautstärke von Grundton, Zielton und Klaviertastatur in dB; ohne Angabe 0.</summary>
    public double? VolumeDb { get; init; }

    /// <summary>Ob die Klaviertastatur beim Antippen klingt; ohne Angabe ja.</summary>
    public bool? KeyboardSound { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool UsesKeyOfTheWeek => Root == ScaleExerciseSettings.KeyOfTheWeekRoot;

    [JsonIgnore]
    public int? FixedRoot => UsesKeyOfTheWeek ? null : KeyName.FromFile(Root);

    [JsonIgnore]
    public IReadOnlyList<int> EffectiveKeys => RootKeys.Effective(Keys);

    [JsonIgnore]
    public IReadOnlyList<IntervalKind> EffectiveIntervals
    {
        get
        {
            var chosen = Intervals
                .Select(name => Enum.TryParse<IntervalKind>(name, ignoreCase: true, out var kind) && Enum.IsDefined(kind) ? kind : (IntervalKind?)null)
                .OfType<IntervalKind>()
                .ToHashSet();
            return chosen.Count == 0
                ? Exercises.Intervals.ForLevel(Exercises.Intervals.DefaultLevel)
                : [.. Exercises.Intervals.All.Where(chosen.Contains)];
        }
    }

    /// <summary>Die Stufe, deren Intervalle gewählt sind; <c>null</c> bei einer eigenen Auswahl.</summary>
    [JsonIgnore]
    public int? Level => Exercises.Intervals.LevelOf([.. EffectiveIntervals]);

    [JsonIgnore]
    public bool ShowsKeyboard => Keyboard ?? false;

    [JsonIgnore]
    public bool PlaysRoot => PlayRoot ?? false;

    [JsonIgnore]
    public bool IsLow => string.Equals(Range, LowRange, StringComparison.OrdinalIgnoreCase);

    public const double MinVolumeDb = -30;

    /// <summary>Die Töne haben bei 0 dB 0,4 Spitze; lauter als +6 dB würden sie übersteuern.</summary>
    public const double MaxVolumeDb = 6;

    [JsonIgnore]
    public double EffectiveVolumeDb => Math.Clamp(VolumeDb ?? 0, MinVolumeDb, MaxVolumeDb);

    [JsonIgnore]
    public bool KeyboardSounds => KeyboardSound ?? true;

    /// <summary>Der Wert von <see cref="Range"/> für die tiefe Lage.</summary>
    public const string LowRange = "low";

    /// <summary>
    /// Der klingende Grundton als MIDI-Zahl in der gewählten Lage: hoch zwischen C4 (60) und H4, tief zwischen C3 und
    /// H3. Ein E♭-Instrument liest „A“, es klingt ein C; <paramref name="transposition"/> ist dafür 9.
    /// </summary>
    public int SoundingRoot(int writtenRoot, int transposition) =>
        (IsLow ? 48 : 60) + ((((writtenRoot - transposition) % 12) + 12) % 12);

    /// <summary>
    /// Der klingende Ton einer Taste der Klaviertastatur als MIDI-Zahl; <paramref name="key"/> zählt die Halbtöne über
    /// ihrem untersten C. Sie ist beschriftet, wie das Instrument liest, und klingt deshalb transponiert wie Grundton
    /// und Zielton. Das unterste C liegt so, dass zwei Oktaven jeden Grundton in seiner Lage enthalten.
    /// </summary>
    public int SoundingKey(int key, int transposition) =>
        (IsLow ? 48 : 60) - (((transposition % 12) + 12) % 12) + key;

    [JsonIgnore]
    public bool IsDefault =>
        Root is null && Keys.Count == 0 && Intervals.Count == 0 && Keyboard is null && PlayRoot is null && Range is null
        && VolumeDb is null && KeyboardSound is null
        && Unknown is not { Count: > 0 };

    public IntervalExerciseSettings WithRandomRoot() => this with { Root = null };

    public IntervalExerciseSettings WithKeyOfTheWeekRoot() => this with { Root = ScaleExerciseSettings.KeyOfTheWeekRoot };

    public IntervalExerciseSettings WithFixedRoot(int root, bool flatSixth) => this with { Root = KeyName.ToFile(root, flatSixth) };

    public IntervalExerciseSettings WithKeys(IEnumerable<int> keys) => this with { Keys = RootKeys.Store(keys) };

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
                : [.. ordered.Select(kind => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()))],
        };
    }

    public IntervalExerciseSettings WithLevel(int level) => WithIntervals(Exercises.Intervals.ForLevel(level));

    public IntervalExerciseSettings WithKeyboard(bool shown) => this with { Keyboard = shown ? true : null };

    public IntervalExerciseSettings WithPlayRoot(bool play) => this with { PlayRoot = play ? true : null };

    public IntervalExerciseSettings WithLow(bool low) => this with { Range = low ? LowRange : null };

    /// <summary>Die Lautstärke, auf 0,1 dB gerundet; 0 dB wird nicht gespeichert.</summary>
    public IntervalExerciseSettings WithVolumeDb(double volumeDb)
    {
        var rounded = Math.Round(volumeDb, 1);
        return this with { VolumeDb = rounded == 0 ? null : rounded };
    }

    public IntervalExerciseSettings WithKeyboardSound(bool sounds) => this with { KeyboardSound = sounds ? null : false };
}

/// <summary>
/// Die Tonleiterübung: woher Grundton und Tonleiter kommen, Umfang, Stufe, Elemente und Vorzeichen. Eine leere Liste
/// heißt Standard; die Namen stehen englisch in der Datei, unbekannte (z. B. aus einer neueren Version) zählen nicht.
/// </summary>
public sealed record ScaleExerciseSettings : IDataSection
{
    /// <summary>Der Wert von <see cref="Root"/> für den Ton der Tonart der Woche.</summary>
    public const string KeyOfTheWeekRoot = "week";

    public static ScaleExerciseSettings Default { get; } = new();

    /// <summary>
    /// Der Grundton: ein fester wie <c>Eb</c>, <c>week</c> für den Ton der Tonart der Woche; <c>null</c> heißt zufällig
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

    /// <summary>Die Stufe von 1 (einfach) bis 5; ohne Angabe 2.</summary>
    public int? Level { get; init; }

    /// <summary>Die rhythmischen Elemente; leer heißt alle.</summary>
    public IReadOnlyList<string> Elements { get; init; } = [];

    /// <summary>Moll melodisch abwärts wie aufwärts (<c>asUp</c>, Jazz); ohne Angabe abwärts natürlich (klassisch).</summary>
    public string? MelodicMinorDown { get; init; }

    /// <summary>Vorzeichen vor den Noten statt als Vorzeichnung; ohne Angabe die Vorzeichnung.</summary>
    public bool? AccidentalsAtNotes { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool UsesKeyOfTheWeek => Root == KeyOfTheWeekRoot;

    /// <summary>Der feste Grundton als Tonklasse; <c>null</c>, wenn er zufällig ist oder von der Tonart der Woche kommt.</summary>
    [JsonIgnore]
    public int? FixedRoot => UsesKeyOfTheWeek ? null : KeyName.FromFile(Root);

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
    public bool EffectiveAccidentalsAtNotes => AccidentalsAtNotes ?? false;

    [JsonIgnore]
    public bool IsDefault =>
        Root is null && Keys.Count == 0 && Scale is null && Scales.Count == 0 && Octaves is null && Level is null
        && Elements.Count == 0 && MelodicMinorDown is null && AccidentalsAtNotes is null && Unknown is not { Count: > 0 };

    public static bool IsNoteValue(RhythmElement element) =>
        element is RhythmElement.Half or RhythmElement.Quarter or RhythmElement.Eighth;

    /// <summary>Grundton zufällig aus <see cref="Keys"/>.</summary>
    public ScaleExerciseSettings WithRandomRoot() => this with { Root = null };

    public ScaleExerciseSettings WithKeyOfTheWeekRoot() => this with { Root = KeyOfTheWeekRoot };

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
