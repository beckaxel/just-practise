using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Das Feld eines Akkordtons: seine Stufe und, sobald er da ist, sein Name.</summary>
/// <param name="IsFound">Der Ton wurde gespielt oder eingegeben; das Feld ist grün.</param>
public sealed record ChordToneField(string Degree, string Name, bool IsFound);

/// <summary>
/// Die Akkordübung: Sie nennt einen Akkord, man spielt alle seine Töne, zusammen oder nacheinander, in jeder Oktave
/// und Reihenfolge, über das Mikrofon, ein MIDI-Gerät oder die Klaviertastatur, oder man tippt sie als Tonnamen oder
/// Noten an; dann zählt auch, wie sie geschrieben sind. Ein falscher Ton steht bernsteinfarben da, bis zum nächsten;
/// man spielt einfach weiter. Gelöst ist der Akkord, wenn alle Töne da sind und keiner falsch war; sonst kommt er am
/// Ende noch einmal dran.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class ChordPractice : ObservableObject, IPracticeExercise
{
    private readonly ExerciseStore _store;
    private readonly ChordSetup _setup;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Random _random;
    private readonly List<WrittenNote> _written = [];
    private ChordTask? _task;
    private bool[] _found = [];
    private bool _hadWrong;
    private int? _wrongPitch;
    private SpelledNote? _wrongName;
    private WrittenNote? _wrongNote;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public ChordPractice(
        ExerciseStore store,
        ChordSetup setup,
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
        Pads = new AnswerPads(setup.Input, sound, input, Answer, AnswerName, AnswerStaff, KeyOf);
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

    public ExerciseKind Kind => ExerciseKind.Chords;

    public IPracticeSetup Setup => _setup;

    public ChordSetup Options => _setup;

    /// <summary>Die Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Klaviertastatur, Tonnamen und Notensystem zum Antippen.</summary>
    public AnswerPads Pads { get; }

    /// <summary>Das Akkordsymbol groß, z. B. „F♯m7♭5“.</summary>
    [ObservableProperty]
    public partial string TaskText { get; private set; } = "";

    /// <summary>Der Name des Akkords, z. B. „halbverminderter Septakkord“.</summary>
    [ObservableProperty]
    public partial string ChordName { get; private set; } = "";

    /// <summary>Je Akkordton ein Feld.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChordToneField> Fields { get; private set; } = [];

    /// <summary>Noch ist nichts zu melden: Die Übung wartet auf Töne.</summary>
    [ObservableProperty]
    public partial bool IsWaiting { get; private set; } = true;

    /// <summary>Alle Töne sind da und keiner war falsch.</summary>
    [ObservableProperty]
    public partial bool IsCorrect { get; private set; }

    /// <summary>Gerade steht ein falscher Ton da, oder alle sind da, aber einer war falsch.</summary>
    [ObservableProperty]
    public partial bool IsWrong { get; private set; }

    /// <summary>„Richtig“, „D♯ gehört nicht dazu“ oder „Alle Töne · kommt am Ende noch einmal“.</summary>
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

    /// <summary>Alle Töne sind da, ob mit oder ohne Fehler.</summary>
    private bool IsComplete => _found.Length > 0 && Array.TrueForAll(_found, found => found);

    public bool IsSolved => IsComplete && !_hadWrong;

    public bool IsAnswered => IsComplete;

    /// <summary>War schon ein Ton falsch, zählt die Aufgabe als falsch, auch wenn noch welche fehlen.</summary>
    public bool IsSkipped => !IsComplete && !_hadWrong;

    public bool IsSounding => Sound.IsSounding;

    public event EventHandler? Answered;

    public PracticeRun Run => _store.Value.Chords.Run;

    public bool CanResume => _setup.IsComplete && Run.CanResume(_setup.Tasks);

    public void Begin() => Go(PracticeRun.Shuffle(_setup.Tasks, _random));

    public void GoOn() => Go(Run);

    public bool MoveNext()
    {
        Go(Run.Next(IsSolved, _random, IsSkipped));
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

    /// <summary>Spielt alle Töne des Akkords zugleich, auch schon vorher.</summary>
    [RelayCommand]
    public void PlayTarget()
    {
        if (_task is { } task)
        {
            Sound.Play(task.Root.Pitch, Chords.Steps(task.Kind).Select(step => step.Semitones));
        }
    }

    /// <summary>Ein Tonname hat keine Oktave: Er klingt über dem Grundton, so hoch wie im vorgespielten Akkord.</summary>
    private int KeyOf(SpelledNote note) =>
        _task is { } task && note.Pitch < task.Root.Pitch ? note.Pitch + 12 : note.Pitch;

    public void Tick() => Input.Read(Answer);

    public void OnTranspositionChanged() => Show();

    /// <summary>Merkt sich den Durchlauf und stellt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        _store.Update(all => all.Chords.Run == run ? all : all with { Chords = all.Chords with { Run = run } });
        if (!run.IsOpen || ChordTask.FromFile(run.Current, _rootGenerator.FlatSixth) is not { } task)
        {
            return;
        }

        _task = task;
        _found = new bool[task.Tones.Count];
        _hadWrong = false;
        _written.Clear();
        ClearWrong();
        Pads.Clear();
        Input.Restart();
        Show();
    }

    /// <summary>Ein gespielter Ton oder eine Taste: zählt nur die Tonhöhe, in jeder Oktave.</summary>
    private void Answer(int pitch)
    {
        if (_task is { } task && !IsComplete)
        {
            ClearWrong();
            Take(task.IndexOf(pitch), () => _wrongPitch = ((pitch % 12) + 12) % 12);
        }
    }

    /// <summary>Ein Tonname: Die Schreibweise zählt.</summary>
    private void AnswerName(SpelledNote note)
    {
        if (_task is { } task && !IsComplete)
        {
            ClearWrong();
            Take(task.IndexOf(note), () => (_wrongPitch, _wrongName) = (note.Pitch, note));
        }
    }

    /// <summary>Eine Note im System: Die Schreibweise zählt; richtige bleiben stehen, eine falsche bis zur nächsten.</summary>
    private void AnswerStaff(WrittenNote note)
    {
        if (_task is not { } task || IsComplete)
        {
            return;
        }

        ClearWrong();
        var index = task.IndexOf(note.Spelled);
        if (index >= 0 && !_written.Exists(other => other.Step == note.Step))
        {
            _written.Add(note);
        }

        Take(index, () => (_wrongPitch, _wrongName, _wrongNote) = (note.Spelled.Pitch, note.Spelled, note));
    }

    /// <summary>Ein Akkordton ist gefunden, oder (bei −1) ein falscher Ton ist da.</summary>
    private void Take(int index, Action wrong)
    {
        if (index < 0)
        {
            wrong();
            _hadWrong = true;
        }
        else
        {
            _found[index] = true;
        }

        Show();
        Answered?.Invoke(this, EventArgs.Empty);
    }

    private void ClearWrong()
    {
        _wrongPitch = null;
        _wrongName = null;
        _wrongNote = null;
    }

    private void Show()
    {
        if (_task is not { } task)
        {
            return;
        }

        var naming = _translator.NoteNaming;
        var flatSixth = _rootGenerator.FlatSixth;
        PromptText = _setup.Input.Prompt("chords", _translator);
        TaskText = task.Symbol(naming);
        ChordName = _translator.Get(ChordSelection.NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(task.Kind.ToString()));
        Fields = [.. task.Tones.Select((tone, index) => new ChordToneField(tone.Degree, _found[index] ? task.ToneName(index, naming, flatSixth) : "", _found[index]))];
        TranspositionText = Input.TranspositionText;

        var complete = IsComplete;
        IsCorrect = complete && !_hadWrong;
        IsWrong = _wrongPitch is not null || (complete && _hadWrong);
        IsWaiting = !IsCorrect && !IsWrong;
        ResultText = _wrongPitch is { } wrong
            ? _translator.Format("exercises.chords.wrong", new Dictionary<string, object?> { ["note"] = _wrongName?.Name(naming) ?? Input.PitchName(wrong) })
            : complete ? _translator.Get(_hadWrong ? "practice.chords.again" : "exercises.chords.solved")
            : "";

        var found = Enumerable.Range(0, task.Tones.Count).Where(index => _found[index]).ToList();
        Pads.Names.Label(naming);
        Pads.Mark(
            [.. found.Select(index => task.Tones[index].Note.Pitch)],
            [.. found.Select(index => task.SimpleTone(index, flatSixth))],
            _wrongPitch,
            _wrongName);
        Pads.Staff.Show(
            [
                .. _written.Select(note => new StaffNote(note, NoteMark.Correct)),
                .. _wrongNote is { } wrongNote ? [new StaffNote(wrongNote, NoteMark.Wrong)] : Array.Empty<StaffNote>(),
            ],
            open: !complete);
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth) && _task is { } task)
        {
            _task = ChordTask.Create(task.Root.Pitch, task.Kind, _rootGenerator.FlatSixth);
            Show();
        }
    }
}
