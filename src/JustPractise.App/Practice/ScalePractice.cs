using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Tonleiterübung: Jede Kombination aus gewählter Tonart und Tonleiter kommt einmal dran, ausgeschrieben in einem
/// neuen zufälligen Rhythmus. Sie prüft nichts, das Tempo kommt vom Metronom.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class ScalePractice : ObservableObject, IPracticeExercise
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly ExerciseStore _store;
    private readonly ScaleSetup _setup;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly InstrumentScope _scope;
    private readonly Random _random;
    private ScaleExercise? _exercise;

    /// <param name="scope">die Tonleiter bleibt im Tonumfang des Instruments, wenn sie hineinpasst</param>
    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public ScalePractice(
        DataFileKeeper<AppSettings> settings,
        ExerciseStore store,
        ScaleSetup setup,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        InstrumentScope scope,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        ArgumentNullException.ThrowIfNull(scope);
        _settings = settings;
        _scope = scope;
        _store = store;
        _setup = setup;
        _translator = translator;
        _rootGenerator = rootGenerator;
        _random = random ?? Random.Shared;
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Show();
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        scope.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(InstrumentScope.Range))
            {
                Rewrite();
            }
        };
    }

    public ExerciseKind Kind => ExerciseKind.Scales;

    public IPracticeSetup Setup => _setup;

    /// <summary>Tonart und Tonleiter, wie das Instrument sie liest, z. B. „D Dorisch“.</summary>
    [ObservableProperty]
    public partial string TitleText { get; private set; } = "";

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭ · klingend F Dur“; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTranspositionText))]
    public partial string TranspositionText { get; private set; } = "";

    public bool HasTranspositionText => TranspositionText.Length > 0;

    /// <summary>Die Tonleiter im Rhythmus als Noten.</summary>
    [ObservableProperty]
    public partial ScaleScore? Score { get; private set; }

    public PracticeRun Run => _store.Value.Scales.Run;

    public bool CanResume => _setup.IsComplete && Run.CanResume(ScaleTask.All(_setup.Value));

    public void Begin() => Go(PracticeRun.Shuffle(ScaleTask.All(_setup.Value), _random));

    public void GoOn() => Go(Run);

    public bool MoveNext()
    {
        Go(Run.Next());
        return Run.IsOpen;
    }

    /// <summary>Merkt sich den Durchlauf und zeigt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        _store.Update(all => all.Scales.Run == run ? all : all with { Scales = all.Scales with { Run = run } });
        if (run.IsOpen && ScaleTask.FromFile(run.Current) is { } task)
        {
            _exercise = ScaleExercise.ForTask(task, _setup.Value, Transposition, _rootGenerator.FlatSixth, _random, _scope.Range);
            Show();
        }
    }

    public void OnTranspositionChanged() => Rewrite();

    private int Transposition => _settings.Value.Tuner.EffectiveTransposeSemitones;

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Rewrite();
        }
    }

    /// <summary>Dieselbe Tonleiter im selben Rhythmus, nur anders geschrieben.</summary>
    private void Rewrite()
    {
        _exercise = _exercise?.Rewrite(_setup.Value, Transposition, _rootGenerator.FlatSixth, _random, _scope.Range);
        Show();
    }

    private void Show()
    {
        if (_exercise is not { } exercise)
        {
            return;
        }

        var naming = _translator.NoteNaming;
        var kind = _translator.Get(ScaleSetup.ScalePrefix + JsonNamingPolicy.CamelCase.ConvertName(exercise.Kind.ToString()));
        TitleText = $"{exercise.WrittenRoot.Name(naming)} {kind}";
        TranspositionText = exercise.Transposition == 0 ? "" : _translator.Format("exercises.scales.transposed", new Dictionary<string, object?>
        {
            ["key"] = TuningName.Display(exercise.Transposition, naming),
            ["scale"] = $"{ScaleKinds.Root(exercise.Root - exercise.Transposition, exercise.Kind, _rootGenerator.FlatSixth).Name(naming)} {kind}",
        });
        Score = exercise.Score;
    }
}
