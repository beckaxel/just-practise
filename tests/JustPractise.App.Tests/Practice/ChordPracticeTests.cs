using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Practice;
using JustPractise.App.Tests.Exercises;
using JustPractise.App.Tests.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Practice;

public sealed class ChordPracticeTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly InstrumentScope _scope = new();
    private readonly ToneInput _microphone = new();
    private readonly SteppedTime _time = new();
    private readonly FakeTones _tones = new();
    private readonly FakeMidi _midi = new();
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly DataFileKeeper<AppSettings> _settings;

    public ChordPracticeTests()
    {
        _settings = new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private (PracticeViewModel Practice, ChordSetup Setup, ChordPractice Chords) Create()
    {
        var translator = new Translator(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("en-US"));
        var store = new ExerciseStore(_settings, _scope);
        var cards = new RootGeneratorViewModel(_settings, translator, new Random(1));
        var sound = new ExerciseSound(_settings, store, _memory, translator, _tones, _midi, _time);
        var input = new ExerciseInput(_settings, _memory, translator, new PitchTracker(_microphone, _time), _midi, sound);
        var setup = new ChordSetup(store, translator, cards);
        var chords = new ChordPractice(store, setup, translator, cards, sound, input, new Random(2));
        var practice = new PracticeViewModel(translator, store, _memory, input, [chords], _settings, _time);
        practice.SetShown(true);
        return (practice, setup, chords);
    }

    /// <summary>Nur Grundton C und nur diesen Akkord.</summary>
    private static void Choose(ChordSetup setup, ChordKind chord)
    {
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        setup.Roots.Circle.Keys.Single(root => root.Key == 0).ToggleCommand.Execute(null);
        setup.Chords.SelectNoneCommand.Execute(null);
        setup.Chords.Triads.Concat(setup.Chords.Sevenths).Single(choice => (ChordKind)choice.Value == chord).IsSelected = true;
    }

    private static void Tap(ChordPractice chords, int letter, int alter)
    {
        var note = new SpelledNote(letter, alter);
        chords.Pads.Names.All.Single(key => key.Note == note).TapCommand.Execute(note);
    }

    [Fact]
    public void SetsUpRootsAndChordsWithQuickChoices()
    {
        var (_, setup, _) = Create();
        Assert.Equal(5, setup.Chords.Triads.Count);
        Assert.Equal(8, setup.Chords.Sevenths.Count);

        setup.Chords.SelectMajorMinorCommand.Execute(null);
        Assert.True(setup.Chords.IsMajorMinor);
        Assert.Equal(24, setup.TaskCount);
        setup.Chords.SelectBasicSeventhsCommand.Execute(null);
        Assert.Equal((false, true), (setup.Chords.IsMajorMinor, setup.Chords.IsBasicSevenths));
        setup.Chords.SelectNoneCommand.Execute(null);
        Assert.False(setup.IsComplete);
        Assert.Equal("Wähle mindestens einen Akkord.", setup.MissingText);

        Choose(setup, ChordKind.MinorSeventh);
        Assert.Equal("Cm7: C E♭ G B", setup.ExampleText);
        Assert.Equal([ChordKind.MinorSeventh], Create().Setup.Chords.Selected);
    }

    [Fact]
    public void TheSetupAsksFirstForTheRootAndThenForTheChords()
    {
        var (practice, setup, chords) = Create();
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        Assert.Equal((true, "Schritt 1 von 2", "Wähle mindestens einen Grundton."), (setup.IsRootStep, practice.StepText, practice.CountText));
        Assert.False(practice.NextStepCommand.CanExecute(null));

        setup.Roots.Circle.Keys.Single(root => root.Key == 2).ToggleCommand.Execute(null);
        practice.NextStepCommand.Execute(null);
        Assert.Equal((false, "5 Aufgaben"), (setup.IsRootStep, practice.CountText));
        practice.StartCommand.Execute(null);
        Assert.StartsWith("D", chords.TaskText, StringComparison.Ordinal);

        // Die eigene Wahl bleibt gemerkt.
        practice.ChangeSetupCommand.Execute(null);
        Choose(setup, ChordKind.Minor);
        var again = Create().Setup;
        Assert.Equal("C · m", again.Summary);
    }

    [Fact]
    public void AllNotesWithoutAMistakeSolveTheChord()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        practice.StartCommand.Execute(null);
        Assert.Equal("Cm", chords.TaskText);
        Assert.Equal(["1", "♭3", "5"], chords.Fields.Select(field => field.Degree));

        chords.Pads.PlayKeyCommand.Execute(19); // G in der zweiten Oktave
        Assert.Equal([false, false, true], chords.Fields.Select(field => field.IsFound));
        Assert.Equal("G", chords.Fields[2].Name);
        Assert.True(chords.IsWaiting);

        Tap(chords, 2, -1);
        Tap(chords, 0, 0);
        Assert.True(chords.IsCorrect);
        Assert.True(chords.IsSolved);
        Assert.Equal("Richtig", chords.ResultText);
        Assert.Equal([7, 3, 0], chords.Pads.CorrectKeys!.Order().Reverse());
        Assert.Equal(3, chords.Pads.Names.All.Count(key => key.IsCorrect));
    }

    [Fact]
    public void AWrongNoteIsMarkedAndTheChordComesAgain()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null); // dazu G: zwei Aufgaben
        practice.StartCommand.Execute(null);
        var first = chords.TaskText;
        var minorThird = first == "Cm" ? (2, -1) : (6, -1); // E♭ bzw. B (H♭)

        Tap(chords, minorThird.Item1 - 1, 1); // D♯ bzw. A♯: klingt gleich, ist aber falsch geschrieben
        Assert.True(chords.IsWrong);
        Assert.Contains("gehört nicht dazu", chords.ResultText, StringComparison.Ordinal);
        Assert.Single(chords.Pads.Names.All, key => key.IsWrong);

        Tap(chords, minorThird.Item1, minorThird.Item2); // der nächste Tipp nimmt die Markierung weg
        Assert.DoesNotContain(chords.Pads.Names.All, key => key.IsWrong);
        Assert.True(chords.IsWaiting);

        foreach (var tone in IntervalNotes(first))
        {
            Tap(chords, tone.Letter, tone.Alter);
        }

        Assert.True(chords.IsWrong);
        Assert.False(chords.IsSolved);
        Assert.Contains("noch einmal", chords.ResultText, StringComparison.Ordinal);

        practice.NextCommand.Execute(null);
        Assert.NotEqual(first, chords.TaskText);
        Assert.Equal(("0 richtig", "1 falsch"), (practice.RightText, practice.WrongText));
        practice.NextCommand.Execute(null);
        Assert.Equal((true, "1 falsch", "1 übersprungen"), (practice.IsRoundOver, practice.WrongText, practice.SkippedText));
        practice.NextCommand.Execute(null);
        Assert.Equal(first, chords.TaskText); // am Ende noch einmal
    }

    [Fact]
    public void TheStaffStacksTheChordAndKeepsAWrongNoteUntilTheNextTap()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Sus4); // C F G
        practice.StartCommand.Execute(null);
        var staff = chords.Pads.Staff;

        staff.TapCommand.Execute(28 + 3); // F4
        staff.TapCommand.Execute(28 + 1); // D4: falsch
        Assert.Equal([new StaffNote(new WrittenNote(31, 0), NoteMark.Correct), new StaffNote(new WrittenNote(29, 0), NoteMark.Wrong)], staff.Notes);

        staff.TapCommand.Execute(28 + 4); // G4, eine Sekunde über dem F
        Assert.Equal([new StaffNote(new WrittenNote(31, 0), NoteMark.Correct), new StaffNote(new WrittenNote(32, 0), NoteMark.Correct)], staff.Notes);
        Assert.True(staff.IsOpen);

        staff.TapCommand.Execute(35); // C5
        Assert.Equal(3, staff.Notes.Count);
        Assert.False(staff.IsOpen);
        Assert.False(chords.IsSolved);
        Assert.Equal(4, _tones.Played.Count); // jede Note klingt
    }

    [Fact]
    public void LooksBackAtChordsAndShowsThemOnEveryInput()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null); // zwei Aufgaben
        practice.StartCommand.Execute(null);
        var first = chords.TaskText;
        var root = first == "Cm" ? 0 : 7;
        chords.Pads.PlayKeyCommand.Execute(root + 1); // falsch
        Assert.Equal(NoteMark.Wrong, Assert.Single(chords.Pads.Staff.Notes).Mark);
        Assert.Single(chords.Pads.Names.All, key => key.IsWrong);
        foreach (var key in new[] { root + 7, root, root + 3 })
        {
            chords.Pads.PlayKeyCommand.Execute(key);
        }

        // Auf der Klaviatur gespielt, im Notensystem als Akkord übereinander.
        var notes = chords.Pads.Staff.Notes;
        Assert.Equal(IntervalNotes(first), notes.Select(item => item.Note.Spelled));
        Assert.Equal([0, 2, 4], notes.Select(item => item.Note.Step - notes[0].Note.Step));
        practice.Next();
        Assert.Empty(chords.Pads.Staff.Notes);
        Tap(chords, 4, 0); // G gehört zu beiden

        practice.LookBackCommand.Execute(null);
        Assert.Equal((first, true, "Rückblick"), (chords.TaskText, chords.IsWrong, practice.ProgressText));
        Assert.Equal(notes, chords.Pads.Staff.Notes);
        Tap(chords, 4, 0);
        Assert.Equal(("0 richtig", "1 falsch"), (practice.RightText, practice.WrongText));

        practice.Next(); // die angefangene Aufgabe ist noch, wie sie war
        Assert.NotEqual(first, chords.TaskText);
        Assert.Single(chords.Fields, field => field.IsFound);
        Assert.Equal("Aufgabe 2 von 2", practice.ProgressText);
    }

    [Fact]
    public void GoesOnByItselfOnceAllNotesAreThere()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null); // zwei Aufgaben
        practice.StartCommand.Execute(null);
        var notes = IntervalNotes(chords.TaskText).ToList();
        Tap(chords, notes[0].Letter, notes[0].Alter);
        Tap(chords, notes[1].Letter, notes[1].Alter);
        Wait(10);
        Assert.Equal("Aufgabe 1 von 2", practice.ProgressText); // noch fehlt einer
        Tap(chords, notes[2].Letter, notes[2].Alter);
        Wait(1.9);
        Assert.True(chords.IsCorrect);
        Wait(0.2);
        Assert.Equal("Aufgabe 2 von 2", practice.ProgressText);

        void Wait(double seconds)
        {
            _time.Advance(TimeSpan.FromSeconds(seconds));
            practice.Tick();
        }
    }

    [Fact]
    public void PlaysTheRootOrTheChordInSequenceOrTogether()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.MinorSeventh);
        Assert.Equal(
            ["Nur Grundton", "Akkordtöne nacheinander", "Akkordtöne gleichzeitig"],
            setup.Sound.Modes.Options.Select(option => option.Title));
        Assert.Equal((TaskSound.InSequence, false), (setup.Sound.Value, setup.Sound.IsAutomatic));
        practice.StartCommand.Execute(null);
        Assert.Empty(_tones.Played);

        chords.PlaySoundCommand.Execute(null);
        for (var count = 1; count <= 4; count++)
        {
            practice.Tick();
            Assert.Equal(count, _tones.Played.Count);
            _time.Advance(TimeSpan.FromSeconds(0.61));
        }

        practice.Tick();
        Assert.Equal(4, _tones.Played.Count);
        Assert.Equal(_tones.Played.Order(), _tones.Played);
        practice.PlayTarget();
        Assert.Equal(_tones.Played.Take(4), _tones.Played.Skip(4));

        // Umschalten klingt nicht; von selbst erst bei der nächsten Aufgabe. Ein anderer Ton beendet die Folge.
        _tones.Played.Clear();
        setup.Sound.IsAutomatic = true;
        Assert.Empty(_tones.Played);
        practice.StartCommand.Execute(null);
        Assert.Single(_tones.Played);
        chords.Pads.PlayKeyCommand.Execute(0);
        _time.Advance(TimeSpan.FromSeconds(5));
        practice.Tick();
        Assert.Equal(2, _tones.Played.Count);

        setup.Sound.Modes.Options[2].SelectCommand.Execute(null);
        practice.StartCommand.Execute(null);
        Assert.Equal(6, _tones.Played.Count);
        var again = Create().Setup.Sound;
        Assert.Equal((TaskSound.Together, true), (again.Value, again.IsAutomatic));
    }

    [Fact]
    public void NoteNamesSoundAsHighAsInThePlayedChord()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null);
        practice.StartCommand.Execute(null);
        practice.PlayTarget();
        foreach (var tone in IntervalNotes("Gm"))
        {
            Tap(chords, tone.Letter, tone.Alter);
        }

        Assert.Equal(6, _tones.Played.Count);
        Assert.Equal(_tones.Played.Take(3), _tones.Played.Skip(3));
    }

    private static IEnumerable<SpelledNote> IntervalNotes(string chord) =>
        ChordTask.Create(chord == "Cm" ? 0 : 7, ChordKind.Minor, false).Tones.Select(tone => tone.Note);
}
