using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Die Akkordübung: woher der Grundton kommt, welche Akkorde gefragt werden und ob die Klaviertastatur zu sehen ist.
/// Eine leere Liste heißt Standard (die Akkorde der Stufe 2); die Namen stehen englisch in der Datei.
/// </summary>
public sealed record ChordExerciseSettings : IDataSection, ITaskSettings<ChordExerciseSettings, ChordKind>
{
    public static ChordExerciseSettings Default { get; } = new();

    /// <summary>Wie bei der Intervallübung, siehe <see cref="RootSelection"/>.</summary>
    public string? Root { get; init; }

    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>Die Akkorde wie <c>minorSeventh</c>; leer heißt die der Stufe 2.</summary>
    public IReadOnlyList<string> Chords { get; init; } = [];

    /// <summary>Die Klaviertastatur unter der Aufgabe; ohne Angabe aus.</summary>
    public bool? Keyboard { get; init; }

    /// <summary>
    /// Was in der neuen Oberfläche statt der Klaviertastatur unter der Aufgabe steht: <c>noteNames</c> oder
    /// <c>staff</c>; ohne Angabe gilt <see cref="Keyboard"/>.
    /// </summary>
    public string? Entry { get; init; }

    /// <summary>Den Grundton bei jeder neuen Aufgabe von selbst spielen; ohne Angabe nicht.</summary>
    public bool? PlayRoot { get; init; }

    /// <summary>Wie <see cref="IntervalExerciseSettings.Play"/>, nur ohne <c>target</c>; gelesen über <see cref="EffectiveSound"/>.</summary>
    public string? Play { get; init; }

    /// <summary>Der Durchlauf in der neuen Oberfläche, der läuft oder unterbrochen ist.</summary>
    public PracticeRun Run { get; init; } = PracticeRun.None;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public RootSelection Roots => new(Root, Keys);

    [JsonIgnore]
    public IReadOnlyList<ChordKind> EffectiveChords
    {
        get
        {
            var chosen = Chords
                .Select(name => Enum.TryParse<ChordKind>(name, ignoreCase: true, out var kind) && Enum.IsDefined(kind) ? kind : (ChordKind?)null)
                .OfType<ChordKind>()
                .ToHashSet();
            return chosen.Count == 0
                ? Exercises.Chords.ForLevel(Exercises.Chords.DefaultLevel)
                : [.. Exercises.Chords.All.Where(chosen.Contains)];
        }
    }

    /// <summary>Die Stufe, deren Akkorde gewählt sind; <c>null</c> bei einer eigenen Auswahl.</summary>
    [JsonIgnore]
    public int? Level => Exercises.Chords.LevelOf(EffectiveChords);

    IReadOnlyList<ChordKind> ITaskSettings<ChordExerciseSettings, ChordKind>.Kinds => EffectiveChords;

    [JsonIgnore]
    public bool ShowsKeyboard => EffectiveInput == ScreenInput.Keyboard;

    /// <summary>Was unter der Aufgabe steht.</summary>
    [JsonIgnore]
    public ScreenInput EffectiveInput => ScreenInputs.Read(Entry, Keyboard);

    [JsonIgnore]
    public bool PlaysRoot => PlayRoot ?? false;

    /// <summary>Was vorgespielt wird, auf Knopfdruck oder, wenn <see cref="PlaysRoot"/>, von selbst.</summary>
    [JsonIgnore]
    public TaskSound EffectiveSound => TaskSounds.Read(Play, PlayRoot) is var sound and not TaskSound.Target ? sound : TaskSound.InSequence;

    [JsonIgnore]
    public bool IsDefault =>
        Root is null && Keys.Count == 0 && Chords.Count == 0 && Keyboard is null && Entry is null && PlayRoot is null && Play is null
        && Run.IsDefault && Unknown is not { Count: > 0 };

    /// <summary>
    /// Wie die neue Oberfläche sie liest: Die eigenen Grundtöne sind immer eine Auswahl aus einem oder mehreren, wie bei
    /// <see cref="IntervalExerciseSettings.ForPractice"/>.
    /// </summary>
    public ChordExerciseSettings ForPractice() => Roots.FixedRoot is { } root
        ? WithRoots(roots => roots.WithKeys([root]).WithRandomRoot())
        : this with { Root = null };

    public ChordExerciseSettings WithRoots(Func<RootSelection, RootSelection> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var roots = change(Roots);
        return this with { Root = roots.Root, Keys = roots.Keys };
    }

    /// <summary>Die Akkorde; ohne einen bleibt die bisherige Wahl, die der Stufe 2 wird nicht gespeichert.</summary>
    public ChordExerciseSettings WithChords(IEnumerable<ChordKind> chords)
    {
        ArgumentNullException.ThrowIfNull(chords);
        var chosen = chords.ToHashSet();
        var ordered = Exercises.Chords.All.Where(chosen.Contains).ToList();
        if (ordered.Count == 0)
        {
            return this;
        }

        return this with
        {
            Chords = ordered.SequenceEqual(Exercises.Chords.ForLevel(Exercises.Chords.DefaultLevel))
                ? []
                : [.. ordered.Select(kind => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()))],
        };
    }

    ChordExerciseSettings ITaskSettings<ChordExerciseSettings, ChordKind>.WithKinds(IEnumerable<ChordKind> kinds) => WithChords(kinds);

    public ChordExerciseSettings WithLevel(int level) => WithChords(Exercises.Chords.ForLevel(level));

    public ChordExerciseSettings WithKeyboard(bool shown) => WithInput(shown ? ScreenInput.Keyboard : ScreenInput.None);

    public ChordExerciseSettings WithInput(ScreenInput input)
    {
        var (keyboard, entry) = ScreenInputs.Write(input);
        return this with { Keyboard = keyboard, Entry = entry };
    }

    public ChordExerciseSettings WithPlayRoot(bool play) => this with { PlayRoot = play ? true : null };

    public ChordExerciseSettings WithSound(TaskSound sound) => this with { Play = TaskSounds.Write(sound) };
}
