using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Einstellungen der Akkordübung: Grundtöne und Akkorde (je einer oder mehrere, jede Kombination ist eine Aufgabe),
/// dazu was unter der Aufgabe zum Antippen steht.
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
        Roots = new KeySelection(OnChosen);
        Chords = new ChordSelection(OnChosen);
        Input = new InputChoice(input => Change(settings => settings.WithInput(input)));
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Chords.Describe(translator);
                Show();
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        Chords.Describe(translator);
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public ChordExerciseSettings Value => _store.Value.Chords.ForPractice();

    public KeySelection Roots { get; }

    public ChordSelection Chords { get; }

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

    public int TaskCount => Roots.Selected.Count * Chords.Selected.Count;

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        _applying = true;
        Roots.Show(settings.Roots.EffectiveKeys);
        Chords.Show(settings.EffectiveChords);
        Input.Load(settings.EffectiveInput);
        _applying = false;
        Show();
    }

    /// <summary>Grundtöne oder Akkorde wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen()
    {
        var roots = Roots.Selected;
        var chords = Chords.Selected;
        Change(value => (roots.Count > 0 ? value.WithRoots(selection => selection.WithKeys(roots)) : value).WithChords(chords));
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
        Roots.Label(_rootGenerator.FlatSixth, _translator.NoteNaming);
        IsComplete = roots.Count > 0 && chords.Count > 0;
        MissingText = roots.Count == 0 ? _translator.Get("practice.intervals.noRoot")
            : chords.Count == 0 ? _translator.Get("practice.chords.noChord")
            : "";
        Summary = MakeSummary(roots, chords);

        // Eine Aufgabe aus dieser Wahl mit ihrer Lösung; ohne Wahl eine, die jeder kennt.
        var example = ChordTask.Create(roots.Count > 0 ? roots[0] : 0, chords.Count > 0 ? chords[0] : ChordKind.Major, _rootGenerator.FlatSixth);
        ExampleText = _translator.Format("practice.chords.example", new Dictionary<string, object?>
        {
            ["chord"] = example.Symbol(_translator.NoteNaming),
            ["notes"] = string.Join(" ", example.Tones.Select((_, index) => example.ToneName(index, _translator.NoteNaming, _rootGenerator.FlatSixth))),
        });
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string MakeSummary(IReadOnlyList<int> roots, IReadOnlyList<ChordKind> chords)
    {
        string[] parts =
        [
            roots.Count == KeyDeck.Circle.Count ? _translator.Get("practice.intervals.allRoots")
                : roots.Count > NamesInSummary ? Count("practice.intervals.rootCount", roots.Count)
                : string.Join(", ", roots.Select(root => KeyName.Display(root, _rootGenerator.FlatSixth, _translator.NoteNaming))),
            chords.Count > NamesInSummary ? Count("practice.chords.chordCount", chords.Count)
                : string.Join(", ", chords.Select(kind => kind == ChordKind.Major ? _translator.Get("exercises.chords.major") : Core.Exercises.Chords.Symbol(kind))),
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
