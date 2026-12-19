using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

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
public sealed partial class ChordExerciseViewModel : ObservableObject, IExercise
{
    private const string ChordPrefix = "exercises.chord.";

    /// <summary>So lange steht ein falscher Ton da.</summary>
    public static readonly TimeSpan WrongTime = TimeSpan.FromSeconds(1.5);

    private readonly TaskStore<ChordExerciseSettings, ChordKind> _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private readonly HashSet<int> _played = [];
    private ChordTask _task;
    private int? _wrong;
    private long _wrongSince;

    public ChordExerciseViewModel(
        ExerciseStore store,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        ExerciseInput input,
        TimeProvider time,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(time);
        _translator = translator;
        _rootGenerator = rootGenerator;
        Sound = sound;
        Input = input;
        _time = time;
        _random = random ?? Random.Shared;

        _store = new TaskStore<ChordExerciseSettings, ChordKind>(store, all => all.Chords, (all, value) => all with { Chords = value });
        _task = Draw(null);
        Options = new TaskOptions(
            _store,
            translator,
            rootGenerator,
            sound,
            "exercises.chords",
            Core.Exercises.Chords.All.Select(kind => (Enum)kind),
            Enumerable.Range(Core.Exercises.Chords.MinLevel, Core.Exercises.Chords.MaxLevel),
            kind => (ChordKind)kind == ChordKind.Major ? translator.Get("exercises.chords.major") : Core.Exercises.Chords.Symbol((ChordKind)kind),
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

    public ExerciseKind Kind => ExerciseKind.Chords;

    void IExercise.StartNext() => Next();

    bool IExercise.Listens => true;

    /// <summary>Lautstärke, Lage und Ausgabe der Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Grundton, Stufe, was gefragt wird, Klaviertastatur.</summary>
    public TaskOptions Options { get; }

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

    bool IExercise.IsSettingsOpen
    {
        get => Options.IsOpen;
        set => Options.IsOpen = value;
    }

    /// <summary>Die Übung ist zu sehen; sonst spielt sie nichts von selbst, z. B. bei einer neuen Karte der Woche.</summary>
    public bool IsShown { get; set; }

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
        if (_store.Value.PlaysRoot && IsShown)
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

    void IExercise.PlayTarget() => PlayChord();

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

    private ChordTask Draw(ChordTask? previous) =>
        ChordTask.Next(_store.Value, _rootGenerator.Deck.Current, _rootGenerator.FlatSixth, previous, _random);

    private void ShowTask()
    {
        TaskText = _task.Symbol(_translator.NoteNaming);
        ChordName = _translator.Get(ChordPrefix + JsonNamingPolicy.CamelCase.ConvertName(_task.Kind.ToString()));
        TranspositionText = Input.TranspositionText;
        ShowAnswer();
    }

    private void ShowAnswer()
    {
        var naming = _translator.NoteNaming;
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

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Options.Show();
            ShowTask();
        }
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Hinweis neu; was das Mikrofon hört, gilt ab jetzt anders.</summary>
    public void OnTranspositionChanged() => ShowTask();

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Options.Show();
            _task = ChordTask.Create(_task.Root.Pitch, _task.Kind, _rootGenerator.FlatSixth);
            ShowTask();
        }
        else if (e.PropertyName == nameof(RootGeneratorViewModel.CardText) && _store.Value.Roots.UsesRootGenerator)
        {
            Next();
        }
    }
}
