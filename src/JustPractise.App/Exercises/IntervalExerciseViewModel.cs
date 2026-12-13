using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Audio;
using JustPractise.Audio.Midi;
using JustPractise.Audio.Tones;
using JustPractise.Audio.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die Intervallübung: Sie nennt einen Grundton und ein Intervall aufwärts, man spielt den Zielton, über das Mikrofon,
/// die Klaviertastatur oder ein MIDI-Gerät. Der erste gespielte Ton außer dem Grundton zählt; bei einem falschen steht die richtige
/// Antwort daneben. Die nächste Aufgabe kommt erst mit „weiter“ (Taste N).
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Das Mikrofon teilt sich den <see cref="PitchTracker"/> mit dem Stimmgerät; es ist nur
/// offen, solange es hier eingeschaltet ist, und schließt, wenn man die Übung verlässt (<see cref="StopListening"/>).
/// Solange ein Ton der Übung klingt und kurz danach, wertet es nichts aus, damit die Übung nicht sich selbst hört.
/// MIDI hört auf alle Geräte, solange die Übung zu sehen ist (<see cref="SetShown"/>). Grundton und Zielton klingen
/// über den Lautsprecher oder ein MIDI-Gerät (<see cref="DeviceMemory.ToneOutput"/>).
/// </remarks>
public sealed partial class IntervalExerciseViewModel : ObservableObject, IDisposable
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
    private readonly IMidi _midi;
    private readonly MidiTones _midiTones;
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
        IMidi midi,
        TimeProvider time,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(tones);
        ArgumentNullException.ThrowIfNull(midi);
        ArgumentNullException.ThrowIfNull(time);
        _settings = settings;
        _memory = memory;
        _translator = translator;
        _keyOfTheWeek = keyOfTheWeek;
        _tracker = tracker;
        _tones = tones;
        _midi = midi;
        _midiTones = new MidiTones(midi, time, ToneSound.Length);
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

    /// <summary>Wo Grundton und Zielton klingen können: die MIDI-Geräte, die MIDI annehmen; der Lautsprecher steht davor.</summary>
    public System.Collections.ObjectModel.ObservableCollection<OutputChoice> Outputs { get; } = [];

    /// <summary>Die Töne klingen über den Lautsprecher.</summary>
    [ObservableProperty]
    public partial bool IsSpeakerOutput { get; private set; } = true;

    /// <summary>Es gibt MIDI auf diesem System; sonst fehlt die Wahl „Töne über“.</summary>
    public bool HasMidi => _midi.IsAvailable;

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

    /// <summary>Die Lautstärke von Grundton, Zielton und Klaviertastatur in dB.</summary>
    [ObservableProperty]
    public partial double VolumeDb { get; set; }

    /// <summary>Die Klaviertastatur klingt beim Antippen; sonst ist sie stumm.</summary>
    [ObservableProperty]
    public partial bool KeyboardSounds { get; private set; } = true;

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

    /// <summary>Spielt den Zielton im gefragten Abstand über dem Grundton, auch schon vor der Antwort (Umschalt+R).</summary>
    [RelayCommand]
    public void PlayTarget() =>
        Play(Saved.SoundingRoot(_task.Root.Pitch, Transposition) + Core.Exercises.Intervals.Step(_task.Interval).Semitones);

    private void Play(int midi)
    {
        // Über das gewählte MIDI-Gerät, sonst (auch wenn es fehlt) über den Lautsprecher.
        if (_memory.Value.ToneOutput is not { } output || !_midiTones.Play(output, midi, VolumeDb))
        {
            _tones.Play(ToneSound.Frequency(midi, _settings.Value.Tuner.EffectiveReferenceHz));
        }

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
        // MIDI klingend in C, wie die Klaviertastatur; ein Echo der eigenen Töne (MIDI Thru) zählt nicht.
        while (_midi.TryRead(out var key))
        {
            if (key.On && !_midiTones.IsEcho(key.Note))
            {
                Answer(key.Note);
            }
        }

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

    /// <summary>Eine Taste der Klaviertastatur, in Halbtönen über ihrem untersten C.</summary>
    [RelayCommand]
    private void PlayKey(int key)
    {
        if (KeyboardSounds)
        {
            Play(Saved.SoundingKey(key, Transposition));
        }

        Answer(key);
    }

    /// <summary>Schaltet nur die Klaviertastatur stumm oder wieder an; Grundton und Zielton klingen weiter.</summary>
    [RelayCommand]
    private void ToggleKeyboardSound() => Change(intervals => intervals.WithKeyboardSound(!intervals.KeyboardSounds), keepTask: true);

    [RelayCommand]
    private void ResetVolume() => VolumeDb = 0;

    partial void OnVolumeDbChanged(double value)
    {
        _tones.SetVolume(value);
        if (!_applying)
        {
            Change(intervals => intervals.WithVolumeDb(value), keepTask: true);
        }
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
            ShowOutputs();
        }
    }

    /// <summary>Ob die Übung zu sehen ist: Nur dann hört sie auf MIDI-Geräte.</summary>
    public void SetShown(bool shown)
    {
        if (shown && !_midi.IsRunning && _midi.IsAvailable)
        {
            _ = _midi.StartListening();
        }
        else if (!shown && _midi.IsRunning)
        {
            _midi.StopListening();
        }
    }

    /// <summary>Lässt die Töne über den Lautsprecher klingen.</summary>
    [RelayCommand]
    private void UseSpeaker() => ChooseOutput(null);

    /// <summary>Lässt die Töne über dieses MIDI-Gerät klingen.</summary>
    [RelayCommand]
    private void UseOutput(OutputChoice? choice)
    {
        if (choice is not null)
        {
            ChooseOutput(choice.Name);
        }
    }

    /// <summary>Spielt zur Probe den Grundton über die gewählte Ausgabe: So hört man, ob das Gerät klingt.</summary>
    [RelayCommand]
    private void TryOutput() => PlayRoot();

    private void ChooseOutput(string? name)
    {
        _memory.Update(memory => memory.ToneOutput == name ? memory : memory with { ToneOutput = name });
        ShowOutputs();
    }

    /// <summary>Liest die MIDI-Geräte neu ein; ein gewähltes, das gerade fehlt, steht als „nicht angeschlossen“ dabei.</summary>
    private void ShowOutputs()
    {
        var chosen = _memory.Value.ToneOutput;
        var names = _midiTones.Outputs().ToList();
        Outputs.Clear();
        foreach (var name in names)
        {
            Outputs.Add(new OutputChoice(name, name, name == chosen));
        }

        if (chosen is not null && !names.Contains(chosen))
        {
            Outputs.Add(new OutputChoice(chosen, _translator.Format("exercises.intervals.outputMissing", new Dictionary<string, object?> { ["device"] = chosen }), IsSelected: true));
        }

        IsSpeakerOutput = chosen is null;
    }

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

        VolumeDb = settings.EffectiveVolumeDb;
        _applying = false;

        KeyboardSounds = settings.KeyboardSounds;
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

    /// <summary>Beim Beenden: Ein Ton auf dem MIDI-Gerät hört auf, und MIDI hört nicht mehr zu.</summary>
    public void Dispose()
    {
        _midiTones.Dispose();
        SetShown(false);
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

/// <summary>Ein MIDI-Gerät in der Wahl „Töne über“.</summary>
public sealed record OutputChoice(string Name, string Label, bool IsSelected);
