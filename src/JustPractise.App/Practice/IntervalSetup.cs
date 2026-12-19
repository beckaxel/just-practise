using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Einstellungen der Intervallübung: Grundtöne und Intervalle (je eines oder mehrere, jede Kombination ist eine
/// Aufgabe), dazu ob der Grundton von selbst klingt und die Klaviertastatur zu sehen ist.
/// </summary>
public sealed partial class IntervalSetup : ObservableObject, IPracticeSetup
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private bool _applying;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public IntervalSetup(ExerciseStore store, Translator translator, RootGeneratorViewModel rootGenerator)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _store = store;
        _translator = translator;
        _rootGenerator = rootGenerator;
        Roots = new KeySelection(OnChosen);

        Intervals = new IntervalSelection(OnChosen);
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Intervals.Describe(translator);
                Show();
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        Intervals.Describe(translator);
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public IntervalExerciseSettings Value => _store.Value.Intervals.ForPractice();

    public KeySelection Roots { get; }

    public IntervalSelection Intervals { get; }

    /// <summary>Der Grundton klingt bei jeder neuen Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool PlaysRoot { get; set; }

    /// <summary>Unter der Aufgabe steht eine Klaviertastatur zum Antippen; umgeschaltet wird das in der Übung selbst.</summary>
    [ObservableProperty]
    public partial bool ShowsKeyboard { get; set; }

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

    public int TaskCount => Roots.Selected.Count * Intervals.Selected.Count;

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        _applying = true;
        Roots.Show(settings.Roots.EffectiveKeys);
        Intervals.Show(settings.EffectiveIntervals);
        PlaysRoot = settings.PlaysRoot;
        ShowsKeyboard = settings.ShowsKeyboard;
        _applying = false;
        Show();
    }

    /// <summary>Grundtöne oder Intervalle wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen()
    {
        var roots = Roots.Selected;
        var intervals = Intervals.Selected;
        Change(value => (roots.Count > 0 ? value.WithRoots(selection => selection.WithKeys(roots)) : value).WithIntervals(intervals));
    }

    partial void OnPlaysRootChanged(bool value) => Change(settings => settings.WithPlayRoot(value));

    partial void OnShowsKeyboardChanged(bool value) => Change(settings => settings.WithKeyboard(value));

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
        Roots.Label(_rootGenerator.FlatSixth, _translator.NoteNaming);
        IsComplete = roots.Count > 0 && intervals.Count > 0;
        MissingText = roots.Count == 0 ? _translator.Get("practice.intervals.noRoot")
            : intervals.Count == 0 ? _translator.Get("practice.intervals.noInterval")
            : "";
        Summary = MakeSummary(roots, intervals);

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

    private string MakeSummary(IReadOnlyList<int> roots, IReadOnlyList<IntervalKind> intervals)
    {
        string[] parts =
        [
            roots.Count == KeyDeck.Circle.Count ? _translator.Get("practice.intervals.allRoots")
                : roots.Count > NamesInSummary ? Count("practice.intervals.rootCount", roots.Count)
                : string.Join(", ", roots.Select(root => KeyName.Display(root, _rootGenerator.FlatSixth, _translator.NoteNaming))),
            intervals.Count > NamesInSummary ? Count("practice.intervals.intervalCount", intervals.Count)
                : string.Join(", ", intervals.Select(Core.Exercises.Intervals.Symbol)),
        ];
        return string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    private string Count(string key, int count) =>
        _translator.Format(key, new Dictionary<string, object?> { ["count"] = count });

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Show();
        }
    }
}
