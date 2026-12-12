using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Audio;
using JustPractise.Audio.Tones;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die Intervallübung: Sie nennt einen Grundton und ein Intervall aufwärts, man spielt den Zielton, über das Mikrofon
/// oder die Klaviertastatur. Der erste gespielte Ton außer dem Grundton zählt; bei einem falschen steht die richtige
/// Antwort daneben. Die nächste Aufgabe kommt erst mit „weiter“ (Taste N).
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Das Mikrofon teilt sich den <see cref="PitchTracker"/> mit dem Stimmgerät; es ist nur
/// offen, solange es hier eingeschaltet ist, und schließt, wenn man die Übung verlässt (<see cref="StopListening"/>).
/// Solange ein Ton der Übung klingt und kurz danach, wertet es nichts aus, damit die Übung nicht sich selbst hört.
/// </remarks>
public sealed partial class IntervalExerciseViewModel : ObservableObject
{
    private const string IntervalPrefix = "exercises.interval.";

    /// <summary>So lange nach dem Ende eines Tons hört das Mikrofon noch weg: Nachhall im Raum und im Lautsprecher.</summary>
    private static readonly TimeSpan Echo = TimeSpan.FromMilliseconds(300);

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private readonly KeyOfTheWeekViewModel _keyOfTheWeek;
    private readonly PitchTracker _tracker;
    private readonly ITonePlayer _tones;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private long _quietUntil = long.MinValue;
    private readonly StableNote _stable = new();
    private IntervalTask _task;
    private IntervalAnswer? _answer;
    private int _played;
    private long _lastMeasured = -1;
    private bool _applying;

    public IntervalExerciseViewModel(
        DataFileKeeper<AppSettings> settings,
        DataFileKeeper<DeviceMemory> memory,
        Translator translator,
        KeyOfTheWeekViewModel keyOfTheWeek,
        PitchTracker tracker,
        ITonePlayer tones,
        TimeProvider time,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(tones);
        ArgumentNullException.ThrowIfNull(time);
        _settings = settings;
        _memory = memory;
        _translator = translator;
        _keyOfTheWeek = keyOfTheWeek;
        _tracker = tracker;
        _tones = tones;
        _time = time;
        _random = random ?? Random.Shared;

        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, _ => OnChoiceChanged()))];
        FixedRoots = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, OnFixedRootChanged))];
        Intervals = [.. Core.Exercises.Intervals.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        Levels = [.. Enumerable.Range(Core.Exercises.Intervals.MinLevel, Core.Exercises.Intervals.MaxLevel).Select(level => new LevelChoice(level))];

        _task = Draw(null);
        translator.PropertyChanged += OnTranslatorChanged;
        keyOfTheWeek.PropertyChanged += OnKeyOfTheWeekChanged;
        ShowChoices();
        ShowTask();
    }

    public IReadOnlyList<KeyChoice> Keys { get; }

    public IReadOnlyList<KeyChoice> FixedRoots { get; }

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
    [NotifyCanExecuteChangedFor(nameof(PlayTargetCommand))]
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

    /// <summary>Das Mikrofon ist offen und hört mit.</summary>
    [ObservableProperty]
    public partial bool IsListening { get; private set; }

    /// <summary>Das Eingabegerät ließ sich nicht öffnen.</summary>
    [ObservableProperty]
    public partial bool IsMicrophoneUnavailable { get; private set; }

    /// <summary>Der Ton, den das Mikrofon gerade hört, so wie das Instrument ihn liest; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHeard))]
    public partial string HeardText { get; private set; } = "";

    public bool HasHeard => HeardText.Length > 0;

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

    /// <summary>Die Töne klingen tief (C3 bis H3) statt hoch (C4 bis H4).</summary>
    [ObservableProperty]
    public partial bool IsLow { get; private set; }

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoCardHint))]
    public partial bool IsRandomRoot { get; private set; }

    [ObservableProperty]
    public partial bool IsFixedRoot { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoCardHint))]
    public partial bool IsKeyOfTheWeekRoot { get; private set; }

    public bool ShowsNoCardHint => IsKeyOfTheWeekRoot && _keyOfTheWeek.Deck.Current is null;

    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAllKeys { get; private set; }

    /// <summary>Was die gewählte Stufe bringt; bei einer eigenen Auswahl ein Hinweis darauf.</summary>
    [ObservableProperty]
    public partial string LevelText { get; private set; } = "";

    private IntervalExerciseSettings Saved => _settings.Value.Exercises.Intervals;

    private int Transposition => _settings.Value.Tuner.EffectiveTransposeSemitones;

    private NoteNaming Naming => _translator.Language == "de" ? NoteNaming.German : NoteNaming.English;

    /// <summary>Die nächste Aufgabe (Taste N); ohne Antwort wird die jetzige übersprungen.</summary>
    [RelayCommand]
    public void Next()
    {
        _task = Draw(_task);
        _stable.Restart();
        ShowTask();
        if (Saved.PlaysRoot)
        {
            PlayRoot();
        }
    }

    /// <summary>Spielt den Grundton, klingend in der gewählten Lage (Taste R).</summary>
    [RelayCommand]
    public void PlayRoot() => Play(Saved.SoundingRoot(_task.Root.Pitch, Transposition));

    /// <summary>Spielt nach der Antwort den Zielton im gefragten Abstand über dem Grundton (Umschalt+R).</summary>
    [RelayCommand(CanExecute = nameof(CanPlayTarget))]
    public void PlayTarget()
    {
        if (CanPlayTarget())
        {
            Play(Saved.SoundingRoot(_task.Root.Pitch, Transposition) + Core.Exercises.Intervals.Step(_task.Interval).Semitones);
        }
    }

    private bool CanPlayTarget() => !IsWaiting;

    private void Play(int midi)
    {
        _tones.Play(ToneSound.Frequency(midi, _settings.Value.Tuner.EffectiveReferenceHz));
        _quietUntil = _time.GetTimestamp() + (long)((ToneSound.Length + Echo).TotalSeconds * _time.TimestampFrequency);
    }

    /// <summary>Schaltet das Mikrofon ein oder aus.</summary>
    [RelayCommand]
    public void ToggleListening()
    {
        if (IsListening)
        {
            StopListening();
            return;
        }

        IsListening = _tracker.Start(_memory.Value.InputDevice);
        IsMicrophoneUnavailable = !IsListening;
        _lastMeasured = -1;
        _stable.Restart();
    }

    /// <summary>Schließt das Mikrofon, z. B. wenn man die Übung verlässt.</summary>
    public void StopListening()
    {
        if (!IsListening)
        {
            return;
        }

        _tracker.Stop();
        IsListening = false;
        HeardText = "";
    }

    /// <summary>Holt die jüngste Messung des Mikrofons; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (!IsListening)
        {
            return;
        }

        var measured = _tracker.Measured;
        if (measured == _lastMeasured)
        {
            return;
        }

        _lastMeasured = measured;
        if (_time.GetTimestamp() < _quietUntil)
        {
            // Ein Ton der Übung klingt: nichts auswerten, und danach zählt erst ein neu angesetzter Ton.
            _stable.Feed(null);
            HeardText = "";
            return;
        }

        var reading = _tracker.Latest;
        int? written = reading.HasPitch
            ? TunedNote.FromFrequency(reading.Frequency, _settings.Value.Tuner.EffectiveReferenceHz).Midi + Transposition
            : null;
        HeardText = written is { } note ? PitchName(note) : "";
        if (_stable.Feed(written) is { } played)
        {
            Answer(played);
        }
    }

    /// <summary>Eine Taste der Klaviertastatur, als Tonklasse (0 = C).</summary>
    [RelayCommand]
    private void PlayKey(int pitch) => Answer(pitch);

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
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    [RelayCommand]
    private void UseRandomRoot() => Change(intervals => intervals.WithRandomRoot());

    [RelayCommand]
    private void UseFixedRoot() => Change(intervals => intervals.WithFixedRoot(_task.Root.Pitch, _keyOfTheWeek.FlatSixth), keepTask: true);

    [RelayCommand]
    private void UseKeyOfTheWeekRoot() => Change(intervals => intervals.WithKeyOfTheWeekRoot());

    [RelayCommand]
    private void SelectUpToOne() => Change(intervals => intervals.WithKeys(KeyDeck.UpToOneAccidental));

    [RelayCommand]
    private void SelectUpToThree() => Change(intervals => intervals.WithKeys(KeyDeck.UpToThreeAccidentals));

    [RelayCommand]
    private void SelectAllKeys() => Change(intervals => intervals.WithKeys(KeyDeck.Circle));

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

    [RelayCommand]
    private void UseHigh() => Change(intervals => intervals.WithLow(false), keepTask: true);

    [RelayCommand]
    private void UseLow() => Change(intervals => intervals.WithLow(true), keepTask: true);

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
        if (_applying || Keys is null || FixedRoots is null || Intervals is null || Levels is null)
        {
            return;
        }

        Change(intervals => intervals
            .WithKeys(Keys.Where(key => key.IsSelected).Select(key => key.Key))
            .WithIntervals(Intervals.Where(choice => choice.IsSelected).Select(choice => (IntervalKind)choice.Value)));
        ShowChoices();
    }

    private void OnFixedRootChanged(KeyChoice choice)
    {
        if (_applying || !choice.IsSelected)
        {
            return;
        }

        Change(intervals => intervals.WithFixedRoot(choice.Key, _keyOfTheWeek.FlatSixth));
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
            ["root"] = _task.Root.Name(Naming),
        });
        IntervalName = _translator.Get(IntervalPrefix + Name(_task.Interval));
        TranspositionText = Transposition == 0
            ? ""
            : _translator.Format("tuner.inKey", new Dictionary<string, object?> { ["key"] = KeyName.Display(-Transposition, flatSixth: false, Naming) });
        ShowAnswer();
    }

    private void ShowAnswer()
    {
        IsWaiting = _answer is null;
        IsCorrect = _answer == IntervalAnswer.Correct;
        IsWrong = _answer == IntervalAnswer.Wrong;
        var target = _task.Target.Name(Naming);
        ResultText = _answer switch
        {
            IntervalAnswer.Correct => _translator.Format("exercises.intervals.correct", new Dictionary<string, object?> { ["note"] = target }),
            IntervalAnswer.Wrong => _translator.Format("exercises.intervals.wrong", new Dictionary<string, object?>
            {
                ["played"] = PitchName(_played),
                ["note"] = target,
            }),
            _ => "",
        };
        CorrectKey = _answer is null ? -1 : _task.Target.Pitch;
        WrongKey = _answer == IntervalAnswer.Wrong ? _played : -1;
    }

    /// <summary>Der Name eines gespielten Tons ohne Oktave, mit ♯ oder ♭ wie beim Stimmgerät eingestellt.</summary>
    private string PitchName(int midi) => new TunedNote(midi, 0).Name(Naming, _settings.Value.Language.EffectiveAccidentals);

    private void ShowChoices()
    {
        var settings = Saved;
        var keys = settings.EffectiveKeys;
        var fixedRoot = settings.FixedRoot;
        var intervals = settings.EffectiveIntervals;
        _applying = true;
        foreach (var choice in Keys)
        {
            choice.Label = KeyName.Display(choice.Key, _keyOfTheWeek.FlatSixth, Naming);
            choice.IsSelected = keys.Contains(choice.Key);
            choice.CanToggle = !(choice.IsSelected && keys.Count == 1);
        }

        foreach (var choice in FixedRoots)
        {
            choice.Label = KeyName.Display(choice.Key, _keyOfTheWeek.FlatSixth, Naming);
            choice.IsSelected = choice.Key == fixedRoot;
            choice.CanToggle = !choice.IsSelected;
        }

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

        IsRandomRoot = fixedRoot is null && !settings.UsesKeyOfTheWeek;
        IsFixedRoot = fixedRoot is not null;
        IsKeyOfTheWeekRoot = settings.UsesKeyOfTheWeek;
        IsUpToOne = SameKeys(keys, KeyDeck.UpToOneAccidental);
        IsUpToThree = SameKeys(keys, KeyDeck.UpToThreeAccidentals);
        IsAllKeys = keys.Count == KeyDeck.Circle.Count;
        LevelText = _translator.Get(level is { } chosen ? $"exercises.intervals.level.{chosen}" : "exercises.intervals.ownChoice");
        ShowsKeyboard = settings.ShowsKeyboard;
        PlaysRoot = settings.PlaysRoot;
        IsLow = settings.IsLow;
    }

    private static bool SameKeys(IReadOnlyList<int> keys, IReadOnlyList<int> other) =>
        keys.Count == other.Count && other.All(keys.Contains);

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
            OnPropertyChanged(nameof(ShowsNoCardHint));
            if (Saved.UsesKeyOfTheWeek)
            {
                Next();
            }
        }
    }
}
