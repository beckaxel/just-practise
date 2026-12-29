using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Einstellungen der Akkordübung auf zwei Seiten wie bei den Intervallen: erst der Grundton, dann die Akkorde (je
/// einer oder mehrere, jede Kombination ist eine Aufgabe). Dazu kommt, was vorgespielt wird und womit man antwortet.
/// </summary>
public sealed partial class ChordSetup : ObservableObject, IPracticeSetup
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private bool _applying;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public ChordSetup(ExerciseStore store, Translator translator, RootGeneratorViewModel rootGenerator)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _store = store;
        _translator = translator;
        Roots = new RootChoice(translator, rootGenerator, OnChosen, Show);
        Chords = new ChordSelection(OnChosen);
        Input = new InputChoice(input => Change(settings => settings.WithInput(input)));
        Sound = new SoundChoice(
            [TaskSound.Root, TaskSound.InSequence, TaskSound.Together],
            "practice.chords.sound",
            (sound, automatic) => Change(settings => settings.WithSound(sound).WithPlayRoot(automatic)));
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Roots.Describe();
                Chords.Describe(translator);
                Input.Describe(translator);
                Sound.Describe(translator);
                Show();
            }
        };
        Chords.Describe(translator);
        Input.Describe(translator);
        Sound.Describe(translator);
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public ChordExerciseSettings Value => _store.Value.Chords.ForPractice();

    public IReadOnlyList<string> StepTitles => [_translator.Get("exercises.root"), _translator.Get("practice.chords.chords")];

    /// <summary>0: der Grundton, 1: die Akkorde.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRootStep))]
    public partial int StepIndex { get; set; }

    public bool IsRootStep => StepIndex == 0;

    public RootChoice Roots { get; }

    public ChordSelection Chords { get; }

    /// <summary>Womit man antwortet; umgeschaltet wird das in der Übung selbst.</summary>
    public InputChoice Input { get; }

    /// <summary>Was vorgespielt wird, und ob von selbst.</summary>
    public SoundChoice Sound { get; }

    [ObservableProperty]
    public partial bool IsComplete { get; private set; }

    [ObservableProperty]
    public partial string MissingText { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>Die Aufgaben eines Durchlaufs, jede einmal.</summary>
    public IReadOnlyList<string> Tasks => ChordTask.All(Roots.Selected, Chords.Selected);

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        _applying = true;
        Roots.Load(settings.Roots);
        Chords.Show(settings.EffectiveChords);
        Input.Load(settings.EffectiveInput);
        Sound.Load(settings.EffectiveSound, settings.PlaysRoot);
        _applying = false;
        Show();
    }

    public void Restore(IReadOnlyList<string> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ChordTask[] parsed = [.. tasks.Select(task => ChordTask.FromFile(task, flatSixth: false)).OfType<ChordTask>()];
        if (parsed.Length > 0)
        {
            Roots.Circle.Show([.. parsed.Select(task => task.Root.Pitch).Distinct()]);
            Chords.Show([.. parsed.Select(task => task.Kind).Distinct()]);
            OnChosen();
        }
    }

    /// <summary>Grundtöne oder Akkorde wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen()
    {
        var chords = Chords.Selected;
        Change(value => value.WithRoots(Roots.Store).WithChords(chords));
    }

    private void Change(Func<ChordExerciseSettings, ChordExerciseSettings> change)
    {
        if (_applying)
        {
            return;
        }

        _store.Update(all =>
        {
            var chords = change(all.Chords.ForPractice());
            return chords == all.Chords ? all : all with { Chords = chords };
        });
        Show();
    }

    private void Show()
    {
        var roots = Roots.Selected;
        var chords = Chords.Selected;
        IsComplete = roots.Count > 0 && chords.Count > 0;
        MissingText = roots.Count == 0 ? Roots.MissingText
            : chords.Count == 0 ? _translator.Get("practice.chords.noChord")
            : "";
        Summary = MakeSummary(chords);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string MakeSummary(IReadOnlyList<ChordKind> chords)
    {
        string[] parts =
        [
            Roots.Summary,
            chords.Count > NamesInSummary ? Count("practice.chords.chordCount", chords.Count)
                : string.Join(", ", chords.Select(kind => kind == ChordKind.Major ? _translator.Get("exercises.chords.major") : Core.Exercises.Chords.Symbol(kind))),
        ];
        return string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    private string Count(string key, int count) =>
        _translator.Format(key, new Dictionary<string, object?> { ["count"] = count });
}
