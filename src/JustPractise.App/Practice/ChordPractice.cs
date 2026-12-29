using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Akkordübung: Sie nennt einen Akkord, man spielt alle seine Töne, zusammen oder nacheinander, in jeder Oktave
/// und Reihenfolge, über das Mikrofon, ein MIDI-Gerät oder die Klaviertastatur, oder man tippt sie als Tonnamen oder
/// Noten an; dann zählt auch, wie sie geschrieben sind. Welche und wie viele Töne es sind, sagt sie nicht. Gelöst ist
/// der Akkord, wenn alle Töne da sind. Der erste falsche beendet die Aufgabe: Die Übung zeigt, was richtig gewesen wäre,
/// und der Akkord kommt am Ende noch einmal dran.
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
    /// <param name="Wrong">der falsche Ton, der die Aufgabe beendet hat</param>
    /// <param name="WasWrong">sie war falsch, aber nach einer Unterbrechung ist der falsche Ton nicht mehr bekannt</param>
    private sealed record Entry(ChordTask Task, IReadOnlyList<bool> Found, IReadOnlyList<WrittenNote> Written, WrongTone? Wrong = null, bool WasWrong = false)
    {
        /// <summary>Ein Ton war falsch.</summary>
        public bool IsWrong => Wrong is not null || WasWrong;

        /// <summary>Alle Töne sind da, und keiner war falsch.</summary>
        public bool IsSolved => !IsWrong && Found.All(found => found);

        /// <summary>Gelöst oder falsch: Jetzt zählt kein Ton mehr.</summary>
        public bool IsComplete => IsWrong || IsSolved;
    }

    /// <summary>Ein falscher Ton: gespielt nur die Tonhöhe, als Tonname auch die Schreibweise, als Note auch die Lage.</summary>
    private sealed record WrongTone(int Pitch, SpelledNote? Name = null, WrittenNote? Note = null);

    /// <summary>Die Aufgabe, die zu sehen ist: die, die dran ist, oder eine frühere.</summary>
    private Entry? Shown => _history.Shown;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    public ChordPractice(
        ExerciseStore store,
        ChordSetup setup,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        ExerciseInput input,
        ClefChoice clefs,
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
        Pads = new AnswerPads(setup.Input, clefs, sound, input, Answer, AnswerName, AnswerStaff, KeyOf);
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
        Pads.Staff.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StaffPad.Clef))
            {
                Show(); // dieselben Töne, im anderen Schlüssel an anderer Stelle
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
    }

    public ExerciseKind Kind => ExerciseKind.Chords;

    public IPracticeSetup Setup => _setup;

    public ChordSetup Options => _setup;

    public OptionList Inputs => _setup.Input.Options;

    /// <summary>Die Töne zum Anhören.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Mikrofon und MIDI.</summary>
    public ExerciseInput Input { get; }

    /// <summary>Klaviertastatur, Tonnamen und Notensystem zum Antippen.</summary>
    public AnswerPads Pads { get; }

    /// <summary>Das Akkordsymbol als einfacher Text, z. B. „F♯m7♭5“.</summary>
    [ObservableProperty]
    public partial string TaskText { get; private set; } = "";

    /// <summary>Der Name des Akkords, z. B. „halbverminderter Septakkord“.</summary>
    [ObservableProperty]
    public partial string ChordName { get; private set; } = "";

    /// <summary>Der Grundton des Akkordsymbols, z. B. „F♯“.</summary>
    [ObservableProperty]
    public partial string RootName { get; private set; } = "";

    /// <summary>Die Art des Akkords, für das Akkordsymbol.</summary>
    [ObservableProperty]
    public partial ChordKind Chord { get; private set; }

    /// <summary>Noch ist nichts zu melden: Die Übung wartet auf Töne.</summary>
    [ObservableProperty]
    public partial bool IsWaiting { get; private set; } = true;

    /// <summary>Alle Töne sind da, und keiner war falsch.</summary>
    [ObservableProperty]
    public partial bool IsCorrect { get; private set; }

    /// <summary>Ein Ton war falsch; die richtigen stehen da.</summary>
    [ObservableProperty]
    public partial bool IsWrong { get; private set; }

    /// <summary>„Richtig: C E♭ G“ oder „E gehört nicht dazu · richtig ist C E♭ G“.</summary>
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

    public bool IsSolved => _history.Current is { IsSolved: true };

    public bool IsAnswered => _history.Current is { IsComplete: true };

    /// <summary>Auch ein angefangener Akkord, bei dem noch Töne fehlen, gilt als übersprungen.</summary>
    public bool IsSkipped => !IsAnswered;

    public bool IsSounding => Sound.IsSounding;

    public int ShownPosition => _history.Position;

    public bool IsLookingBack => _history.IsLookingBack;

    public event EventHandler? Answered;

    public PracticeRun Run => _store.Value.Chords.Run;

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

    public void Look(int position)
    {
        if (_history.Look(position))
        {
            Sound.CancelFollowing();
            Pads.Clear();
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

    private void Save(PracticeRun run) =>
        _store.Update(all => all.Chords.Run == run ? all : all with { Chords = all.Chords with { Run = run } });

    /// <summary>Eine übersprungene Aufgabe, zu der man zurückgegangen ist, hat jetzt eine Antwort; der Durchlauf merkt es sich gleich.</summary>
    private void SaveSkipped(bool solved)
    {
        if (IsLookingBack)
        {
            Save(Run.AnswerSkipped(ShownPosition, solved));
        }
    }

    /// <summary>Merkt sich den Durchlauf und stellt die Aufgabe, die dran ist; nach der letzten bleibt sie stehen.</summary>
    private void Go(PracticeRun run)
    {
        Sound.CancelFollowing();
        Save(run);
        if (!run.IsOpen || !_history.Follow(run, Create))
        {
            return;
        }

        Pads.Clear();
        Input.Restart();
        Show();
        if (_setup.Sound.IsAutomatic)
        {
            PlaySound();
        }
    }

    /// <summary>Eine Aufgabe des Durchlaufs; nach einer Unterbrechung weiß er nur noch, ob sie richtig war, nicht die Antwort.</summary>
    private Entry? Create(string name, TaskOutcome outcome) =>
        ChordTask.FromFile(name, _rootGenerator.FlatSixth) is not { } task ? null
        : new Entry(task, [.. Enumerable.Repeat(outcome == TaskOutcome.Right, task.Tones.Count)], [], WasWrong: outcome == TaskOutcome.Wrong);

    /// <summary>Ein gespielter Ton oder eine Taste: zählt nur die Tonhöhe, in jeder Oktave.</summary>
    private void Answer(int pitch) => Take(task => task.IndexOf(pitch), new WrongTone(((pitch % 12) + 12) % 12));

    /// <summary>Ein Tonname: Die Schreibweise zählt.</summary>
    private void AnswerName(SpelledNote note) => Take(task => task.IndexOf(note), new WrongTone(note.Pitch, note));

    /// <summary>Eine Note im System: Die Schreibweise zählt; richtige bleiben stehen.</summary>
    private void AnswerStaff(WrittenNote note) => Take(task => task.IndexOf(note.Spelled), new WrongTone(note.Spelled.Pitch, note.Spelled, note), note);

    /// <summary>Ein Ton ist da: ein Akkordton, oder (Stelle −1) ein falscher. Danach zählt nichts mehr.</summary>
    private void Take(Func<ChordTask, int> indexOf, WrongTone wrong, WrittenNote? written = null)
    {
        if (Shown is not { IsComplete: false } entry)
        {
            return;
        }

        var index = indexOf(entry.Task);
        var answered = index < 0
            ? entry with { Wrong = wrong }
            : entry with
            {
                Found = [.. entry.Found.Select((found, i) => found || i == index)],
                Written = written is { } note && !entry.Written.Any(other => other.Step == note.Step) ? [.. entry.Written, note] : entry.Written,
            };
        _history.Replace(answered);
        if (answered.IsComplete)
        {
            SaveSkipped(answered.IsSolved);
        }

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
        RootName = task.Root.Name(naming);
        Chord = task.Kind;
        ChordName = _translator.Get(ChordSelection.NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(task.Kind.ToString()));
        TranspositionText = Input.TranspositionText;

        IsCorrect = entry.IsSolved;
        IsWrong = entry.IsWrong;
        IsWaiting = !entry.IsComplete;
        ResultText = Result(entry);

        // War ein Ton falsch, stehen alle richtigen da, sonst nur die, die schon gekommen sind.
        var all = Enumerable.Range(0, task.Tones.Count).ToList();
        var found = all.Where(index => entry.Found[index]).ToList();
        var shown = IsWrong ? all : found;
        SpelledNote? wrongName = entry.Wrong is { } tone ? tone.Name ?? Input.Spell(tone.Pitch) : null;
        Pads.Names.Label(naming);
        Pads.Mark(
            [.. shown.Select(index => task.Tones[index].Note.Pitch)],
            [.. shown.Select(index => task.SimpleTone(index, flatSixth))],
            entry.Wrong?.Pitch,
            wrongName);

        // Links, was eingegeben wurde; nach einem Fehler rechts daneben der ganze Akkord.
        var notes = found.Select(index => new StaffNote(NoteOf(entry, index), NoteMark.Correct)).ToList();
        if (wrongName is { } name)
        {
            notes.Add(new StaffNote(Pads.Staff.Fit(entry.Wrong?.Note ?? StaffPad.Near(Pads.Staff.MiddleStep, name)), NoteMark.Wrong));
            notes.AddRange(all.Select(index => new StaffNote(InChord(task, index), NoteMark.Correct, 1)));
        }
        else if (IsWrong)
        {
            notes.AddRange(all.Select(index => new StaffNote(InChord(task, index), NoteMark.Correct)));
        }

        Pads.Staff.Show(notes, open: !entry.IsComplete);
    }

    /// <summary>Wie die Aufgabe ausging, immer mit allen Tönen des Akkords; leer, solange sie offen ist.</summary>
    private string Result(Entry entry)
    {
        if (!entry.IsComplete)
        {
            return "";
        }

        // Geschützte Leerzeichen, damit der Akkord in schmalen Fenstern nicht umbricht.
        var naming = _translator.NoteNaming;
        var notes = string.Join("\u00A0", entry.Task.Tones.Select((_, index) => entry.Task.ToneName(index, naming, _rootGenerator.FlatSixth)));
        if (entry.Wrong is not { } wrong)
        {
            return _translator.Format(entry.IsWrong ? "practice.wasWrong" : "exercises.intervals.correct", new Dictionary<string, object?> { ["note"] = notes });
        }

        // Klingt der Ton wie ein richtiger, war nur die Schreibweise falsch.
        return _translator.Format(
            entry.Task.IndexOf(wrong.Pitch) >= 0 ? "practice.intervals.soundsAlike" : "practice.chords.wrong",
            new Dictionary<string, object?> { ["played"] = wrong.Name?.Name(naming) ?? Input.PitchName(wrong.Pitch), ["note"] = notes });
    }

    /// <summary>
    /// Wo ein gefundener Ton im System steht: wo er gesetzt wurde, sonst, z. B. auf der Klaviatur gespielt, in mittlerer
    /// Lage über dem Grundton.
    /// </summary>
    private WrittenNote NoteOf(Entry entry, int index)
    {
        var note = entry.Task.Tones[index].Note;
        foreach (var written in entry.Written)
        {
            if (written.Spelled.Pitch == note.Pitch)
            {
                return Pads.Staff.Fit(written);
            }
        }

        return InChord(entry.Task, index);
    }

    /// <summary>Wo ein Akkordton steht, wenn der ganze Akkord in mittlerer Lage über dem Grundton steht.</summary>
    private WrittenNote InChord(ChordTask task, int index)
    {
        var note = task.Tones[index].Note;
        var root = StaffPad.Near(Pads.Staff.MiddleStep, task.Root);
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
