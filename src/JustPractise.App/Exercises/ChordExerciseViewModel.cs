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

/// <summary>Das Feld eines Akkordtons: seine Stufe und, sobald er gespielt oder die Lösung gezeigt ist, sein Name.</summary>
/// <param name="IsPlayed">Der Ton wurde gespielt; das Feld ist grün.</param>
public sealed record ChordField(string Degree, string Name, bool IsPlayed);

/// <summary>
/// Die Akkordübung: Sie nennt einen Akkord, man spielt alle seine Töne, zusammen oder nacheinander, in jeder Oktave
/// und Reihenfolge, über das Mikrofon, die Klaviertastatur oder ein MIDI-Gerät. Ein falscher Ton erscheint kurz und
/// verdirbt nichts. Die nächste Aufgabe kommt erst mit „weiter“ (Taste N).
/// </summary>
/// <remarks>
/// Aufrufe kommen vom UI-Thread. Mikrofon und MIDI liefert <see cref="ExerciseInput"/>, Grundton und Akkord spielt
/// <see cref="ExerciseSound"/>; beide teilt sie sich mit der Intervallübung.
/// </remarks>
public sealed partial class ChordExerciseViewModel : ObservableObject
{
    private const string ChordPrefix = "exercises.chord.";

    /// <summary>So lange steht ein falscher Ton da.</summary>
    public static readonly TimeSpan WrongTime = TimeSpan.FromSeconds(1.5);

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly KeyOfTheWeekViewModel _keyOfTheWeek;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private readonly HashSet<int> _played = [];
    private ChordTask _task;
    private int? _wrong;
    private long _wrongSince;
    private bool _applying;

    public ChordExerciseViewModel(
        DataFileKeeper<AppSettings> settings,
        Translator translator,
        KeyOfTheWeekViewModel keyOfTheWeek,
        ExerciseSound sound,
        ExerciseInput input,
        TimeProvider time,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(time);
        _settings = settings;
        _translator = translator;
        _keyOfTheWeek = keyOfTheWeek;
        Sound = sound;
        Input = input;
        _time = time;
        _random = random ?? Random.Shared;

        Chords = [.. Core.Exercises.Chords.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        Levels = [.. Enumerable.Range(Core.Exercises.Chords.MinLevel, Core.Exercises.Chords.MaxLevel).Select(level => new LevelChoice(level))];

        _task = Draw(null);
        Roots = new RootPicker(keyOfTheWeek, () => Saved.Roots, (change, keep) => Change(chords => chords.WithRoots(change), keep), () => _task.Root.Pitch, () => Input.Naming);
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

    public IReadOnlyList<Choice> Chords { get; }

    public IReadOnlyList<LevelChoice> Levels { get; }

    /// <summary>Die jetzige Aufgabe; die Anleitung tippt damit die richtigen Tasten.</summary>
    public ChordTask Task => _task;

    /// <summary>Die Aufgabe groß, z. B. „F♯m7♭5“.</summary>
    [ObservableProperty]
    public partial string TaskText { get; private set; } = "";

    /// <summary>Der Name des Akkords, z. B. „Moll-Septakkord“.</summary>
    [ObservableProperty]
    public partial string ChordName { get; private set; } = "";

    /// <summary>Je Akkordton ein Feld, von unten nach oben.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChordField> Fields { get; private set; } = [];

    /// <summary>Es fehlen noch Töne, und gerade steht kein falscher da.</summary>
    [ObservableProperty]
    public partial bool IsWaiting { get; private set; } = true;

    /// <summary>Alle Töne sind gespielt.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ShowSolutionCommand))]
    public partial bool IsSolved { get; private set; }

    /// <summary>„Lösung zeigen“ hat die Tonnamen eingesetzt; spielen kann man die Töne trotzdem noch.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ShowSolutionCommand))]
    public partial bool IsRevealed { get; private set; }

    /// <summary>Ein Ton, der nicht zum Akkord gehört, steht kurz da.</summary>
    [ObservableProperty]
    public partial bool IsWrong { get; private set; }

    /// <summary>„Richtig“ oder der falsche Ton, z. B. „A gehört nicht dazu“.</summary>
    [ObservableProperty]
    public partial string ResultText { get; private set; } = "";

    /// <summary>Die Tasten, die grün leuchten, als Tonklassen: die gespielten Töne, nach „Lösung zeigen“ alle.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<int> CorrectKeys { get; private set; } = [];

    /// <summary>Die falsch gespielte Taste als Tonklasse; sonst −1.</summary>
    [ObservableProperty]
    public partial int WrongKey { get; private set; } = -1;

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭“: so hört das Mikrofon. Sonst leer.</summary>
    [ObservableProperty]
    public partial string TranspositionText { get; private set; } = "";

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

    private ChordExerciseSettings Saved => _settings.Value.Exercises.Chords;

    /// <summary>Die nächste Aufgabe (Taste N); eine ungelöste wird übersprungen.</summary>
    [RelayCommand]
    public void Next()
    {
        _task = Draw(_task);
        _played.Clear();
        _wrong = null;
        IsRevealed = false;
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

    /// <summary>Spielt alle Töne des Akkords zugleich, auch schon vor der Antwort (Umschalt+R).</summary>
    [RelayCommand]
    public void PlayChord() =>
        Sound.Play(_task.Root.Pitch, Core.Exercises.Chords.Steps(_task.Kind).Select(step => step.Semitones));

    /// <summary>Setzt in alle Felder die Tonnamen ein (Umschalt+N).</summary>
    [RelayCommand(CanExecute = nameof(CanShowSolution))]
    public void ShowSolution()
    {
        if (CanShowSolution())
        {
            IsRevealed = true;
            ShowAnswer();
        }
    }

    private bool CanShowSolution() => !IsSolved && !IsRevealed;

    /// <summary>
    /// Wertet aus, was über Mikrofon und MIDI gespielt wurde, und blendet einen falschen Ton wieder aus; die
    /// Oberfläche ruft das etwa 30-mal pro Sekunde auf.
    /// </summary>
    public void Tick()
    {
        Input.Read(Answer);
        if (_wrong is not null && _time.GetElapsedTime(_wrongSince) >= WrongTime)
        {
            _wrong = null;
            ShowAnswer();
        }
    }

    /// <summary>Eine Taste der Klaviertastatur, in Halbtönen über ihrem untersten C.</summary>
    [RelayCommand]
    private void PlayKey(int key)
    {
        Sound.PlayKey(key);
        Answer(key);
    }

    /// <summary>Ein gespielter Ton: Gehört er zum Akkord, wird sein Feld grün. Sind alle da, zählt nichts mehr.</summary>
    private void Answer(int pitch)
    {
        if (_played.Count == _task.Tones.Count)
        {
            return;
        }

        if (_task.IndexOf(pitch) is var index and >= 0)
        {
            _ = _played.Add(index);
            _wrong = null;
        }
        else
        {
            _wrong = ((pitch % 12) + 12) % 12;
            _wrongSince = _time.GetTimestamp();
        }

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
            Change(chords => chords.WithLevel(choice.Level));
        }
    }

    [RelayCommand]
    private void ShowKeyboard() => Change(chords => chords.WithKeyboard(true), keepTask: true);

    [RelayCommand]
    private void HideKeyboard() => Change(chords => chords.WithKeyboard(false), keepTask: true);

    [RelayCommand]
    private void UsePlayRoot() => Change(chords => chords.WithPlayRoot(true), keepTask: true);

    [RelayCommand]
    private void UseNoPlayRoot() => Change(chords => chords.WithPlayRoot(false), keepTask: true);

    /// <summary>Ändert die Einstellungen; jede Änderung gilt sofort und bringt eine neue Aufgabe, außer sie hält nur fest, was dasteht.</summary>
    private void Change(Func<ChordExerciseSettings, ChordExerciseSettings> change, bool keepTask = false)
    {
        var before = Saved;
        _settings.Update(settings =>
        {
            var chords = change(settings.Exercises.Chords);
            return chords == settings.Exercises.Chords
                ? settings
                : settings with { Exercises = settings.Exercises with { Chords = chords } };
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
        if (_applying || Chords is null || Levels is null)
        {
            return;
        }

        Change(chords => chords.WithChords(Chords.Where(choice => choice.IsSelected).Select(choice => (ChordKind)choice.Value)));
        ShowChoices();
    }

    private ChordTask Draw(ChordTask? previous) =>
        ChordTask.Next(Saved, _keyOfTheWeek.Deck.Current, _keyOfTheWeek.FlatSixth, previous, _random);

    private void ShowTask()
    {
        TaskText = _task.Symbol(Input.Naming);
        ChordName = _translator.Get(ChordPrefix + JsonNamingPolicy.CamelCase.ConvertName(_task.Kind.ToString()));
        TranspositionText = Input.TranspositionText;
        ShowAnswer();
    }

    private void ShowAnswer()
    {
        var naming = Input.Naming;
        Fields =
        [
            .. _task.Tones.Select((tone, index) => new ChordField(
                tone.Degree,
                IsRevealed || _played.Contains(index) ? tone.Note.Name(naming) : "",
                _played.Contains(index))),
        ];
        IsSolved = _played.Count == _task.Tones.Count;
        IsWrong = _wrong is not null;
        IsWaiting = !IsSolved && !IsWrong;
        ResultText = IsSolved ? _translator.Get("exercises.chords.solved")
            : _wrong is { } wrong ? _translator.Format("exercises.chords.wrong", new Dictionary<string, object?> { ["note"] = Input.PitchName(wrong) })
            : "";
        CorrectKeys = [.. _task.Tones.Where((_, index) => IsRevealed || _played.Contains(index)).Select(tone => tone.Note.Pitch)];
        WrongKey = _wrong ?? -1;
    }

    private void ShowChoices()
    {
        var settings = Saved;
        var chords = settings.EffectiveChords;
        _applying = true;
        foreach (var choice in Chords)
        {
            var kind = (ChordKind)choice.Value;
            choice.Label = kind == ChordKind.Major ? _translator.Get("exercises.chords.major") : Core.Exercises.Chords.Symbol(kind);
            choice.IsSelected = chords.Contains(kind);
            choice.CanToggle = !(choice.IsSelected && chords.Count == 1);
        }

        var level = settings.Level;
        foreach (var choice in Levels)
        {
            choice.IsSelected = choice.Level == level;
        }

        _applying = false;

        Roots.Show();
        LevelText = _translator.Get(level is { } chosen ? $"exercises.chords.level.{chosen}" : "exercises.chords.ownChoice");
        ShowsKeyboard = settings.ShowsKeyboard;
        PlaysRoot = settings.PlaysRoot;
    }

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            ShowChoices();
            ShowTask();
        }
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Hinweis neu; was das Mikrofon hört, gilt ab jetzt anders.</summary>
    public void OnTranspositionChanged() => ShowTask();

    private void OnKeyOfTheWeekChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyOfTheWeekViewModel.FlatSixth))
        {
            ShowChoices();
            _task = ChordTask.Create(_task.Root.Pitch, _task.Kind, _keyOfTheWeek.FlatSixth);
            ShowTask();
        }
        else if (e.PropertyName == nameof(KeyOfTheWeekViewModel.CardText) && Saved.Roots.UsesKeyOfTheWeek)
        {
            Next();
        }
    }
}
