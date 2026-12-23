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

public sealed class IntervalPracticeTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly InstrumentScope _scope = new();
    private readonly ToneInput _microphone = new();
    private readonly SteppedTime _time = new();
    private readonly FakeTones _tones = new();
    private readonly FakeMidi _midi = new();
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private DataFileKeeper<AppSettings> _settings;

    public IntervalPracticeTests()
    {
        _settings = Open();
        _memory = new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
    }

    private DataFileKeeper<AppSettings> Open() =>
        new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private RootGeneratorViewModel _cards = null!;

    private (PracticeViewModel Practice, IntervalSetup Setup, IntervalPractice Intervals) Create()
    {
        var translator = new Translator(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("en-US"));
        var store = new ExerciseStore(_settings, _scope);
        var cards = _cards = new RootGeneratorViewModel(_settings, translator, new Random(1));
        var sound = new ExerciseSound(_settings, store, _memory, translator, _tones, _midi, _time);
        var input = new ExerciseInput(_settings, store, _memory, translator, new PitchTracker(_microphone, _time), _midi, sound);
        var scaleSetup = new ScaleSetup(store, translator, cards, _memory, _scope);
        var setup = new IntervalSetup(store, translator, cards);
        var intervals = new IntervalPractice(store, setup, translator, cards, sound, input, new Random(2));
        var practice = new PracticeViewModel(
            translator, store, _memory, input, [new ScalePractice(_settings, store, scaleSetup, translator, cards, _scope, new Random(2)), intervals]);
        practice.SetShown(true);
        practice.SelectCommand.Execute(practice.Items[1]);
        return (practice, setup, intervals);
    }

    /// <summary>Selbst gewählte Grundtöne C und G, dazu nur diese Intervalle.</summary>
    private static void Choose(IntervalSetup setup, params IntervalKind[] intervals)
    {
        setup.Roots.UsesRootGenerator = false;
        setup.Intervals.UseExpertCommand.Execute(null);
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        foreach (var root in setup.Roots.Circle.Keys.Where(root => root.Key is 0 or 7))
        {
            root.ToggleCommand.Execute(null);
        }

        setup.Intervals.SelectNoneCommand.Execute(null);
        foreach (var choice in setup.Intervals.Simple.Concat(setup.Intervals.Extensions).SelectMany(column => column.Choices))
        {
            choice.IsSelected = intervals.Contains((IntervalKind)choice.Value);
        }
    }

    private static IntervalTask Current(IntervalPractice intervals) => IntervalTask.FromFile(intervals.Run.Current, false)!;

    private void Play(PracticeViewModel practice, int note)
    {
        _midi.Press(note);
        practice.Tick();
    }

    [Fact]
    public async Task SetsUpRootsAndIntervalsInGroups()
    {
        var (practice, setup, _) = Create();
        await _settings.FlushAsync();
        Assert.False(File.Exists(_directory.File("settings.json"))); // nur ansehen speichert nichts
        setup.Roots.UsesRootGenerator = false;
        practice.NextStepCommand.Execute(null);
        Assert.Equal("72 Aufgaben", practice.CountText);
        Assert.Equal("alle Grundtöne · 6 Intervalle", setup.Summary);
        Assert.Equal(
            ["♯2,2,♭2,♭♭2", "♯3,3,♭3,♭♭3", "♯4,4,♭4", "♯5,5,♭5", "♯6,6,♭6,♭♭6", "♯7,7,♭7,♭♭7", "8", "♯9,9,♭9,♭♭9", "♯10,10,♭10,♭♭10", "♯11,11,♭11", "♯12,12,♭12", "♯13,13,♭13,♭♭13"],
            setup.Intervals.Simple.Concat(setup.Intervals.Extensions).Select(column => string.Join(",", column.Choices.Select(choice => choice.Label))));
        Assert.Equal("kleine Terz", setup.Intervals.Simple[1].Minor!.Description);
        Assert.True(setup.Intervals.IsSevenths);

        Choose(setup, IntervalKind.FlatSeventh);
        Assert.Equal(("C, G · ♭7", "♭7 von C ist B", "2 Aufgaben"), (setup.Summary, setup.ExampleText, practice.CountText));
        setup.Intervals.SelectNoneCommand.Execute(null);
        Assert.Equal((false, "Wähle mindestens ein Intervall."), (practice.StartCommand.CanExecute(null), practice.CountText));

        // Die letzte gültige Wahl und die gewählte Übung bleiben gemerkt.
        Assert.Equal("intervals", _memory.Value.Layout.Exercise);
        Assert.Equal("C, G · ♭7", Create().Setup.Summary);
    }

    [Fact]
    public void TheSetupPageIsSilentEvenWhenTheRootIsToBePlayed()
    {
        var (practice, setup, intervals) = Create();
        setup.PlaysRoot = true;
        Choose(setup, IntervalKind.Fifth);
        practice.PlayRoot();
        practice.PlayTarget();
        Assert.Empty(_tones.Played);

        // Erst „Los“ spielt ihn, einmal; der Zielton klingt danach allein, ohne Grundton.
        practice.StartCommand.Execute(null);
        Assert.Single(_tones.Played);
        practice.PlayTarget();
        Assert.Equal(2, _tones.Played.Count);

        practice.ChangeSetupCommand.Execute(null);
        setup.Intervals.SelectAllCommand.Execute(null);
        setup.Roots.Circle.SelectAllCommand.Execute(null);
        practice.PlayRoot();
        intervals.OnTranspositionChanged();
        Assert.Equal(2, _tones.Played.Count);
    }

    [Fact]
    public void QuickChoicesSelectSensibleGroups()
    {
        var setup = Create().Setup.Intervals;
        setup.UseExpertCommand.Execute(null);
        setup.SelectTriadsCommand.Execute(null);
        Assert.Equal([IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.Fifth], setup.Selected);
        Assert.Equal((true, false), (setup.IsTriads, setup.IsSevenths));
        setup.Simple[0].Major!.IsSelected = true;
        Assert.False(setup.IsTriads); // eigene Auswahl
        setup.SelectOctaveCommand.Execute(null);
        Assert.Equal((14, true), (setup.Selected.Count, setup.IsOctave));
        setup.SelectExtendedCommand.Execute(null);
        Assert.Equal((21, true), (setup.Selected.Count, setup.IsExtended));
        setup.SelectAllCommand.Execute(null);
        Assert.Equal((41, true, false), (setup.Selected.Count, setup.IsAll, setup.IsExtended));
        Assert.Equal(41, Create().Setup.Intervals.Selected.Count);
    }

    [Fact]
    public void TheSetupAsksFirstForTheRootAndThenForTheIntervals()
    {
        var (practice, setup, intervals) = Create();

        // Noch keine Karte gezogen: Erst eine ziehen oder selbst wählen.
        Assert.Equal((true, true, false), (setup.Roots.UsesRootGenerator, setup.IsRootStep, practice.IsLastStep));
        Assert.Equal(("Schritt 1 von 2", "Im Grundton-Generator liegt keine Karte offen."), (practice.StepText, practice.CountText));
        Assert.Equal((false, false), (practice.NextStepCommand.CanExecute(null), practice.PreviousStepCommand.CanExecute(null)));
        setup.Roots.DrawCardCommand.Execute(null);
        var card = _cards.CardText;
        Assert.Equal((card, ""), (setup.Roots.CardText, practice.CountText));

        practice.NextStepCommand.Execute(null);
        Assert.Equal(("Schritt 2 von 2", "6 Aufgaben", true), (practice.StepText, practice.CountText, practice.ShowsStart));
        practice.PreviousStepCommand.Execute(null);
        setup.Roots.UsesRootGenerator = false;
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        Assert.Equal((false, "Wähle mindestens einen Grundton."), (practice.NextStepCommand.CanExecute(null), practice.CountText));
        setup.Roots.UsesRootGenerator = true;

        // Während die Übung läuft, gilt der Ton vom Anfang; danach der neue.
        practice.NextStepCommand.Execute(null);
        practice.StartCommand.Execute(null);
        _cards.Draw();
        practice.Next();
        Assert.StartsWith(card + " · ", setup.Summary, StringComparison.Ordinal);
        Assert.Equal(_cards.Deck.Drawn[^1], Current(intervals).Root.Pitch);
        practice.ChangeSetupCommand.Execute(null);
        Assert.Equal((_cards.CardText, false), (setup.Roots.CardText, practice.CanResume));

        practice.SelectCommand.Execute(practice.Items[1]);
        Assert.True(setup.IsRootStep);
        practice.SelectCommand.Execute(practice.Items[0]);
        Assert.Equal(("", true), (practice.StepText, practice.ShowsStart)); // Tonleitern haben nur einen Schritt
    }

    [Fact]
    public void AnInterruptedRunCanGoOnFromTheFirstStep()
    {
        var (practice, setup, _) = Create();
        setup.Roots.DrawCardCommand.Execute(null);
        practice.NextStepCommand.Execute(null);
        practice.StartCommand.Execute(null);
        practice.Next();

        (practice, _, _) = Create();

        Assert.Equal((true, false, false), (practice.CanResume, practice.ShowsNextStep, practice.IsLastStep));
        practice.ResumeCommand.Execute(null);
        Assert.Equal("Aufgabe 2 von 6", practice.ProgressText);
    }

    [Fact]
    public void TheSimpleModeOffersOnlyMajorMinorAndPerfectUpToTheOctave()
    {
        var setup = Create().Setup.Intervals;
        Assert.False(setup.IsExpert);
        setup.SelectAllCommand.Execute(null);
        Assert.Equal(["♭2", "2", "♭3", "3", "4", "5", "♭6", "6", "♭7", "7", "8"], setup.Selected.Select(Intervals.Symbol));
        Assert.Equal((true, "Oktave"), (setup.IsAll, setup.Simple[^1].Title));

        // Was nur Experten sehen, zählt einfach nicht mit, ist beim Zurückwechseln aber noch da, auch nach einem Neustart.
        setup.UseExpertCommand.Execute(null);
        Assert.False(setup.IsAll);
        setup.Simple[2].Augmented!.IsSelected = true;
        setup.UseSimpleCommand.Execute(null);
        setup.SelectTriadsCommand.Execute(null);
        Assert.Equal((3, true), (setup.Selected.Count, setup.IsTriads));
        setup = Create().Setup.Intervals;
        Assert.Equal((false, 3), (setup.IsExpert, setup.Selected.Count));
        setup.UseExpertCommand.Execute(null);
        Assert.Equal([IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.SharpFourth, IntervalKind.Fifth], setup.Selected);

        // Bliebe einfach nichts übrig, sind es die Töne der Vierklänge.
        setup.SelectNoneCommand.Execute(null);
        setup.Extensions[0].Major!.IsSelected = true;
        setup.UseSimpleCommand.Execute(null);
        Assert.True(setup.IsSevenths);
        Assert.True(Create().Setup.Intervals.IsSevenths);
    }

    [Fact]
    public void WhatWasWrongOrSkippedComesUpAgainUntilItIsSolved()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        Assert.Equal(("Aufgabe 1 von 4", true), (practice.ProgressText, intervals.IsWaiting));

        // 1: erst der Grundton, der nicht zählt, dann falsch; danach zählt nichts mehr.
        var wrong = Current(intervals);
        Play(practice, 60 + wrong.Root.Pitch);
        Assert.True(intervals.IsWaiting);
        Play(practice, 60 + wrong.Target.Pitch + 1);
        Assert.True(intervals.IsWrong);
        Play(practice, 60 + wrong.Target.Pitch);
        Assert.True(intervals.IsWrong);
        practice.Next();

        // 2: übersprungen, 3 und 4: richtig.
        var skipped = Current(intervals);
        Assert.True(intervals.IsWaiting);
        practice.Next();
        for (var i = 3; i <= 4; i++)
        {
            Play(practice, 48 + Current(intervals).Target.Pitch);
            Assert.True(intervals.IsCorrect);
            Assert.Equal("Weiter", practice.NextText);
            practice.Next();
        }

        Assert.Equal((false, "Wiederholung: Aufgabe 1 von 2"), (practice.IsFinished, practice.ProgressText));
        var again = new List<IntervalTask> { Current(intervals) };
        Play(practice, 60 + again[0].Target.Pitch);
        practice.Next();
        again.Add(Current(intervals));
        Assert.Equal("Weiter", practice.NextText); // noch nicht gelöst, käme also wieder
        Play(practice, 60 + again[1].Target.Pitch);
        Assert.Equal("Fertig", practice.NextText);
        practice.Next();

        Assert.Equal(new HashSet<IntervalTask> { wrong, skipped }, again.ToHashSet());
        Assert.Equal((true, "Alles gelöst: 4 Aufgaben, davon 2 gleich beim ersten Mal."), (practice.IsFinished, practice.FinishedText));
        practice.ConfirmCommand.Execute(null);
        Assert.Equal((false, false, false), (practice.IsRunning, practice.CanResume, _midi.IsRunning));
    }

    [Fact]
    public void AfterTheEndItCanStartAgainWithTheMicrophoneStillOpen()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        intervals.Input.ToggleListeningCommand.Execute(null);
        var first = intervals.Run.Tasks;
        while (!practice.IsFinished)
        {
            intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
            practice.Next();
        }

        practice.StartCommand.Execute(null);

        Assert.Equal((true, false, true), (practice.IsRunning, practice.IsFinished, intervals.IsWaiting));
        Assert.Equal("Aufgabe 1 von 4", practice.ProgressText);
        Assert.Equal(first.Order(), intervals.Run.Tasks.Order());
        Assert.NotEqual(first, intervals.Run.Tasks); // neu gemischt
        Assert.True(_microphone.IsOpen);

        // „Auto“ lässt sich mitten in der Übung umschalten und gilt ab der nächsten Aufgabe.
        _tones.Played.Clear();
        setup.PlaysRoot = true;
        Assert.Empty(_tones.Played);
        practice.Next();
        Assert.Single(_tones.Played);
        setup.PlaysRoot = false;
        practice.Next();
        Assert.Single(_tones.Played);
        Assert.Equal("Aufgabe 3 von 4", practice.ProgressText);
    }

    [Fact]
    public async Task AnInterruptedRepetitionGoesOnAfterARestart()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        practice.StartCommand.Execute(null);
        practice.Next();
        practice.Next();
        Assert.Equal("Wiederholung: Aufgabe 1 von 2", practice.ProgressText);
        var task = Current(intervals);
        await _settings.FlushAsync();

        _settings = Open();
        (practice, _, intervals) = Create();
        Assert.Equal((true, "Wiederholung: Aufgabe 1 von 2"), (practice.CanResume, practice.ProgressText));
        practice.ResumeCommand.Execute(null);
        Assert.Equal((task, true), (Current(intervals), intervals.IsWaiting));
    }

    [Fact]
    public void ListensOnlyWhileTheExerciseRunsAndIsShown()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        Assert.False(_midi.IsRunning);
        practice.StartCommand.Execute(null);
        Assert.Equal((true, false), (_midi.IsRunning, _microphone.IsOpen)); // das Mikrofon öffnet nur auf Knopfdruck
        intervals.Input.ToggleListeningCommand.Execute(null);
        Assert.True(_microphone.IsOpen);
        practice.Next();
        Assert.True(_microphone.IsOpen);

        practice.SetShown(false);
        Assert.Equal((false, false), (_midi.IsRunning, _microphone.IsOpen));
        practice.SetShown(true);
        Assert.Equal((true, false), (_midi.IsRunning, _microphone.IsOpen));
        intervals.Input.ToggleListeningCommand.Execute(null);
        practice.ChangeSetupCommand.Execute(null);
        Assert.Equal((false, false), (_midi.IsRunning, _microphone.IsOpen));

        practice.SelectCommand.Execute(practice.Items[0]);
        practice.StartCommand.Execute(null);
        Assert.False(_midi.IsRunning); // Tonleitern hören nicht zu
    }

    [Fact]
    public void PlaysTheRootOnRequestAndAnswersOnTheKeyboard()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth);
        practice.PlayRoot();
        practice.StartCommand.Execute(null);
        Assert.Empty(_tones.Played);
        practice.PlayRoot();
        practice.PlayTarget();
        Assert.Equal(2, _tones.Played.Count);
        Assert.Equal(1.498, _tones.Played[1] / _tones.Played[0], 3);

        practice.ChangeSetupCommand.Execute(null);
        setup.PlaysRoot = true;
        setup.Input.ShowsKeyboard = true;
        practice.StartCommand.Execute(null);
        Assert.Equal(3, _tones.Played.Count);
        var target = Current(intervals).Target.Pitch;
        intervals.Pads.PlayKeyCommand.Execute(target);
        Assert.Equal((true, -1), (intervals.IsCorrect, intervals.Pads.WrongKey));
        Assert.Equal([target], intervals.Pads.CorrectKeys);
        Assert.Equal((true, true), (Create().Setup.PlaysRoot, Create().Setup.Input.ShowsKeyboard));
    }

    [Fact]
    public void OnlyOneInputStandsBelowTheTask()
    {
        var input = Create().Setup.Input;
        input.ShowsKeyboard = true;
        input.ShowsNoteNames = true;
        Assert.Equal((false, true, false), (input.ShowsKeyboard, input.ShowsNoteNames, input.ShowsStaff));

        input.ShowsKeyboard = false; // was nicht dasteht, blendet nichts aus
        Assert.Equal(ScreenInput.NoteNames, input.Value);
        input.ShowsStaff = true;
        input.ShowsStaff = false;
        Assert.Equal(ScreenInput.None, input.Value);

        input.ShowsStaff = true;
        Assert.Equal(ScreenInput.Staff, Create().Setup.Input.Value);
    }

    [Fact]
    public void ANoteNameCountsOnlyWhenSpelledRight()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.FlatSeventh);
        practice.StartCommand.Execute(null);
        var task = Current(intervals);
        var target = task.Target;

        Tap(intervals, task.Root);
        Assert.True(intervals.IsWaiting);
        Assert.Single(_tones.Played); // der Grundton klingt, zählt aber nicht

        var alike = intervals.Pads.Names.All.First(key => key.Note.Pitch == target.Pitch && key.Note != target).Note;
        Tap(intervals, alike);
        Assert.True(intervals.IsWrong);
        Assert.Contains("klingt gleich", intervals.ResultText, StringComparison.Ordinal);
        Assert.True(intervals.Pads.Names.All.Single(key => key.Note == target).IsCorrect);
        Assert.True(intervals.Pads.Names.All.Single(key => key.Note == alike).IsWrong);

        Tap(intervals, target); // nach der Antwort nur noch zum Ausprobieren
        Assert.True(intervals.IsWrong);
        Assert.Equal(3, _tones.Played.Count);

        practice.NextCommand.Execute(null);
        Assert.DoesNotContain(intervals.Pads.Names.All, key => key.IsCorrect || key.IsWrong);
        Tap(intervals, Current(intervals).Target);
        Assert.True(intervals.IsCorrect);
    }

    [Fact]
    public void ANoteInTheStaffCountsInAnyOctaveAndShowsTheRightOneBesideIt()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        var target = Current(intervals).Target; // D oder G
        var staff = intervals.Pads.Staff;

        staff.ChooseCommand.Execute(1);
        staff.TapCommand.Execute((7 * 5) + target.Letter); // eine Oktave höher, aber mit ♯
        Assert.True(intervals.IsWrong);
        Assert.Equal(
            [new StaffNote(new WrittenNote((7 * 5) + target.Letter, 1), NoteMark.Wrong), new StaffNote(new WrittenNote((7 * 5) + target.Letter, 0), NoteMark.Correct, 1)],
            staff.Notes);
        Assert.False(staff.IsOpen);

        practice.NextCommand.Execute(null);
        Assert.Equal((0, true, 0), (staff.Notes.Count, staff.IsOpen, staff.Accidental));
        var next = Current(intervals).Target;
        staff.TapCommand.Execute((7 * 4) + next.Letter);
        Assert.True(intervals.IsCorrect);
        Assert.Equal([new StaffNote(new WrittenNote((7 * 4) + next.Letter, 0), NoteMark.Correct)], staff.Notes);
        Assert.Equal(2, _tones.Played.Count); // jede Note klingt
    }

    private static void Tap(IntervalPractice intervals, SpelledNote note) =>
        intervals.Pads.Names.All.Single(key => key.Note == note).TapCommand.Execute(note);
}
