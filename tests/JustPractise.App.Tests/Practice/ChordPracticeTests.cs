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
using JustPractise.Core.Instruments;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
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
        var chords = new ChordPractice(store, setup, translator, cards, sound, input, new ClefChoice(store, _scope, translator), new Random(2));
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
        Assert.Equal(24, setup.Tasks.Count);
        setup.Chords.SelectBasicSeventhsCommand.Execute(null);
        Assert.Equal((false, true), (setup.Chords.IsMajorMinor, setup.Chords.IsBasicSevenths));
        setup.Chords.SelectNoneCommand.Execute(null);
        Assert.False(setup.IsComplete);
        Assert.Equal("Wähle mindestens einen Akkord.", setup.MissingText);

        Choose(setup, ChordKind.MinorSeventh);
        Assert.Equal([ChordKind.MinorSeventh], Create().Setup.Chords.Selected);
    }

    [Fact]
    public void TheSetupAsksFirstForTheRootAndThenForTheChords()
    {
        var (practice, setup, chords) = Create();
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        Assert.Equal(["Grundton", "Akkorde"], practice.Tabs.Select(tab => tab.Title));
        Assert.Equal((true, "Wähle mindestens einen Grundton."), (setup.IsRootStep, practice.CountText));
        Assert.False(practice.StartCommand.CanExecute(null));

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
    public void ResumingBringsBackTheChordsOfTheRun()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null);
        practice.StartCommand.Execute(null);
        practice.Next();
        var (summary, run) = (setup.Summary, chords.Run);

        practice.ChangeSetupCommand.Execute(null);
        Choose(setup, ChordKind.MinorSeventh);
        practice.ResumeCommand.Execute(null);
        Assert.Equal((summary, true), (setup.Summary, run == chords.Run));
    }

    [Fact]
    public void AllNotesWithoutAMistakeSolveTheChord()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        practice.StartCommand.Execute(null);
        Assert.Equal("Cm", chords.TaskText);
        Assert.Equal(("C", ChordKind.Minor), (chords.RootName, chords.Chord));

        chords.Pads.PlayKeyCommand.Execute(19); // G in der zweiten Oktave
        Assert.Equal([7], chords.Pads.CorrectKeys);
        Assert.True(chords.IsWaiting);

        Tap(chords, 2, -1);
        Tap(chords, 0, 0);
        Assert.True(chords.IsCorrect);
        Assert.True(chords.IsSolved);
        Assert.Equal("Richtig: C E♭ G", chords.ResultText.Replace('\u00A0', ' '));
        Assert.Equal([7, 3, 0], chords.Pads.CorrectKeys!.Order().Reverse());
        Assert.Equal(3, chords.Pads.Names.All.Count(key => key.IsCorrect));
    }

    [Fact]
    public void AWrongNoteEndsTheTaskShowsTheAnswerAndTheChordComesAgain()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null); // dazu G: zwei Aufgaben
        practice.StartCommand.Execute(null);
        var first = chords.TaskText;
        var root = first == "Cm" ? 0 : 7;
        var notes = first == "Cm" ? "C E♭ G" : "G B D"; // deutsch heißt H♭ B

        chords.Pads.PlayKeyCommand.Execute(root);
        Assert.True(chords.IsWaiting);
        chords.Pads.PlayKeyCommand.Execute(root + 1);
        Assert.Equal((true, true, false, false), (chords.IsWrong, chords.IsAnswered, chords.IsSolved, chords.IsSkipped));
        Assert.EndsWith($"gehört nicht dazu · richtig ist {notes}", chords.ResultText.Replace('\u00A0', ' '), StringComparison.Ordinal);
        Assert.Equal(3, chords.Pads.CorrectKeys!.Count);
        Assert.Equal(root + 1, chords.Pads.WrongKey);
        Assert.Equal(3, chords.Pads.Names.All.Count(key => key.IsCorrect));
        Assert.Single(chords.Pads.Names.All, key => key.IsWrong);

        var result = chords.ResultText;
        chords.Pads.PlayKeyCommand.Execute(root + 7); // zählt nicht mehr
        Assert.Equal(result, chords.ResultText);
        Assert.Equal(("0 richtig", "1 falsch"), (practice.RightText, practice.WrongText));

        _time.Advance(TimeSpan.FromSeconds(2.1));
        practice.Tick(); // auch nach einem Fehler geht es von selbst weiter
        Assert.NotEqual(first, chords.TaskText);
        Assert.True(chords.IsWaiting);

        chords.Pads.PlayKeyCommand.Execute(7); // G gehört zu beiden; angefangen, aber nicht fertig
        practice.NextCommand.Execute(null);
        Assert.Equal((true, "1 falsch", "1 übersprungen"), (practice.IsRoundOver, practice.WrongText, practice.SkippedText));
        practice.NextCommand.Execute(null);
        Assert.Equal("Wiederholung: Aufgabe 1 von 2", practice.ProgressText);
    }

    [Fact]
    public void ANoteThatOnlySoundsRightIsWrongToo()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        practice.StartCommand.Execute(null);
        Tap(chords, 1, 1);
        Assert.Equal((true, "D♯ klingt gleich · richtig ist C E♭ G"), (chords.IsWrong, chords.ResultText.Replace('\u00A0', ' ')));
    }

    [Fact]
    public void TheStaffStacksTheChordAndShowsTheRightOneBesideAWrongNote()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Sus4); // C F G
        practice.StartCommand.Execute(null);
        var staff = chords.Pads.Staff;

        staff.TapCommand.Execute(28 + 3); // F4
        Assert.Equal([new StaffNote(new WrittenNote(31, 0), NoteMark.Correct)], staff.Notes);
        Assert.True(staff.IsOpen);

        staff.TapCommand.Execute(28 + 1); // D4: falsch
        Assert.False(staff.IsOpen);
        Assert.Equal(
            [new StaffNote(new WrittenNote(31, 0), NoteMark.Correct), new StaffNote(new WrittenNote(29, 0), NoteMark.Wrong)],
            staff.Notes.Where(note => note.Column == 0));
        Assert.Equal(["C", "F", "G"], staff.Notes.Where(note => note.Column == 1).Select(note => note.Note.Spelled.Name(NoteNaming.German)));
        Assert.All(staff.Notes.Where(note => note.Column == 1), note => Assert.Equal(NoteMark.Correct, note.Mark));
    }

    [Fact]
    public void AnAccidentalCountsOnlyForTheNextNote()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor); // C E♭ G
        practice.StartCommand.Execute(null);
        var staff = chords.Pads.Staff;

        staff.ChooseCommand.Execute(-1);
        Assert.True(staff.IsFlat);
        staff.TapCommand.Execute(30); // E♭
        Assert.Equal((false, 0), (staff.IsFlat, staff.Accidental));
        staff.TapCommand.Execute(32); // G ohne Vorzeichen
        Assert.Equal([-1, 0], staff.Notes.Select(note => note.Note.Alter));

        // Noch einmal gewählt, ist es wieder weg; das gilt auch für einen Entwurf, und nach „OK“ ist keines mehr gewählt.
        staff.ChooseCommand.Execute(1);
        staff.ChooseCommand.Execute(1);
        Assert.Equal(0, staff.Accidental);
        staff.TouchCommand.Execute(28);
        staff.ChooseCommand.Execute(1);
        Assert.Equal(new WrittenNote(28, 1), staff.Draft);
        staff.ChooseCommand.Execute(1);
        Assert.Equal(new WrittenNote(28, 0), staff.Draft);
        staff.ConfirmCommand.Execute(null);
        Assert.Equal((true, 0), (chords.IsSolved, staff.Accidental));
    }

    [Fact]
    public void TheClefMovesTheNotesAndIsRememberedForTheInstrument()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor); // C E♭ G
        practice.StartCommand.Execute(null);
        var staff = chords.Pads.Staff;
        Assert.Equal((Clef.Treble, "Violinschlüssel"), (staff.Clef, chords.Pads.Clefs.Options.CurrentText));
        staff.TapCommand.Execute(staff.HighestStep - 1); // C6
        Assert.Equal(42, Assert.Single(staff.Notes).Note.Step);

        // Mittendrin gewechselt: derselbe Ton, eine Oktave tiefer, wo er in dieses System passt.
        staff.TouchCommand.Execute(staff.HighestStep);
        chords.Pads.Clefs.Options.Choose((int)Clef.Bass);
        Assert.Equal((Clef.Bass, 29, 20, 38), (staff.Clef, staff.MiddleStep, staff.LowestStep, staff.HighestStep));
        Assert.Equal((35, 36), (Assert.Single(staff.Notes).Note.Step, staff.Draft!.Value.Step));
        Assert.True(chords.IsWaiting);

        // Der ganze Akkord passt in mittlerer Lage in jedes System.
        chords.Pads.PlayKeyCommand.Execute(1);
        Assert.All(staff.Notes, note => Assert.InRange(note.Note.Step, staff.LowestStep, staff.HighestStep));

        Assert.Equal(Clef.Bass, Create().Chords.Pads.Staff.Clef);
        _scope.Instrument = "other"; // eigenes Instrument, eigener Schlüssel
        Assert.Equal(Clef.Treble, staff.Clef);
        _scope.Range = new NoteRange(36, 81); // ein Cello
        Assert.Equal(Clef.Bass, staff.Clef);
        _scope.Template = "viola";
        Assert.Equal(Clef.Alto, staff.Clef);
    }

    [Fact]
    public void WithoutAutoPlayTheAnswerStaysUntilTheNextTap()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null); // zwei Aufgaben
        var translator = new Translator(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("en-US"));
        var choice = new AnswerTimeChoice(_settings, translator); // im Einstellungsfenster
        Assert.True(choice.IsAutoPlay);
        choice.IsAutoPlay = false;
        practice.StartCommand.Execute(null);
        chords.Pads.PlayKeyCommand.Execute(6); // gehört zu keinem
        Wait(10);
        Assert.Equal(("Aufgabe 1 von 2", true), (practice.ProgressText, chords.IsWrong));
        Assert.False(new AnswerTimeChoice(_settings, translator).IsAutoPlay); // bleibt gemerkt, für alle Übungen

        // Wieder eingeschaltet, geht es weiter: Die Zeit ist schon um.
        choice.IsAutoPlay = true;
        Assert.Null(_settings.Value.AutoPlay);
        Wait(0);
        Assert.Equal("Aufgabe 2 von 2", practice.ProgressText);

        void Wait(double seconds)
        {
            _time.Advance(TimeSpan.FromSeconds(seconds));
            practice.Tick();
        }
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
        Assert.Single(chords.Pads.Names.All, key => key.IsWrong);

        // Auf der Klaviatur gespielt; im Notensystem steht der falsche Ton und daneben der Akkord übereinander.
        var notes = chords.Pads.Staff.Notes;
        Assert.Equal(NoteMark.Wrong, Assert.Single(notes, item => item.Column == 0).Mark);
        var chord = notes.Where(item => item.Column == 1).ToList();
        Assert.Equal(IntervalNotes(first), chord.Select(item => item.Note.Spelled));
        Assert.Equal([0, 2, 4], chord.Select(item => item.Note.Step - chord[0].Note.Step));
        practice.Next();
        Assert.Empty(chords.Pads.Staff.Notes);
        Tap(chords, 4, 0); // G gehört zu beiden

        practice.LookBackCommand.Execute(null);
        Assert.Equal((first, true, "Rückblick: Aufgabe 1 von 2"), (chords.TaskText, chords.IsWrong, practice.ProgressText));
        Assert.Equal(notes, chords.Pads.Staff.Notes);
        Tap(chords, 4, 0);
        Assert.Equal(("0 richtig", "1 falsch"), (practice.RightText, practice.WrongText));

        practice.Next(); // die angefangene Aufgabe ist noch, wie sie war
        Assert.NotEqual(first, chords.TaskText);
        Assert.Equal([7], chords.Pads.CorrectKeys);
        Assert.Equal("Aufgabe 2 von 2", practice.ProgressText);
    }

    [Fact]
    public void ASkippedChordCanBeFinishedLaterAndIsKnownAfterABreak()
    {
        var (practice, setup, chords) = Create();
        Choose(setup, ChordKind.Minor);
        setup.Chords.Triads.Single(choice => choice.Value.Equals(ChordKind.Major)).IsSelected = true; // vier Aufgaben
        setup.Roots.Circle.Keys.Single(root => root.Key == 7).ToggleCommand.Execute(null);
        practice.StartCommand.Execute(null);
        var notes = IntervalNotes(chords.TaskText).ToList();
        Tap(chords, notes[0].Letter, notes[0].Alter);
        practice.Next(); // angefangen und übersprungen
        chords.Pads.PlayKeyCommand.Execute(1); // Des gehört zu keinem
        practice.Next();
        Assert.Equal(("1 falsch", "1 übersprungen"), (practice.WrongText, practice.SkippedText));

        practice.LookCommand.Execute(0);
        Assert.Equal((true, 1), (chords.IsWaiting, chords.Pads.CorrectKeys!.Count));
        Tap(chords, notes[1].Letter, notes[1].Alter);
        Assert.Equal("1 übersprungen", practice.SkippedText); // noch fehlt einer
        Tap(chords, notes[2].Letter, notes[2].Alter);
        Assert.Equal((true, "1 richtig", "0 übersprungen"), (chords.IsCorrect, practice.RightText, practice.SkippedText));

        // Nach einer Unterbrechung ist nur noch bekannt, ob es richtig war.
        practice.ChangeSetupCommand.Execute(null);
        practice.ResumeCommand.Execute(null);
        Assert.Equal("Aufgabe 3 von 4", practice.ProgressText);
        practice.LookCommand.Execute(1);
        Assert.Equal((true, 3), (chords.IsWrong, chords.Pads.CorrectKeys!.Count));
        Assert.StartsWith("Das war falsch · richtig ist ", chords.ResultText, StringComparison.Ordinal);
        Assert.Equal(3, chords.Pads.Staff.Notes.Count);
        practice.LookCommand.Execute(0);
        Assert.StartsWith("Richtig: ", chords.ResultText, StringComparison.Ordinal);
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
