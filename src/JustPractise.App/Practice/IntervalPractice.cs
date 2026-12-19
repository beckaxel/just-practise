using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Intervallübung: Sie nennt einen Grundton und ein Intervall aufwärts, man spielt den Zielton, über das Mikrofon,
/// ein MIDI-Gerät oder die Klaviertastatur. Der erste gespielte Ton außer dem Grundton zählt; bei einem falschen steht
/// die richtige Antwort daneben. Was nicht gelöst ist, kommt später noch einmal dran.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class IntervalPractice : ObservableObject, IPracticeExercise
{
    private readonly ExerciseStore _store;
    private readonly IntervalSetup _setup;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Random _random;
    private IntervalTask? _task;
    private IntervalAnswer? _answer;
    private int _played;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public IntervalPractice(
        ExerciseStore store,
        IntervalSetup setup,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        ExerciseInput input,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        _store = store;
        _setup = setup;
        _translator = translator;
        _rootGenerator = rootGenerator;
        Sound = sound;
        Input = input;
        _random = random ?? Random.Shared;
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Show();
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
    }

    public ExerciseKind Kind => ExerciseKind.Intervals;

    public IPracticeSetup Setup => _setup;

    public IntervalSetup Options => _setup;

    /// <summary>Die Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Die Aufgabe groß, z. B. „♭7 von C“.</summary>
    [ObservableProperty]
    public partial string TaskText { get; private set; } = "";

    /// <summary>Der Name des Intervalls, z. B. „kleine Septime“.</summary>
    [ObservableProperty]
    public partial string IntervalName { get; private set; } = "";

    /// <summary>Noch keine Antwort: Die Übung wartet auf einen Ton.</summary>
    [ObservableProperty]
    public partial bool IsWaiting { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsCorrect { get; private set; }

    [ObservableProperty]
    public partial bool IsWrong { get; private set; }

    /// <summary>Nach der Antwort, z. B. „Richtig: B♭“ oder „Gespielt A · richtig ist B♭“.</summary>
    [ObservableProperty]
    public partial string ResultText { get; private set; } = "";

    /// <summary>Die Taste des Zieltons nach der Antwort als Tonklasse; sonst −1.</summary>
    [ObservableProperty]
    public partial int CorrectKey { get; private set; } = -1;

    /// <summary>Die falsch gespielte Taste als Tonklasse; sonst −1.</summary>
    [ObservableProperty]
    public partial int WrongKey { get; private set; } = -1;

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭“: so hört das Mikrofon. Sonst leer.</summary>
    [ObservableProperty]
    public partial string TranspositionText { get; private set; } = "";

    public bool IsChecked => true;

    public bool IsSolved => IsCorrect;

    public event EventHandler? Answered;

    public PracticeRun Run => _store.Value.Intervals.Run;

    public bool CanResume => _setup.IsComplete && Run.CanResume(IntervalTask.All(_setup.Value));

    public void Begin() => Go(PracticeRun.Shuffle(IntervalTask.All(_setup.Value), _random));

    public void GoOn() => Go(Run);

    public bool MoveNext()
    {
        Go(Run.Next(IsSolved, _random));
        return Run.IsOpen;
    }

    /// <summary>Spielt den Grundton, klingend in der gewählten Lage.</summary>
    [RelayCommand]
    public void PlayRoot()
    {
        if (_task is { } task)
        {
            Sound.Play(task.Root.Pitch, 0);
        }
    }

    /// <summary>Spielt den Zielton im gefragten Abstand über dem Grundton, auch schon vor der Antwort.</summary>
    [RelayCommand]
    public void PlayTarget()
    {
        if (_task is { } task)
        {
            Sound.Play(task.Root.Pitch, Intervals.Step(task.Interval).Semitones);
        }
    }

    public void Tick() => Input.Read(Answer);

    public void OnTranspositionChanged() => Show();

    /// <summary>Merkt sich den Durchlauf und stellt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        _store.Update(all => all.Intervals.Run == run ? all : all with { Intervals = all.Intervals with { Run = run } });
        if (!run.IsOpen || IntervalTask.FromFile(run.Current, _rootGenerator.FlatSixth) is not { } task)
        {
            return;
        }

        _task = task;
        _answer = null;
        Input.Restart();
        Show();
        if (_setup.PlaysRoot)
        {
            PlayRoot();
        }
    }

    /// <summary>Eine Taste der Klaviertastatur, in Halbtönen über ihrem untersten C.</summary>
    [RelayCommand]
    private void PlayKey(int key)
    {
        Sound.PlayKey(key);
        Answer(key);
    }

    /// <summary>Der erste Ton außer dem Grundton ist die Antwort; danach zählt nichts mehr bis zur nächsten Aufgabe.</summary>
    private void Answer(int pitch)
    {
        if (_answer is not null || _task is not { } task || task.Check(pitch) is var answer && answer == IntervalAnswer.Root)
        {
            return;
        }

        _answer = answer;
        _played = ((pitch % 12) + 12) % 12;
        Show();
        Answered?.Invoke(this, EventArgs.Empty);
    }

    private void Show()
    {
        if (_task is not { } task)
        {
            return;
        }

        var target = task.TargetName(_translator.NoteNaming, _rootGenerator.FlatSixth);
        TaskText = _translator.Format("exercises.intervals.task", new Dictionary<string, object?>
        {
            ["interval"] = Intervals.Symbol(task.Interval),
            ["root"] = task.Root.Name(_translator.NoteNaming),
        });
        IntervalName = IntervalSelection.Name(task.Interval, _translator);
        TranspositionText = Input.TranspositionText;
        IsWaiting = _answer is null;
        IsCorrect = _answer == IntervalAnswer.Correct;
        IsWrong = _answer == IntervalAnswer.Wrong;
        ResultText = _answer switch
        {
            IntervalAnswer.Correct => _translator.Format("exercises.intervals.correct", new Dictionary<string, object?> { ["note"] = target }),
            IntervalAnswer.Wrong => _translator.Format("exercises.intervals.wrong", new Dictionary<string, object?>
            {
                ["played"] = Input.PitchName(_played),
                ["note"] = target,
            }),
            _ => "",
        };
        CorrectKey = _answer is null ? -1 : task.Target.Pitch;
        WrongKey = IsWrong ? _played : -1;
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth) && _task is { } task)
        {
            _task = IntervalTask.Create(task.Root.Pitch, task.Interval, _rootGenerator.FlatSixth);
            Show();
        }
    }
}
