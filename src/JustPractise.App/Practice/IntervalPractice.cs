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
/// geschrieben ist. Der erste Ton zählt, auch der Grundton; bei einem falschen steht die richtige Antwort daneben. Was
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
    private readonly List<Entry> _entries = [];
    private int _shown;

    /// <summary>
    /// Eine Aufgabe und, sobald es sie gibt, ihre Antwort. Mikrofon, MIDI und Klaviatur geben nur <paramref name="Key"/>
    /// an, ein Tonname nur <paramref name="Name"/>, eine Note beides.
    /// </summary>
    /// <param name="Key">der Ton in Halbtönen über dem untersten C der Klaviertastatur</param>
    /// <param name="Name">wie der Ton geschrieben wurde</param>
    private sealed record Entry(IntervalTask Task, IntervalAnswer? Answer = null, int? Key = null, SpelledNote? Name = null);

    /// <summary>Die Aufgabe, die zu sehen ist; beim Nachsehen eine frühere.</summary>
    private Entry? Shown => _entries.Count > 0 ? _entries[_shown] : null;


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
        Pads = new AnswerPads(setup.Input, sound, input, AnswerKey, note => AnswerWritten(note, null), note => AnswerWritten(note.Spelled, note.Midi - 60), KeyOf);
        Pads.Names.Label(translator.NoteNaming);
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Show();
            }
        };
        setup.Input.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(InputChoice.Value))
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

    /// <summary>Klaviertastatur, Tonnamen und Notensystem zum Antippen.</summary>
    public AnswerPads Pads { get; }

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

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭“: so hört das Mikrofon. Sonst leer.</summary>
    [ObservableProperty]
    public partial string TranspositionText { get; private set; } = "";

    public bool IsChecked => true;

    /// <summary>Was zu tun ist, passend zur Eingabe, z. B. „Wähle den Ton.“.</summary>
    [ObservableProperty]
    public partial string PromptText { get; private set; } = "";

    public bool UsesMicrophone => _setup.Input.UsesMicrophone;

    public bool IsSolved => _entries is [.., { Answer: IntervalAnswer.Correct }];

    public bool IsAnswered => _entries is [.., { Answer: not null }];

    public bool IsSkipped => !IsAnswered;

    public bool IsSounding => Sound.IsSounding;

    public bool CanLookBack => _shown > 0;

    public bool IsLookingBack => _shown < _entries.Count - 1;

    public event EventHandler? Answered;

    public PracticeRun Run => _store.Value.Intervals.Run;

    public bool CanResume => _setup.IsComplete && Run.CanResume(_setup.Tasks);

    public void Begin()
    {
        _entries.Clear();
        Go(PracticeRun.Shuffle(_setup.Tasks, _random));
    }

    public void GoOn()
    {
        _entries.Clear();
        Go(Run);
    }

    public void LookBack() => Look(_shown - 1);

    public void LookForward() => Look(_shown + 1);

    private void Look(int index)
    {
        if (index >= 0 && index < _entries.Count)
        {
            Sound.CancelFollowing();
            _shown = index;
            Input.Restart();
            Show();
        }
    }

    public bool MoveNext()
    {
        Go(Run.Next(IsSolved, _random, IsSkipped));
        return Run.IsOpen;
    }

    /// <summary>Spielt den Grundton, klingend in der gewählten Lage.</summary>
    [RelayCommand]
    public void PlayRoot() => Play(IntervalSound.Root);

    /// <summary>Spielt den Zielton im gefragten Abstand über dem Grundton, auch schon vor der Antwort.</summary>
    [RelayCommand]
    public void PlayTarget() => Play(IntervalSound.Target);

    /// <summary>Spielt, was im Dropdown neben dem Knopf gewählt ist.</summary>
    [RelayCommand]
    private void PlaySound() => Play(_setup.Sound.Value);

    private void Play(IntervalSound sound)
    {
        if (Shown?.Task is not { } task)
        {
            return;
        }

        var semitones = Intervals.Step(task.Interval).Semitones;
        switch (sound)
        {
            case IntervalSound.Root:
                Sound.Play(task.Root.Pitch, 0);
                break;
            case IntervalSound.Target:
                Sound.Play(task.Root.Pitch, semitones);
                break;
            case IntervalSound.Together:
                Sound.Play(task.Root.Pitch, new[] { 0, semitones }.Distinct());
                break;
            case IntervalSound.InSequence:
                Sound.PlayInSequence(task.Root.Pitch, semitones);
                break;
        }
    }

    /// <summary>
    /// Ein Tonname hat keine Oktave: Er klingt über dem Grundton in der Oktave des Zieltons, der richtige also genau
    /// so hoch wie vorgespielt.
    /// </summary>
    private int KeyOf(SpelledNote note)
    {
        if (Shown?.Task is not { } task)
        {
            return note.Pitch;
        }

        var root = task.Root.Pitch;
        var target = Intervals.Step(task.Interval).Semitones;
        var above = (note.Pitch - root + 12) % 12;
        return above == target % 12 ? root + target
            : above == 0 ? root
            : root + above + (Math.Max(0, target - 1) / 12 * 12);
    }

    public void Tick()
    {
        Sound.Tick(); // vor dem Mikrofon, damit es den zweiten Ton nicht hört
        Input.Read(AnswerPlayed);
    }

    public void Pause() => Sound.CancelFollowing();

    public void OnTranspositionChanged() => Show();

    /// <summary>Merkt sich den Durchlauf und stellt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        Sound.CancelFollowing();
        _store.Update(all => all.Intervals.Run == run ? all : all with { Intervals = all.Intervals with { Run = run } });
        if (!run.IsOpen || IntervalTask.FromFile(run.Current, _rootGenerator.FlatSixth) is not { } task)
        {
            return;
        }

        // Übersprungene haben keine Antwort zum Nachsehen.
        if (_entries.Count > 0 && !IsAnswered)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        _entries.Add(new Entry(task));
        _shown = _entries.Count - 1;
        Pads.Clear();
        Input.Restart();
        Show();
        if (_setup.Sound.IsAutomatic)
        {
            PlaySound();
        }
    }

    /// <summary>Ein Tonname oder eine Note (dann mit <paramref name="key"/>): Die Schreibweise zählt.</summary>
    private void AnswerWritten(SpelledNote note, int? key) => Answer(task => new Entry(task, task.Check(note), key, note));

    /// <summary>Ein gespielter Ton als MIDI-Zahl, vom Mikrofon oder einem MIDI-Gerät.</summary>
    private void AnswerPlayed(int note) => AnswerKey(note - Sound.LowestKey);

    /// <summary>Eine Taste, in Halbtönen über dem untersten C der Klaviertastatur: Nur die Tonhöhe zählt.</summary>
    private void AnswerKey(int key) => Answer(task => new Entry(task, task.Check(key), key));

    /// <summary>
    /// Der erste Ton ist die Antwort, danach zählt nichts mehr bis zur nächsten Aufgabe. Auch der Grundton ist falsch,
    /// wenn er nicht der Zielton ist.
    /// </summary>
    private void Answer(Func<IntervalTask, Entry> answer)
    {
        if (Shown is { Answer: null } entry && !IsLookingBack)
        {
            _entries[_shown] = answer(entry.Task);
            Show();
            Answered?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Show()
    {
        if (Shown is not { } entry)
        {
            return;
        }

        var task = entry.Task;
        TaskText = _translator.Format("exercises.intervals.task", new Dictionary<string, object?>
        {
            ["interval"] = Intervals.Symbol(task.Interval),
            ["root"] = task.Root.Name(_translator.NoteNaming),
        });
        IntervalName = IntervalSelection.Name(task.Interval, _translator);
        TranspositionText = Input.TranspositionText;
        IsWaiting = entry.Answer is null;
        IsCorrect = entry.Answer == IntervalAnswer.Correct;
        IsWrong = !IsWaiting && !IsCorrect;
        PromptText = _setup.Input.Prompt("intervals", _translator);
        Pads.Names.Label(_translator.NoteNaming);
        if (IsWaiting)
        {
            ResultText = "";
            Pads.Mark([], [], null, null);
            Pads.Staff.Show([], open: true);
        }
        else
        {
            ShowAnswer(entry);
        }
    }

    /// <summary>
    /// Zeigt die Antwort auf Klaviatur, Tonnamen und im Notensystem, gleich womit sie kam. Ein Tonname hat keine Oktave
    /// und steht auf den anderen in mittlerer Lage.
    /// </summary>
    private void ShowAnswer(Entry entry)
    {
        var task = entry.Task;
        var pitch = entry.Name?.Pitch ?? (((entry.Key!.Value % 12) + 12) % 12);
        var name = entry.Name
            ?? (IsCorrect ? task.Target
                : pitch == task.Root.Pitch ? task.Root
                : Input.Spell(pitch));
        var note = StaffPad.Fit(entry.Key is { } key ? WrittenNote.At(60 + key, name) : StaffPad.Near(StaffPad.MiddleStep, name));

        var target = task.TargetName(_translator.NoteNaming, _rootGenerator.FlatSixth);
        ResultText = IsCorrect
            ? _translator.Format("exercises.intervals.correct", new Dictionary<string, object?> { ["note"] = target })
            : _translator.Format(
                pitch == task.Target.Pitch ? "practice.intervals.soundsAlike" : "exercises.intervals.wrong",
                new Dictionary<string, object?>
                {
                    // Der Grundton heißt wie in der Aufgabe, andere gespielte Töne wie am Stimmgerät.
                    ["played"] = entry.Name is null && pitch != task.Root.Pitch ? Input.PitchName(pitch) : name.Name(_translator.NoteNaming),
                    ["note"] = target,
                });

        Pads.Mark(
            [task.Target.Pitch],
            [IsCorrect && entry.Name is { } right ? right : task.SimpleTarget(_rootGenerator.FlatSixth)],
            IsWrong ? pitch : null,
            IsWrong ? name : null,
            entry.Key ?? (note.Midi - 60));
        Pads.Staff.Show(
            IsCorrect ? [new(note, NoteMark.Correct)]
                : [new(note, NoteMark.Wrong), new(StaffPad.Fit(StaffPad.Near(note.Step, task.Target)), NoteMark.Correct, 1)],
            open: false);
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                var (root, interval) = (_entries[i].Task.Root.Pitch, _entries[i].Task.Interval);
                _entries[i] = _entries[i] with { Task = IntervalTask.Create(root, interval, _rootGenerator.FlatSixth) };
            }

            Show();
        }
    }
}
