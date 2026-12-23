using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Einstellungen der Intervallübung in zwei Schritten: erst der Grundton, aus dem Grundton-Generator oder selbst
/// gewählt, dann die Intervalle (je eines oder mehrere, jede Kombination ist eine Aufgabe) und ob der Grundton von selbst
/// klingt. Dazu kommt, was unter der Aufgabe zum Antippen steht.
/// </summary>
public sealed partial class IntervalSetup : ObservableObject, IPracticeSetup
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private bool _applying;

    /// <param name="rootGenerator">seine offene Karte ist der voreingestellte Grundton; er sagt auch, ob es F♯ oder G♭ heißt</param>
    public IntervalSetup(ExerciseStore store, Translator translator, RootGeneratorViewModel rootGenerator)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _store = store;
        _translator = translator;
        _rootGenerator = rootGenerator;
        Roots = new RootChoice(translator, rootGenerator, OnChosen, Show);
        Intervals = new IntervalSelection(OnChosen);
        Input = new InputChoice(input => Change(settings => settings.WithInput(input)));
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Roots.Describe();
                Intervals.Describe(translator);
                Show();
            }
        };
        Intervals.Describe(translator);
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public IntervalExerciseSettings Value => _store.Value.Intervals.ForPractice();

    public int StepCount => 2;

    /// <summary>0: der Grundton, 1: die Intervalle.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRootStep))]
    public partial int StepIndex { get; set; }

    public bool IsRootStep => StepIndex == 0;

    public bool IsStepComplete => IsRootStep ? Roots.Selected.Count > 0 : IsComplete;

    public RootChoice Roots { get; }

    public IntervalSelection Intervals { get; }

    /// <summary>Der Grundton klingt bei jeder neuen Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool PlaysRoot { get; set; }

    /// <summary>Was unter der Aufgabe zum Antippen steht; umgeschaltet wird das in der Übung selbst.</summary>
    public InputChoice Input { get; }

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
    public IReadOnlyList<string> Tasks => IntervalTask.All(Roots.Selected, Intervals.Selected);

    public int TaskCount => Roots.Selected.Count * Intervals.Selected.Count;

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        _applying = true;
        Roots.Load(settings.Roots, settings.OwnRoots ?? false);
        Intervals.Show(settings.EffectiveIntervals, settings.Expert ?? false);
        PlaysRoot = settings.PlaysRoot;
        Input.Load(settings.EffectiveInput);
        _applying = false;
        Show();
    }

    public void SetRunning(bool running) => Roots.SetRunning(running);

    /// <summary>Grundtöne oder Intervalle wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen()
    {
        var intervals = Intervals.Selected.Count > 0 ? Intervals.Stored : [];
        Change(value => value.WithRoots(Roots.Store).WithOwnRoots(!Roots.UsesRootGenerator).WithIntervals(intervals).WithExpert(Intervals.IsExpert));
    }

    partial void OnPlaysRootChanged(bool value) => Change(settings => settings.WithPlayRoot(value));

    private void Change(Func<IntervalExerciseSettings, IntervalExerciseSettings> change)
    {
        if (_applying)
        {
            return;
        }

        _store.Update(all =>
        {
            var intervals = change(all.Intervals.ForPractice());
            return intervals == all.Intervals ? all : all with { Intervals = intervals };
        });
        Show();
    }

    private void Show()
    {
        var roots = Roots.Selected;
        var intervals = Intervals.Selected;
        IsComplete = roots.Count > 0 && intervals.Count > 0;
        MissingText = roots.Count == 0 ? Roots.MissingText
            : intervals.Count == 0 ? _translator.Get("practice.intervals.noInterval")
            : "";
        Summary = MakeSummary(intervals);

        // Eine Aufgabe aus dieser Wahl mit ihrer Lösung; ohne Wahl eine, die jeder kennt.
        var example = IntervalTask.Create(
            roots.Count > 0 ? roots[0] : 0, intervals.Count > 0 ? intervals[0] : IntervalKind.Third, _rootGenerator.FlatSixth);
        ExampleText = _translator.Format("practice.intervals.example", new Dictionary<string, object?>
        {
            ["interval"] = Core.Exercises.Intervals.Symbol(example.Interval),
            ["root"] = example.Root.Name(_translator.NoteNaming),
            ["note"] = example.TargetName(_translator.NoteNaming, _rootGenerator.FlatSixth),
        });
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string MakeSummary(IReadOnlyList<IntervalKind> intervals)
    {
        string[] parts =
        [
            Roots.Summary,
            intervals.Count > NamesInSummary ? Count("practice.intervals.intervalCount", intervals.Count)
                : string.Join(", ", intervals.Select(Core.Exercises.Intervals.Symbol)),
        ];
        return string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    private string Count(string key, int count) =>
        _translator.Format(key, new Dictionary<string, object?> { ["count"] = count });
}
