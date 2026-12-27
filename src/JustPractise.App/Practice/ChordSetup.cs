using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Einstellungen der Akkordübung in zwei Schritten wie bei den Intervallen: erst der Grundton, dann die Akkorde (je
/// einer oder mehrere, jede Kombination ist eine Aufgabe). Dazu kommt, was vorgespielt wird und womit man antwortet.
/// </summary>
public sealed partial class ChordSetup : ObservableObject, IPracticeSetup
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private bool _applying;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public ChordSetup(ExerciseStore store, Translator translator, RootGeneratorViewModel rootGenerator)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _store = store;
        _translator = translator;
        _rootGenerator = rootGenerator;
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

    public int StepCount => 2;

    /// <summary>0: der Grundton, 1: die Akkorde.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRootStep))]
    public partial int StepIndex { get; set; }

    public bool IsRootStep => StepIndex == 0;

    public bool IsStepComplete => IsRootStep ? Roots.Selected.Count > 0 : IsComplete;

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

    /// <summary>Die Übung stellt Fragen; ein Notenbeispiel hat sie nicht.</summary>
    public ScaleScore? Example => null;

    [ObservableProperty]
    public partial string ExampleText { get; private set; } = "";

    /// <summary>Die Aufgaben eines Durchlaufs, jede einmal.</summary>
    public IReadOnlyList<string> Tasks => ChordTask.All(Roots.Selected, Chords.Selected);

    public int TaskCount => Roots.Selected.Count * Chords.Selected.Count;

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

        // Eine Aufgabe aus dieser Wahl mit ihrer Lösung; ohne Wahl eine, die jeder kennt.
        var example = ChordTask.Create(roots.Count > 0 ? roots[0] : 0, chords.Count > 0 ? chords[0] : ChordKind.Major, _rootGenerator.FlatSixth);
        ExampleText = _translator.Format("practice.chords.example", new Dictionary<string, object?>
        {
            ["chord"] = example.Symbol(_translator.NoteNaming),
            ["notes"] = string.Join(" ", example.Tones.Select((_, index) => example.ToneName(index, _translator.NoteNaming, _rootGenerator.FlatSixth))),
        });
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
