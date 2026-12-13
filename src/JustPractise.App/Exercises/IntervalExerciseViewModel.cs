using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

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
public sealed partial class IntervalExerciseViewModel : ObservableObject
{
    private const string IntervalPrefix = "exercises.interval.";

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly KeyOfTheWeekViewModel _keyOfTheWeek;
    private readonly Random _random;
    private IntervalTask _task;
    private IntervalAnswer? _answer;
    private int _played;
    private bool _applying;

    public IntervalExerciseViewModel(
        DataFileKeeper<AppSettings> settings,
        Translator translator,
        KeyOfTheWeekViewModel keyOfTheWeek,
        ExerciseSound sound,
        ExerciseInput input,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        _settings = settings;
        _translator = translator;
        _keyOfTheWeek = keyOfTheWeek;
        Sound = sound;
        Input = input;
        _random = random ?? Random.Shared;

        Intervals = [.. Core.Exercises.Intervals.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        Levels = [.. Enumerable.Range(Core.Exercises.Intervals.MinLevel, Core.Exercises.Intervals.MaxLevel).Select(level => new LevelChoice(level))];

        _task = Draw(null);
        Roots = new RootPicker(keyOfTheWeek, () => Saved.Roots, (change, keep) => Change(intervals => intervals.WithRoots(change), keep), () => _task.Root.Pitch, () => Input.Naming);
        translator.PropertyChanged += OnTranslatorChanged;
        keyOfTheWeek.PropertyChanged += OnKeyOfTheWeekChanged;
        ShowChoices();
        ShowTask();
    }

    /// <summary>Lautstärke, Lage und Ausgabe der Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Woher der Grundton kommt.</summary>
    public RootPicker Roots { get; }

    public IReadOnlyList<Choice> Intervals { get; }

    public IReadOnlyList<LevelChoice> Levels { get; }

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

    [ObservableProperty]
    public partial bool ShowsKeyboard { get; private set; }

    /// <summary>Der Grundton klingt bei jeder neuen Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool PlaysRoot { get; private set; }

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    /// <summary>Die Übung ist zu sehen; sonst spielt sie nichts von selbst, z. B. bei einer neuen Karte der Woche.</summary>
    public bool IsShown { get; set; }

    /// <summary>Was die gewählte Stufe bringt; bei einer eigenen Auswahl ein Hinweis darauf.</summary>
    [ObservableProperty]
    public partial string LevelText { get; private set; } = "";

    private IntervalExerciseSettings Saved => _settings.Value.Exercises.Intervals;

    /// <summary>Die nächste Aufgabe (Taste N); ohne Antwort wird die jetzige übersprungen.</summary>
    [RelayCommand]
    public void Next()
    {
        _task = Draw(_task);
        Input.Restart();
        ShowTask();
        if (Saved.PlaysRoot && IsShown)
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

    [RelayCommand]
    private void ToggleSettings()
    {
        IsSettingsOpen = !IsSettingsOpen;
        if (IsSettingsOpen)
        {
            Sound.ShowOutputs();
        }
    }

    [RelayCommand]
    private void SelectLevel(LevelChoice? choice)
    {
        if (choice is not null)
        {
            Change(intervals => intervals.WithLevel(choice.Level));
        }
    }

    [RelayCommand]
    private void ShowKeyboard() => Change(intervals => intervals.WithKeyboard(true), keepTask: true);

    [RelayCommand]
    private void HideKeyboard() => Change(intervals => intervals.WithKeyboard(false), keepTask: true);

    [RelayCommand]
    private void UsePlayRoot() => Change(intervals => intervals.WithPlayRoot(true), keepTask: true);

    [RelayCommand]
    private void UseNoPlayRoot() => Change(intervals => intervals.WithPlayRoot(false), keepTask: true);

    /// <summary>Ändert die Einstellungen; jede Änderung gilt sofort und bringt eine neue Aufgabe, außer sie hält nur fest, was dasteht.</summary>
    private void Change(Func<IntervalExerciseSettings, IntervalExerciseSettings> change, bool keepTask = false)
    {
        var before = Saved;
        _settings.Update(settings =>
        {
            var intervals = change(settings.Exercises.Intervals);
            return intervals == settings.Exercises.Intervals
                ? settings
                : settings with { Exercises = settings.Exercises with { Intervals = intervals } };
        });
        if (Saved == before)
        {
            return;
        }

        ShowChoices();
        if (!keepTask)
        {
            Next();
        }
    }

    private void OnChoiceChanged()
    {
        if (_applying || Intervals is null || Levels is null)
        {
            return;
        }

        Change(intervals => intervals.WithIntervals(Intervals.Where(choice => choice.IsSelected).Select(choice => (IntervalKind)choice.Value)));
        ShowChoices();
    }

    private IntervalTask Draw(IntervalTask? previous) =>
        IntervalTask.Next(Saved, _keyOfTheWeek.Deck.Current, _keyOfTheWeek.FlatSixth, previous, _random);

    private void ShowTask()
    {
        _answer = null;
        TaskText = _translator.Format("exercises.intervals.task", new Dictionary<string, object?>
        {
            ["interval"] = Core.Exercises.Intervals.Symbol(_task.Interval),
            ["root"] = _task.Root.Name(Input.Naming),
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
        var target = _task.Target.Name(Input.Naming);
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

    private void ShowChoices()
    {
        var settings = Saved;
        var intervals = settings.EffectiveIntervals;
        _applying = true;
        foreach (var choice in Intervals)
        {
            var kind = (IntervalKind)choice.Value;
            choice.Label = Core.Exercises.Intervals.Symbol(kind);
            choice.IsSelected = intervals.Contains(kind);
            choice.CanToggle = !(choice.IsSelected && intervals.Count == 1);
        }

        var level = settings.Level;
        foreach (var choice in Levels)
        {
            choice.IsSelected = choice.Level == level;
        }

        _applying = false;

        Roots.Show();
        LevelText = _translator.Get(level is { } chosen ? $"exercises.intervals.level.{chosen}" : "exercises.intervals.ownChoice");
        ShowsKeyboard = settings.ShowsKeyboard;
        PlaysRoot = settings.PlaysRoot;
    }

    private static string Name(IntervalKind kind) => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString());

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            ShowChoices();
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

    private void OnKeyOfTheWeekChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyOfTheWeekViewModel.FlatSixth))
        {
            ShowChoices();
            _task = IntervalTask.Create(_task.Root.Pitch, _task.Interval, _keyOfTheWeek.FlatSixth);
            ShowTask(keepAnswer: true);
        }
        else if (e.PropertyName == nameof(KeyOfTheWeekViewModel.CardText))
        {
            if (Saved.Roots.UsesKeyOfTheWeek)
            {
                Next();
            }
        }
    }
}
