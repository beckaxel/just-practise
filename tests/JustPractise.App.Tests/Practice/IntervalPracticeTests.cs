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
        var setup = new IntervalSetup(store, _settings, translator, cards, _memory);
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
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        foreach (var root in setup.Roots.Circle.Keys.Where(root => root.Key is 0 or 7))
        {
            root.ToggleCommand.Execute(null);
        }

        Pick(setup.Intervals, "Keine");
        foreach (var choice in setup.Intervals.Columns.Concat(setup.Intervals.Extensions).SelectMany(column => column.Choices))
        {
            choice.IsSelected = intervals.Contains((IntervalKind)choice.Value);
        }
    }

    private static void Pick(IntervalSelection selection, string preset) =>
        selection.Presets.SelectCommand.Execute(selection.Presets.Items.Single(item => item.Label == preset));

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
        practice.NextStepCommand.Execute(null);
        Assert.Equal("60 Aufgaben", practice.CountText);
        Assert.Equal("alle Grundtöne · 5 Intervalle", setup.Summary);
        Assert.Equal(
            ["♯1,1", "♯2,2,♭2,♭♭2", "♯3,3,♭3,♭♭3", "♯4,4,♭4", "♯5,5,♭5", "♯6,6,♭6,♭♭6", "♯7,7,♭7,♭♭7", "♯8,8,♭8",
             "♯8,8,♭8", "♯9,9,♭9,♭♭9", "♯10,10,♭10,♭♭10", "♯11,11,♭11", "♯12,12,♭12", "♯13,13,♭13,♭♭13", "♯14,14,♭14,♭♭14"],
            setup.Intervals.Columns.Concat(setup.Intervals.Extensions).Select(column => string.Join(",", column.Choices.Select(choice => choice.Label))));
        Assert.Equal("kleine Terz", setup.Intervals.Columns[2].Minor!.Description);
        Assert.Equal(Intervals.ForLevel(2), setup.Intervals.Selected);

        Choose(setup, IntervalKind.FlatSeventh);
        Assert.Equal(("C, G · ♭7", "♭7 von C ist B", "2 Aufgaben"), (setup.Summary, setup.ExampleText, practice.CountText));
        Pick(setup.Intervals, "Keine");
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
        Pick(setup.Intervals, "Alle");
        setup.Roots.Circle.SelectAllCommand.Execute(null);
        practice.PlayRoot();
        intervals.OnTranspositionChanged();
        Assert.Equal(2, _tones.Played.Count);
    }

    [Fact]
    public void QuickChoicesSelectSensibleGroups()
    {
        var setup = Create().Setup.Intervals;
        Pick(setup, "Dreiklangstöne");
        Assert.Equal([IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.Fifth], setup.Selected);
        Assert.Equal("Dreiklangstöne", setup.Presets.CurrentText);
        setup.Columns[1].Major!.IsSelected = true;
        Assert.Equal("Eigene Auswahl", setup.Presets.CurrentText);
        Pick(setup, "Akkordtöne");
        Assert.Equal((5, "Akkordtöne"), (setup.Selected.Count, setup.Presets.CurrentText));
        setup.More.ToggleCommand.Execute(null);
        Assert.Equal("Eigene Auswahl", setup.Presets.CurrentText); // aufgeklappt gehören die Optionen dazu
        Pick(setup, "Akkordtöne");
        Assert.Equal(["♭3", "3", "5", "♭7", "7", "♭9", "9", "11", "♭13", "13"], setup.Selected.Select(Intervals.Symbol));
        Assert.Equal("Akkordtöne", setup.Presets.CurrentText);
        setup.More.ToggleCommand.Execute(null);
        Assert.Equal((5, "Akkordtöne"), (setup.Selected.Count, setup.Presets.CurrentText));
        Pick(setup, "Alle");
        Assert.Equal((12, "Alle"), (setup.Selected.Count, setup.Presets.CurrentText));
        Assert.Equal(12, Create().Setup.Intervals.Selected.Count);
    }

    [Fact]
    public void TheSetupAsksFirstForTheRootAndThenForTheIntervals()
    {
        var (practice, setup, intervals) = Create();

        Assert.Equal((true, false, "Schritt 1 von 2"), (setup.IsRootStep, practice.IsLastStep, practice.StepText));
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        Assert.Equal((false, "Wähle mindestens einen Grundton."), (practice.NextStepCommand.CanExecute(null), practice.CountText));
        Assert.False(practice.PreviousStepCommand.CanExecute(null));
        setup.Roots.Circle.Keys.Single(root => root.Key == 3).ToggleCommand.Execute(null);
        Assert.Equal("", practice.CountText);

        practice.NextStepCommand.Execute(null);
        Assert.Equal(("Schritt 2 von 2", "5 Aufgaben", true), (practice.StepText, practice.CountText, practice.ShowsStart));
        practice.StartCommand.Execute(null);
        Assert.Equal(3, Current(intervals).Root.Pitch);
        _cards.Draw();
        practice.ChangeSetupCommand.Execute(null);
        Assert.StartsWith("E♭ · ", setup.Summary, StringComparison.Ordinal); // der Grundton-Generator spielt keine Rolle

        practice.SelectCommand.Execute(practice.Items[1]);
        Assert.True(setup.IsRootStep);
        practice.SelectCommand.Execute(practice.Items[0]);
        Assert.Equal(("Schritt 1 von 3", false), (practice.StepText, practice.ShowsStart)); // Tonleitern haben drei Schritte
    }

    [Fact]
    public void AnInterruptedRunCanGoOnFromTheFirstStep()
    {
        var (practice, setup, _) = Create();
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        setup.Roots.Circle.Keys.Single(root => root.Key == 0).ToggleCommand.Execute(null);
        practice.NextStepCommand.Execute(null);
        practice.StartCommand.Execute(null);
        practice.Next();

        (practice, _, _) = Create();

        Assert.Equal((true, false, false), (practice.CanResume, practice.ShowsNextStep, practice.IsLastStep));
        practice.ResumeCommand.Execute(null);
        Assert.Equal("Aufgabe 2 von 5", practice.ProgressText);
    }

    [Fact]
    public async Task OwnPresetsAreNamedSavedReplacedAndRemoved()
    {
        var setup = Create().Setup.Intervals;
        var presets = setup.Presets;
        Assert.Equal(["Keine", "Dreiklangstöne", "Akkordtöne", "Alle"], presets.Items.Select(item => item.Label));
        Assert.False(presets.SaveCommand.CanExecute(null)); // ohne Namen
        presets.NewName = " akkordtöne ";
        Assert.False(presets.SaveCommand.CanExecute(null)); // mitgelieferte sind unveränderlich
        presets.RemoveCommand.Execute(presets.Items[1]);
        presets.RemoveCommand.Execute(presets.Items[1]);
        Assert.Equal(4, presets.Items.Count);

        setup.More.ToggleCommand.Execute(null);
        Pick(setup, "Keine");
        presets.NewName = "Farben";
        Assert.False(presets.SaveCommand.CanExecute(null)); // ohne Intervall
        setup.Columns[3].Augmented!.IsSelected = true;
        setup.Extensions[1].Major!.IsSelected = true;
        presets.SaveCommand.Execute(null);
        Assert.Equal(("Farben", "", 5), (presets.CurrentText, presets.NewName, presets.Items.Count));

        // Nach einem Neustart noch da; „Mehr“ klappt auf, damit alles davon zu sehen ist.
        setup.More.ToggleCommand.Execute(null);
        await _settings.FlushAsync();
        _settings = Open();
        setup = Create().Setup.Intervals;
        presets = setup.Presets;
        Pick(setup, "Dreiklangstöne");
        Pick(setup, "Farben");
        Assert.Equal((true, "Farben"), (setup.More.IsOpen, presets.CurrentText));
        Assert.Equal([IntervalKind.SharpFourth, IntervalKind.Ninth], setup.Selected);

        // Derselbe Name ersetzt, auch anders geschrieben.
        setup.Extensions[1].Major!.IsSelected = false;
        presets.NewName = "farben";
        Assert.True(presets.Replaces);
        presets.SaveCommand.Execute(null);
        Assert.Equal((5, "farben"), (presets.Items.Count, presets.CurrentText));
        Assert.Equal([IntervalKind.SharpFourth], Assert.Single(_settings.Value.IntervalPresets).Kinds);

        // Gelöscht wird erst beim zweiten Tipp; die Auswahl bleibt.
        presets.RemoveCommand.Execute(presets.Items[4]);
        Assert.Equal((5, true), (presets.Items.Count, presets.Items[4].IsRemoving));
        presets.Open();
        Assert.False(presets.Items[4].IsRemoving);
        presets.RemoveCommand.Execute(presets.Items[4]);
        presets.RemoveCommand.Execute(presets.Items[4]);
        Assert.Equal((4, "Eigene Auswahl", 1), (presets.Items.Count, presets.CurrentText, setup.Selected.Count));
        Assert.Empty(_settings.Value.IntervalPresets);
    }

    [Fact]
    public void OffersMajorMinorAndPerfectUpToTheOctaveUnlessUnfolded()
    {
        var setup = Create().Setup.Intervals;
        Pick(setup, "Alle");
        Assert.Equal(["1", "♭2", "2", "♭3", "3", "4", "5", "♭6", "6", "♭7", "7", "8"], setup.Selected.Select(Intervals.Symbol));
        Assert.Equal(("Alle", "Oktave"), (setup.Presets.CurrentText, setup.Columns[^1].Title));
    }

    [Fact]
    public void MoreAddsRareIntervalsAndThoseAboveTheOctave()
    {
        var setup = Create().Setup.Intervals;
        Pick(setup, "Alle");
        Assert.Equal((false, 12, "Alle"), (setup.More.IsOpen, setup.Selected.Count, setup.Presets.CurrentText));

        setup.More.ToggleCommand.Execute(null);
        Assert.Equal("Eigene Auswahl", setup.Presets.CurrentText); // jetzt stehen mehr da
        Assert.Equal(("Septime", "Oktave", "Quartdezime"), (setup.Columns[^1].Title, setup.Extensions[0].Title, setup.Extensions[^1].Title));
        Assert.Null(setup.Columns[0].Diminished); // keine verminderte Prime
        Pick(setup, "Alle");
        Assert.Equal((49, "Alle"), (setup.Selected.Count, setup.Presets.CurrentText));
        Pick(setup, "Dreiklangstöne");
        setup.Columns[3].Augmented!.IsSelected = true;
        setup.Extensions[1].Major!.IsSelected = true;
        Assert.Equal("Eigene Auswahl", setup.Presets.CurrentText);

        // Zugeklappt zählt nur, was zu sehen ist; der Rest bleibt still gemerkt, auch nach einem Neustart.
        var (practice, again, _) = Create();
        Assert.Equal((true, 5, 60), (again.Intervals.More.IsOpen, again.Intervals.Selected.Count, again.TaskCount));
        again.Intervals.More.ToggleCommand.Execute(null);
        Assert.Equal(("Dreiklangstöne", 3, 36), (again.Intervals.Presets.CurrentText, again.Intervals.Selected.Count, again.TaskCount));
        Assert.Equal("Oktave", again.Intervals.Columns[^1].Title);
        practice.StartCommand.Execute(null);
        Assert.Equal("Aufgabe 1 von 36", practice.ProgressText);
        Assert.DoesNotContain(again.Tasks, task => task.EndsWith("inth", StringComparison.Ordinal) || task.EndsWith("sharpFourth", StringComparison.Ordinal));

        // Eine Schnellwahl lässt Verborgenes in Ruhe.
        again = Create().Setup;
        Pick(again.Intervals, "Alle");
        Assert.Equal(12, again.Intervals.Selected.Count);
        again.Intervals.More.ToggleCommand.Execute(null);
        Assert.Equal(14, again.Intervals.Selected.Count);

        // Ist von der gespeicherten Wahl nichts zu sehen, sind es die Akkordtöne.
        again.Intervals.More.ToggleCommand.Execute(null);
        _settings.Update(all => all with { Exercises = all.Exercises with { Intervals = all.Exercises.Intervals.WithIntervals([IntervalKind.Ninth]) } });
        setup = Create().Setup.Intervals;
        Assert.Equal((5, "Akkordtöne"), (setup.Selected.Count, setup.Presets.CurrentText));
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
