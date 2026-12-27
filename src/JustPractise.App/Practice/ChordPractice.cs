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
    private readonly PracticeHistory<Entry> _history = new();

    /// <summary>Eine Aufgabe und was dazu schon gespielt ist.</summary>
    /// <param name="Found">je Akkordton, ob er da ist</param>
    /// <param name="Written">die richtigen Noten, die im System gesetzt wurden, dort, wo sie stehen</param>
    /// <param name="HadWrong">Irgendwann war ein Ton falsch; die Aufgabe kommt noch einmal.</param>
    /// <param name="Wrong">der falsche Ton, der gerade dasteht, bis zum nächsten</param>
    private sealed record Entry(ChordTask Task, IReadOnlyList<bool> Found, IReadOnlyList<WrittenNote> Written, bool HadWrong = false, WrongTone? Wrong = null)
    {
        /// <summary>Alle Töne sind da, ob mit oder ohne Fehler.</summary>
        public bool IsComplete => Found.All(found => found);
    }

    /// <summary>Ein falscher Ton: gespielt nur die Tonhöhe, als Tonname auch die Schreibweise, als Note auch die Lage.</summary>
    private sealed record WrongTone(int Pitch, SpelledNote? Name = null, WrittenNote? Note = null);

    /// <summary>Die Aufgabe, die zu sehen ist; beim Nachsehen eine frühere.</summary>
    private Entry? Shown => _history.Shown;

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

    public bool IsSolved => _history.Current is { IsComplete: true, HadWrong: false };

    public bool IsAnswered => _history.Current is { IsComplete: true };

    /// <summary>War schon ein Ton falsch, zählt die Aufgabe als falsch, auch wenn noch welche fehlen.</summary>
    public bool IsSkipped => _history.Current is not { IsComplete: true } and not { HadWrong: true };

    public bool IsSounding => Sound.IsSounding;

    public bool CanLookBack => _history.CanLookBack;

    public bool IsLookingBack => _history.IsLookingBack;

    public event EventHandler? Answered;

    public PracticeRun Run => _store.Value.Chords.Run;

    public bool CanResume => _setup.IsComplete && Run.CanResume(_setup.Tasks);

    public void Begin()
    {
        _history.Clear();
        Go(PracticeRun.Shuffle(_setup.Tasks, _random));
    }

    public void GoOn()
    {
        _history.Clear();
        Go(Run);
    }

    public void LookBack() => Look(-1);

    public void LookForward() => Look(1);

    private void Look(int direction)
    {
        if (_history.Look(direction))
        {
            Sound.CancelFollowing();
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
    public void PlayRoot() => Play(TaskSound.Root);

    /// <summary>Spielt alle Töne des Akkords zugleich, auch schon vorher.</summary>
    public void PlayTarget() => Play(TaskSound.Together);

    /// <summary>Spielt, was im Dropdown neben dem Knopf gewählt ist.</summary>
    [RelayCommand]
    private void PlaySound() => Play(_setup.Sound.Value);

    private void Play(TaskSound sound)
    {
        if (Shown?.Task is not { } task)
        {
            return;
        }

        int[] steps = [.. Chords.Steps(task.Kind).Select(step => step.Semitones)];
        switch (sound)
        {
            case TaskSound.Root:
                Sound.Play(task.Root.Pitch, 0);
                break;
            case TaskSound.InSequence:
                Sound.PlayInSequence(task.Root.Pitch, steps);
                break;
            default:
                Sound.Play(task.Root.Pitch, steps);
                break;
        }
    }

    /// <summary>Ein Tonname hat keine Oktave: Er klingt über dem Grundton, so hoch wie im vorgespielten Akkord.</summary>
    private int KeyOf(SpelledNote note) =>
        Shown?.Task is { } task && note.Pitch < task.Root.Pitch ? note.Pitch + 12 : note.Pitch;

    public void Tick()
    {
        Sound.Tick(); // vor dem Mikrofon, damit es den folgenden Ton nicht hört
        Input.Read(Answer);
    }

    public void Pause() => Sound.CancelFollowing();

    public void OnTranspositionChanged() => Show();

    /// <summary>Merkt sich den Durchlauf und stellt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        Sound.CancelFollowing();
        _store.Update(all => all.Chords.Run == run ? all : all with { Chords = all.Chords with { Run = run } });
        if (!run.IsOpen || ChordTask.FromFile(run.Current, _rootGenerator.FlatSixth) is not { } task)
        {
            return;
        }

        _history.Add(new Entry(task, new bool[task.Tones.Count], []), keepsLast: IsAnswered);
        Pads.Clear();
        Input.Restart();
        Show();
        if (_setup.Sound.IsAutomatic)
        {
            PlaySound();
        }
    }

    /// <summary>Ein gespielter Ton oder eine Taste: zählt nur die Tonhöhe, in jeder Oktave.</summary>
    private void Answer(int pitch) => Take(task => task.IndexOf(pitch), new WrongTone(((pitch % 12) + 12) % 12));

    /// <summary>Ein Tonname: Die Schreibweise zählt.</summary>
    private void AnswerName(SpelledNote note) => Take(task => task.IndexOf(note), new WrongTone(note.Pitch, note));

    /// <summary>Eine Note im System: Die Schreibweise zählt; richtige bleiben stehen, eine falsche bis zur nächsten.</summary>
    private void AnswerStaff(WrittenNote note) => Take(task => task.IndexOf(note.Spelled), new WrongTone(note.Spelled.Pitch, note.Spelled, note), note);

    /// <summary>Ein Ton ist da: ein Akkordton, oder (Stelle −1) ein falscher. Beim Nachsehen und nach dem letzten zählt nichts mehr.</summary>
    private void Take(Func<ChordTask, int> indexOf, WrongTone wrong, WrittenNote? written = null)
    {
        if (Shown is not { IsComplete: false } entry || IsLookingBack)
        {
            return;
        }

        var index = indexOf(entry.Task);
        _history.Replace(index < 0
            ? entry with { HadWrong = true, Wrong = wrong }
            : entry with
            {
                Found = [.. entry.Found.Select((found, i) => found || i == index)],
                Written = written is { } note && !entry.Written.Any(other => other.Step == note.Step) ? [.. entry.Written, note] : entry.Written,
                Wrong = null,
            });
        Show();
        Answered?.Invoke(this, EventArgs.Empty);
    }

    private void Show()
    {
        if (Shown is not { } entry)
        {
            return;
        }

        var task = entry.Task;
        var naming = _translator.NoteNaming;
        var flatSixth = _rootGenerator.FlatSixth;
        PromptText = _setup.Input.Prompt("chords", _translator);
        TaskText = task.Symbol(naming);
        ChordName = _translator.Get(ChordSelection.NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(task.Kind.ToString()));
        Fields = [.. task.Tones.Select((tone, index) => new ChordToneField(tone.Degree, entry.Found[index] ? task.ToneName(index, naming, flatSixth) : "", entry.Found[index]))];
        TranspositionText = Input.TranspositionText;

        var complete = entry.IsComplete;
        IsCorrect = complete && !entry.HadWrong;
        IsWrong = entry.Wrong is not null || (complete && entry.HadWrong);
        IsWaiting = !IsCorrect && !IsWrong;
        ResultText = entry.Wrong is { } wrong
            ? _translator.Format("exercises.chords.wrong", new Dictionary<string, object?> { ["note"] = wrong.Name?.Name(naming) ?? Input.PitchName(wrong.Pitch) })
            : complete ? _translator.Get(entry.HadWrong ? "practice.chords.again" : "exercises.chords.solved")
            : "";

        var found = Enumerable.Range(0, task.Tones.Count).Where(index => entry.Found[index]).ToList();
        SpelledNote? wrongName = entry.Wrong is { } tone ? tone.Name ?? Input.Spell(tone.Pitch) : null;
        Pads.Names.Label(naming);
        Pads.Mark(
            [.. found.Select(index => task.Tones[index].Note.Pitch)],
            [.. found.Select(index => task.SimpleTone(index, flatSixth))],
            entry.Wrong?.Pitch,
            wrongName);
        Pads.Staff.Show(
            [
                .. found.Select(index => new StaffNote(NoteOf(entry, index), NoteMark.Correct)),
                .. wrongName is { } name ? [new StaffNote(entry.Wrong?.Note ?? StaffPad.Near(StaffPad.MiddleStep, name), NoteMark.Wrong)] : Array.Empty<StaffNote>(),
            ],
            open: !complete);
    }

    /// <summary>
    /// Wo ein gefundener Ton im System steht: wo er gesetzt wurde, sonst, z. B. auf der Klaviatur gespielt, in mittlerer
    /// Lage über dem Grundton.
    /// </summary>
    private static WrittenNote NoteOf(Entry entry, int index)
    {
        var note = entry.Task.Tones[index].Note;
        foreach (var written in entry.Written)
        {
            if (written.Spelled.Pitch == note.Pitch)
            {
                return written;
            }
        }

        var root = StaffPad.Near(StaffPad.MiddleStep, entry.Task.Root);
        return new WrittenNote(root.Step + ((note.Letter - root.Letter + 7) % 7), note.Alter);
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            _history.Change(entry => entry with { Task = ChordTask.Create(entry.Task.Root.Pitch, entry.Task.Kind, _rootGenerator.FlatSixth) });
            Show();
        }
    }
}
