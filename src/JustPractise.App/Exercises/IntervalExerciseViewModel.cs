using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die Intervallübung: Sie nennt einen Grundton und ein Intervall aufwärts, man spielt den Zielton, über das Mikrofon,
/// die Klaviertastatur oder ein MIDI-Gerät. Der erste gespielte Ton außer dem Grundton zählt; bei einem falschen steht die richtige
/// Antwort daneben. Die nächste Aufgabe kommt erst mit „weiter“ (Taste N).
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Mikrofon und MIDI liefert <see cref="ExerciseInput"/>, Grundton und Zielton spielt
/// <see cref="ExerciseSound"/>; beide teilt sie sich mit der Akkordübung.
/// </remarks>
public sealed partial class IntervalExerciseViewModel : ObservableObject, IExercise
{
    private const string IntervalPrefix = "exercises.interval.";

    private readonly TaskStore<IntervalExerciseSettings, IntervalKind> _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Random _random;
    private IntervalTask _task;
    private IntervalAnswer? _answer;
    private int _played;

    public IntervalExerciseViewModel(
        ExerciseStore store,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        ExerciseInput input,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        _translator = translator;
        _rootGenerator = rootGenerator;
        Sound = sound;
        Input = input;
        _random = random ?? Random.Shared;

        _store = new TaskStore<IntervalExerciseSettings, IntervalKind>(store, all => all.Intervals, (all, value) => all with { Intervals = value });
        _task = Draw(null);
        Options = new TaskOptions(
            _store,
            translator,
            rootGenerator,
            sound,
            "exercises.intervals",
            Core.Exercises.Intervals.ForLevel(Core.Exercises.Intervals.MaxLevel).Select(kind => (Enum)kind),
            Enumerable.Range(Core.Exercises.Intervals.MinLevel, Core.Exercises.Intervals.MaxLevel),
            kind => Core.Exercises.Intervals.Symbol((IntervalKind)kind),
            () => _task.Root.Pitch,
            Next);
        translator.PropertyChanged += OnTranslatorChanged;
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        store.Switched += (_, _) =>
        {
            Options.Show();
            Next();
        };
        ShowTask();
    }

    public ExerciseKind Kind => ExerciseKind.Intervals;

    void IExercise.StartNext() => Next();

    bool IExercise.Listens => true;

    /// <summary>Lautstärke, Lage und Ausgabe der Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Grundton, Stufe, was gefragt wird, Klaviertastatur.</summary>
    public TaskOptions Options { get; }

    /// <summary>Die jetzige Aufgabe; die Oberfläche zeigt sie über die Texte, die Anleitung tippt damit die richtige Taste.</summary>
    public IntervalTask Task => _task;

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

    /// <summary>Nach der Antwort, z. B. „richtig: B♭“ oder „gespielt: A · richtig: B♭“.</summary>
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
    [NotifyPropertyChangedFor(nameof(HasTranspositionText))]
    public partial string TranspositionText { get; private set; } = "";

    public bool HasTranspositionText => TranspositionText.Length > 0;

    bool IExercise.IsSettingsOpen
    {
        get => Options.IsOpen;
        set => Options.IsOpen = value;
    }

    /// <summary>Die Übung ist zu sehen; sonst spielt sie nichts von selbst, z. B. bei einer neuen Karte der Woche.</summary>
    public bool IsShown { get; set; }

    /// <summary>Die nächste Aufgabe (Taste N); ohne Antwort wird die jetzige übersprungen.</summary>
    [RelayCommand]
    public void Next()
    {
        _task = Draw(_task);
        Input.Restart();
        ShowTask();
        if (_store.Value.PlaysRoot && IsShown)
        {
            PlayRoot();
        }
    }

    /// <summary>Spielt den Grundton, klingend in der gewählten Lage (Taste R).</summary>
    [RelayCommand]
    public void PlayRoot() => Sound.Play(_task.Root.Pitch, 0);

    /// <summary>Spielt den Zielton im gefragten Abstand über dem Grundton, auch schon vor der Antwort (Umschalt+R).</summary>
    [RelayCommand]
    public void PlayTarget() =>
        Sound.Play(_task.Root.Pitch, Core.Exercises.Intervals.Step(_task.Interval).Semitones);

    /// <summary>Wertet aus, was über Mikrofon und MIDI gespielt wurde; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick() => Input.Read(Answer);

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
        if (_answer is not null)
        {
            return;
        }

        var answer = _task.Check(pitch);
        if (answer == IntervalAnswer.Root)
        {
            return;
        }

        _answer = answer;
        _played = ((pitch % 12) + 12) % 12;
        ShowAnswer();
    }

    private IntervalTask Draw(IntervalTask? previous) =>
        IntervalTask.Next(_store.Value, _rootGenerator.Deck.Current, _rootGenerator.FlatSixth, previous, _random);

    private void ShowTask()
    {
        _answer = null;
        TaskText = _translator.Format("exercises.intervals.task", new Dictionary<string, object?>
        {
            ["interval"] = Core.Exercises.Intervals.Symbol(_task.Interval),
            ["root"] = _task.Root.Name(_translator.NoteNaming),
        });
        IntervalName = _translator.Get(IntervalPrefix + Name(_task.Interval));
        TranspositionText = Input.TranspositionText;
        ShowAnswer();
    }

    private void ShowAnswer()
    {
        IsWaiting = _answer is null;
        IsCorrect = _answer == IntervalAnswer.Correct;
        IsWrong = _answer == IntervalAnswer.Wrong;
        var target = _task.Target.Name(_translator.NoteNaming);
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
        CorrectKey = _answer is null ? -1 : _task.Target.Pitch;
        WrongKey = _answer == IntervalAnswer.Wrong ? _played : -1;
    }

    private static string Name(IntervalKind kind) => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString());

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Options.Show();
            ShowTask(keepAnswer: true);
        }
    }

    private void ShowTask(bool keepAnswer)
    {
        var answer = _answer;
        ShowTask();
        if (keepAnswer)
        {
            _answer = answer;
            ShowAnswer();
        }
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Hinweis neu; was das Mikrofon hört, gilt ab jetzt anders.</summary>
    public void OnTranspositionChanged() => ShowTask(keepAnswer: true);

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Options.Show();
            _task = IntervalTask.Create(_task.Root.Pitch, _task.Interval, _rootGenerator.FlatSixth);
            ShowTask(keepAnswer: true);
        }
        else if (e.PropertyName == nameof(RootGeneratorViewModel.CardText))
        {
            if (_store.Value.Roots.UsesRootGenerator)
            {
                Next();
            }
        }
    }
}
