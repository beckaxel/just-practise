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
/// ein MIDI-Gerät oder die Klaviertastatur, oder man tippt ihn als Tonnamen oder Note an; dann zählt auch, wie er
/// geschrieben ist. Der erste Ton außer dem Grundton zählt; bei einem falschen steht die richtige Antwort daneben. Was
/// nicht gelöst ist, kommt später noch einmal dran.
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
    private SpelledNote? _written;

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
        Names = new NoteNamePad(AnswerName);
        Staff = new StaffPad(AnswerStaff);
        Names.Label(translator.NoteNaming);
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

    /// <summary>Die Tonnamen zum Antippen.</summary>
    public NoteNamePad Names { get; }

    /// <summary>Das Notensystem zum Eintragen.</summary>
    public StaffPad Staff { get; }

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
        _written = null;
        Staff.Clear();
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

    /// <summary>Ein Tonname: spielt ihn wie eine Taste und ist die Antwort, so wie er geschrieben ist.</summary>
    private void AnswerName(SpelledNote note)
    {
        Sound.PlayKey(note.Pitch);
        _ = AnswerWritten(note);
    }

    /// <summary>Eine Note im System: spielt sie in ihrer Lage und ist die Antwort, so wie sie geschrieben ist.</summary>
    private void AnswerStaff(WrittenNote note)
    {
        // Die Taste über dem untersten C der Klaviertastatur; das eingestrichene C (C4) ist dieses C.
        Sound.PlayKey(note.Midi - 60);
        if (_answer is null && _task is { } task && AnswerWritten(note.Spelled) is var answer)
        {
            Staff.Show(note, answer == IntervalAnswer.Root ? null : answer == IntervalAnswer.Correct, task.Target);
        }
    }

    /// <summary>Wie <see cref="Answer"/>, aber die Schreibweise zählt; gibt zurück, wie der Ton zur Aufgabe passt.</summary>
    private IntervalAnswer? AnswerWritten(SpelledNote note)
    {
        if (_answer is not null || _task is not { } task)
        {
            return null;
        }

        var answer = task.Check(note);
        if (answer != IntervalAnswer.Root)
        {
            _written = note;
            Answer(answer, note.Pitch);
        }

        return answer;
    }

    /// <summary>Der erste Ton außer dem Grundton ist die Antwort; danach zählt nichts mehr bis zur nächsten Aufgabe.</summary>
    private void Answer(int pitch)
    {
        if (_answer is null && _task is { } task && task.Check(pitch) is var answer && answer != IntervalAnswer.Root)
        {
            Answer(answer, pitch);
        }
    }

    private void Answer(IntervalAnswer answer, int pitch)
    {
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
            IntervalAnswer.Wrong => _translator.Format(
                _written is { } written && written.Pitch == task.Target.Pitch ? "practice.intervals.soundsAlike" : "exercises.intervals.wrong",
                new Dictionary<string, object?>
                {
                    ["played"] = _written is { } name ? name.Name(_translator.NoteNaming) : Input.PitchName(_played),
                    ["note"] = target,
                }),
            _ => "",
        };
        CorrectKey = _answer is null ? -1 : task.Target.Pitch;
        WrongKey = IsWrong ? _played : -1;
        Names.Label(_translator.NoteNaming);
        Names.Mark(_answer is null ? null : task.SimpleTarget(_rootGenerator.FlatSixth), IsWrong ? _written : null);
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
