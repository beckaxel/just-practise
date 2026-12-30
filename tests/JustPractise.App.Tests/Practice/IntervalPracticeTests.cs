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
        var input = new ExerciseInput(_settings, _memory, translator, new PitchTracker(_microphone, _time), _midi, sound);
        var scaleSetup = new ScaleSetup(store, translator, cards, _memory, _scope);
        var setup = new IntervalSetup(store, _settings, translator, cards, _memory);
        var intervals = new IntervalPractice(store, setup, translator, cards, sound, input, new ClefChoice(store, _scope, translator), new Random(2));
        var practice = new PracticeViewModel(
            translator, store, _memory, input, [new ScalePractice(_settings, store, scaleSetup, translator, cards, _scope, new Random(2)), intervals], new AnswerTimeChoice(_settings, translator), _time);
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
        Assert.Equal(("C, G · ♭7", "2 Aufgaben"), (setup.Summary, practice.CountText));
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
        setup.Sound.IsAutomatic = true;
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
    public void TheSetupHasTabsToSwitchAtAnyTime()
    {
        var (practice, setup, intervals) = Create();
        Assert.Equal(["Grundton", "Intervalle"], practice.Tabs.Select(tab => tab.Title));
        Assert.Equal("Intervalle", practice.Title);
        Assert.Equal((true, "Grundton"), (setup.IsRootStep, practice.Tabs.Single(tab => tab.IsSelected).Title));
        Assert.Equal((false, true), (practice.PreviousStepCommand.CanExecute(null), practice.NextStepCommand.CanExecute(null)));

        // Auch ohne Grundton lässt sich blättern, nur starten nicht.
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        practice.NextStepCommand.Execute(null);
        Assert.Equal((false, "Intervalle"), (setup.IsRootStep, practice.Tabs.Single(tab => tab.IsSelected).Title));
        Assert.Equal((true, false), (practice.PreviousStepCommand.CanExecute(null), practice.NextStepCommand.CanExecute(null)));
        Assert.Equal(("Wähle mindestens einen Grundton.", false), (practice.CountText, practice.StartCommand.CanExecute(null)));
        practice.SelectTabCommand.Execute(practice.Tabs[0]);
        Assert.True(setup.IsRootStep);

        // „Los“ geht von jeder Seite aus.
        setup.Roots.Circle.Keys.Single(root => root.Key == 3).ToggleCommand.Execute(null);
        Assert.Equal("5 Aufgaben", practice.CountText);
        practice.StartCommand.Execute(null);
        Assert.Equal(3, Current(intervals).Root.Pitch);
        _cards.Draw();
        practice.ChangeSetupCommand.Execute(null);
        Assert.StartsWith("E♭ · ", setup.Summary, StringComparison.Ordinal); // der Grundton-Generator spielt keine Rolle

        practice.NextStepCommand.Execute(null);
        practice.SelectCommand.Execute(practice.Items[1]);
        Assert.True(setup.IsRootStep);
        practice.SelectCommand.Execute(practice.Items[0]);
        Assert.Equal((3, true), (practice.Tabs.Count, practice.Tabs[0].IsSelected));
    }

    [Fact]
    public async Task ResumingBringsBackTheSelectionOfTheRun()
    {
        var (practice, setup, intervals) = Create();
        setup.Intervals.More.ToggleCommand.Execute(null);
        Choose(setup, IntervalKind.Ninth);
        practice.StartCommand.Execute(null);
        practice.Next();
        var tasks = intervals.Run.Tasks;
        practice.ChangeSetupCommand.Execute(null);
        Assert.Equal((true, "2 Aufgaben"), (practice.CanResume, practice.CountText));

        setup.Intervals.More.ToggleCommand.Execute(null); // die None ist nicht mehr zu sehen
        Pick(setup.Intervals, "Alle");
        setup.Sound.IsAutomatic = true;
        Assert.StartsWith("Geändert: ", practice.CountText, StringComparison.Ordinal);
        await _settings.FlushAsync();

        // Auch nach einem Neustart: erst ansehen ändert nichts, „Fortsetzen“ holt die alte Auswahl zurück.
        (practice, setup, intervals) = Create();
        Assert.True(practice.CanResume);
        practice.ResumeCommand.Execute(null);
        Assert.Equal(("Aufgabe 2 von 2", "C, G · 9"), (practice.ProgressText, setup.Summary));
        Assert.Equal(tasks, intervals.Run.Tasks);
        Assert.True(setup.Sound.IsAutomatic); // davon hängen die Aufgaben nicht ab

        // „Neu starten“ nimmt dagegen die neue.
        practice.ChangeSetupCommand.Execute(null);
        Choose(setup, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        Assert.Equal("C, G · 5", setup.Summary);
        Assert.All(intervals.Run.Tasks, task => Assert.EndsWith(" fifth", task, StringComparison.Ordinal));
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
        Assert.Equal((true, 5, 60), (again.Intervals.More.IsOpen, again.Intervals.Selected.Count, again.Tasks.Count));
        again.Intervals.More.ToggleCommand.Execute(null);
        Assert.Equal(("Dreiklangstöne", 3, 36), (again.Intervals.Presets.CurrentText, again.Intervals.Selected.Count, again.Tasks.Count));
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

        // 1: der Grundton ist falsch; danach zählt nichts mehr.
        var wrong = Current(intervals);
        Play(practice, 60 + wrong.Root.Pitch);
        Assert.True(intervals.IsWrong);
        Play(practice, 60 + wrong.Target.Pitch);
        Assert.True(intervals.IsWrong);
        practice.Next();

        // 2: übersprungen, 3 und 4: richtig.
        var skipped = Current(intervals);
        Assert.Equal((true, "Weiter"), (intervals.IsWaiting, practice.NextText));
        practice.Next();
        for (var i = 3; i <= 4; i++)
        {
            Play(practice, 48 + Current(intervals).Target.Pitch);
            Assert.True(intervals.IsCorrect);
            Assert.Equal("Weiter", practice.NextText);
            practice.Next();
        }

        // Die Runde ist um: erst das Ergebnis, dann die Wiederholung.
        Assert.Equal((true, false, "2 Aufgaben kommen noch einmal."), (practice.IsRoundOver, practice.IsFinished, practice.AgainText));
        Assert.Equal(("2 richtig", "1 falsch", "1 übersprungen"), (practice.RightText, practice.WrongText, practice.SkippedText));
        Assert.False(practice.LookBackCommand.CanExecute(null));
        practice.Next();
        Assert.Equal((false, "0 richtig", "0 falsch", "0 übersprungen"), (practice.IsRoundOver, practice.RightText, practice.WrongText, practice.SkippedText));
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
        setup.Input.Choose(ScreenInput.Microphone);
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

        // Das Vorspielen lässt sich mitten in der Übung umschalten und gilt ab der nächsten Aufgabe.
        _tones.Played.Clear();
        setup.Sound.IsAutomatic = true;
        Assert.Empty(_tones.Played);
        practice.Next();
        Assert.Single(_tones.Played);
        setup.Sound.IsAutomatic = false;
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
        practice.Next(); // der Hinweis am Ende der Runde
        Assert.Equal("Wiederholung: Aufgabe 1 von 2", practice.ProgressText);
        var task = Current(intervals);
        await _settings.FlushAsync();

        _settings = Open();
        (practice, _, intervals) = Create();
        Assert.Equal((true, "Wiederholung: Aufgabe 1 von 2"), (practice.CanResume, practice.ProgressText));
        Assert.Equal("Aufgabe 1 von 2", practice.ResumeText);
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
        Assert.Equal((true, false), (_midi.IsRunning, _microphone.IsOpen)); // das Mikrofon öffnet nur, wenn man es wählt
        setup.Input.Choose(ScreenInput.Microphone);
        Assert.True(_microphone.IsOpen);
        practice.Next();
        Assert.True(_microphone.IsOpen);

        practice.SetShown(false);
        Assert.Equal((false, false), (_midi.IsRunning, _microphone.IsOpen));
        practice.SetShown(true);
        Assert.Equal((true, true), (_midi.IsRunning, _microphone.IsOpen));
        setup.Input.Choose(ScreenInput.Staff);
        Assert.Equal((true, false), (_midi.IsRunning, _microphone.IsOpen));
        setup.Input.Choose(ScreenInput.Microphone);
        practice.ChangeSetupCommand.Execute(null);
        Assert.Equal((false, false), (_midi.IsRunning, _microphone.IsOpen));
        practice.StartCommand.Execute(null); // die Wahl gilt weiter
        Assert.True(_microphone.IsOpen);
        intervals.Input.StopListening();

        practice.SelectCommand.Execute(practice.Items[0]);
        practice.StartCommand.Execute(null);
        Assert.Equal((false, false), (_midi.IsRunning, _microphone.IsOpen)); // Tonleitern hören nicht zu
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
        setup.Sound.IsAutomatic = true;
        setup.Input.Choose(ScreenInput.Keyboard);
        practice.StartCommand.Execute(null);
        Assert.Equal(3, _tones.Played.Count);
        var target = Current(intervals).Target.Pitch;
        intervals.Pads.PlayKeyCommand.Execute(target);
        Assert.Equal((true, -1), (intervals.IsCorrect, intervals.Pads.WrongKey));
        Assert.Equal([target], intervals.Pads.CorrectKeys);
        Assert.Equal((true, true), (Create().Setup.Sound.IsAutomatic, Create().Setup.Input.ShowsKeyboard));
    }

    [Fact]
    public void ThePlayButtonAndTheStartOfATaskPlayTheChosenSound()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth);
        Assert.Equal(
            ["Nur Grundton", "Nur Zielton", "Grund- und Zielton nacheinander", "Grund- und Zielton gleichzeitig"],
            setup.Sound.Modes.Options.Select(option => option.Title));
        Assert.Equal((false, "Grund- und Zielton nacheinander"), (setup.Sound.IsAutomatic, setup.Sound.Modes.CurrentText));
        practice.StartCommand.Execute(null);
        Assert.Empty(_tones.Played);

        // Umschalten klingt nicht, erst der Knopf.
        setup.Sound.Modes.Options[3].SelectCommand.Execute(null);
        Assert.Empty(_tones.Played);
        intervals.PlaySoundCommand.Execute(null);
        Assert.Equal(2, _tones.Played.Count);
        Assert.Equal(1.498, _tones.Played[1] / _tones.Played[0], 3);
        practice.Next();
        Assert.Equal(2, _tones.Played.Count);

        setup.Sound.IsAutomatic = true;
        practice.Next();
        Assert.Equal((true, 2), (practice.IsRoundOver, _tones.Played.Count)); // unter dem Hinweis klingt noch nichts
        practice.Next();
        Assert.Equal(4, _tones.Played.Count);
        var again = Create().Setup.Sound;
        Assert.Equal((TaskSound.Together, true), (again.Value, again.IsAutomatic));

        // Ausgeschaltet bleibt die Wahl gemerkt.
        setup.Sound.IsAutomatic = false;
        Assert.Equal((TaskSound.Together, false), (Create().Setup.Sound.Value, Create().Setup.Sound.IsAutomatic));
    }

    /// <summary>Vorgespieltes und Eingabe klingen gleich hoch, auch beim Altsax (9) und der B-Klarinette (2).</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(9, false)]
    [InlineData(9, true)]
    public void WhatIsPlayedSoundsAsHighAsTheInput(int transposition, bool low)
    {
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(transposition) });
        var (practice, setup, intervals) = Create();
        Pick(setup.Intervals, "Alle");
        if (low)
        {
            intervals.Sound.UseLowCommand.Execute(null);
        }

        practice.StartCommand.Execute(null);
        while (!practice.IsFinished)
        {
            var task = Current(intervals);
            var semitones = Intervals.Step(task.Interval).Semitones;
            _tones.Played.Clear();
            practice.PlayTarget();
            Tap(intervals, task.SimpleTarget(false));
            intervals.Pads.PlayKeyCommand.Execute(task.Root.Pitch + semitones);
            practice.PlayRoot();
            intervals.Pads.PlayKeyCommand.Execute(task.Root.Pitch);

            Assert.Equal(_tones.Played[0], _tones.Played[1], 6);
            Assert.Equal(_tones.Played[0], _tones.Played[2], 6);
            Assert.Equal(_tones.Played[3], _tones.Played[4], 6);
            Assert.True(intervals.IsCorrect);
            practice.Next();
        }
    }

    [Fact]
    public void InSequenceTheTargetFollowsTheRoot()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth);
        setup.Sound.Modes.Choose((int)TaskSound.InSequence);
        setup.Sound.IsAutomatic = true;
        practice.StartCommand.Execute(null);
        practice.Tick();
        Assert.Single(_tones.Played);

        // Das Mikrofon hört vom ersten bis nach dem zweiten Ton durchgehend weg.
        for (var i = 0; i < 40; i++)
        {
            _time.Advance(TimeSpan.FromMilliseconds(33));
            practice.Tick();
            Assert.True(intervals.Sound.IsSounding);
        }

        Assert.Equal(2, _tones.Played.Count);
        Assert.Equal(1.498, _tones.Played[1] / _tones.Played[0], 3);
        _time.Advance(TimeSpan.FromSeconds(5));
        practice.Tick();
        Assert.Equal(2, _tones.Played.Count);
    }

    [Fact]
    public void TheSecondToneNeverComesLate()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);

        setup.Sound.Modes.Choose((int)TaskSound.InSequence);

        // Die nächste Aufgabe, ein anderer Ton oder das Verlassen der Übung kommen ihm zuvor.
        intervals.PlaySoundCommand.Execute(null);
        practice.Next();
        Wait();
        Assert.Single(_tones.Played);
        intervals.PlaySoundCommand.Execute(null);
        practice.PlayRoot();
        Wait();
        Assert.Equal(3, _tones.Played.Count);
        intervals.PlaySoundCommand.Execute(null);
        practice.ChangeSetupCommand.Execute(null);
        practice.ResumeCommand.Execute(null);
        Wait();
        Assert.Equal(4, _tones.Played.Count);
        intervals.PlaySoundCommand.Execute(null);
        practice.SetShown(false);
        practice.SetShown(true);
        Wait();
        Assert.Equal(5, _tones.Played.Count);

        void Wait()
        {
            _time.Advance(TimeSpan.FromSeconds(2));
            practice.Tick();
        }
    }

    [Fact]
    public void TheRootIsAnAnswerLikeAnyOther()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Root.Pitch);
        Assert.True(intervals.IsWrong);
        practice.Next();
        Tap(intervals, Current(intervals).Root);
        Assert.True(intervals.IsWrong);
        practice.ChangeSetupCommand.Execute(null);

        // Nur wo er der Zielton ist, ist er richtig.
        Choose(setup, IntervalKind.Prime);
        practice.StartCommand.Execute(null);
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Root.Pitch);
        Assert.True(intervals.IsCorrect);
    }

    [Fact]
    public void OnlyTheAnswerIsMarkedAndItsOctaveIsKept()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        practice.StartCommand.Execute(null);
        var target = Current(intervals).Target.Pitch;
        Assert.Null(intervals.Pads.AnswerKey);
        intervals.Pads.PlayKeyCommand.Execute(target + 12);
        Assert.Equal((target + 12, -1), (intervals.Pads.AnswerKey, intervals.Pads.WrongKey));

        practice.Next();
        Assert.Null(intervals.Pads.AnswerKey);
        var wrong = Current(intervals).Target.Pitch + 1;
        Play(practice, 60 + wrong); // auf dem MIDI-Keyboard dieselbe Taste
        Assert.Equal((wrong, wrong % 12), (intervals.Pads.AnswerKey, intervals.Pads.WrongKey));
        Assert.Equal([Current(intervals).Target.Pitch], intervals.Pads.CorrectKeys);
    }

    [Fact]
    public void TheAnswerShowsOnEveryInput()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Fifth); // D oder G
        practice.StartCommand.Execute(null);
        var pads = intervals.Pads;

        // Hoch gespielt: Tonname ohne Oktave, Note in ihrer Lage.
        var target = Current(intervals).Target;
        pads.PlayKeyCommand.Execute(target.Pitch + 12);
        Assert.Equal(target, Assert.Single(pads.Names.All, key => key.IsCorrect).Note);
        Assert.Equal([new StaffNote(new WrittenNote((7 * 5) + target.Letter, 0), NoteMark.Correct)], pads.Staff.Notes);
        practice.Next();
        Assert.Empty(pads.Staff.Notes);

        // Falsch: der Grundton, weit außerhalb des Notensystems.
        var task = Current(intervals);
        Play(practice, 60 + 36 + task.Root.Pitch);
        Assert.Equal(task.Root, Assert.Single(pads.Names.All, key => key.IsWrong).Note);
        Assert.Equal((task.Root, NoteMark.Wrong), (pads.Staff.Notes[0].Note.Spelled, pads.Staff.Notes[0].Mark));
        Assert.InRange(pads.Staff.Notes[0].Note.Step, pads.Staff.LowestStep, pads.Staff.HighestStep);
        Assert.Equal((task.Target, NoteMark.Correct), (pads.Staff.Notes[1].Note.Spelled, pads.Staff.Notes[1].Mark));
        practice.Next();
        practice.Next(); // der Hinweis am Ende der Runde

        // Ein Tonname steht auf Klaviatur und im Notensystem in mittlerer Lage.
        target = Current(intervals).Target;
        Tap(intervals, target);
        var note = Assert.Single(pads.Staff.Notes).Note;
        Assert.InRange(note.Step, pads.Staff.MiddleStep - 3, pads.Staff.MiddleStep + 3);
        Assert.Equal(note.Midi - 60, pads.AnswerKey);
    }

    [Fact]
    public void ANoteDraggedIntoTheStaffCountsWithItsOwnAccidental()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.FlatSeventh);
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        setup.Roots.Circle.Keys.Single(root => root.Key == 0).ToggleCommand.Execute(null); // B♭
        practice.StartCommand.Execute(null);
        var staff = intervals.Pads.Staff;

        staff.ChooseCommand.Execute(1); // gewählt ist eine andere als die gezogene
        Assert.Empty(_tones.Played);
        staff.DropCommand.Execute(new WrittenNote(34, -1));
        Assert.Equal((true, true), (intervals.IsCorrect, staff.IsNatural));
        Assert.Single(_tones.Played);
    }

    [Fact]
    public void TheCountdownRunsFromTheAnswerToTheNextTask()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        practice.StartCommand.Execute(null);
        Wait(1);
        Assert.Equal(0, practice.Countdown); // ohne Antwort geht nichts von selbst weiter

        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        Assert.Equal(1, practice.Countdown);
        Wait(0.75);
        Assert.Equal(0.75, practice.Countdown, 3);
        Wait(2.3);
        Assert.Equal((true, 0), (intervals.IsWaiting, practice.Countdown));

        // Im Rückblick und ohne „Automatisch weiter“ läuft nichts.
        practice.LookBackCommand.Execute(null);
        Assert.Equal(0, practice.Countdown);
        practice.NextCommand.Execute(null);
        _settings.Update(settings => settings.WithAutoAdvance(false));
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        Wait(0.5);
        Assert.Equal((false, 0), (intervals.IsWaiting, practice.Countdown));

        void Wait(double seconds)
        {
            _time.Advance(TimeSpan.FromSeconds(seconds));
            practice.Tick();
        }
    }

    [Fact]
    public void OnlyAnOpenTaskCanBeSkipped()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third); // zwei Aufgaben
        Assert.False(practice.SkipCommand.CanExecute(null));
        practice.StartCommand.Execute(null);
        practice.SkipCommand.Execute(null);
        Assert.Equal(("Aufgabe 2 von 2", 1), (practice.ProgressText, practice.SkippedCount));

        practice.LookBackCommand.Execute(null);
        Assert.False(practice.SkipCommand.CanExecute(null)); // dort steht „Aktuelle“
        practice.ReturnCommand.Execute(null);
        Assert.True(practice.SkipCommand.CanExecute(null));
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        Assert.False(practice.SkipCommand.CanExecute(null));
    }

    [Fact]
    public void TheRootIsNamedAsInTheTask()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.FlatSeventh);
        setup.Roots.Circle.SelectNoneCommand.Execute(null);
        setup.Roots.Circle.Keys.Single(root => root.Key == 8).ToggleCommand.Execute(null);
        practice.StartCommand.Execute(null);
        intervals.Pads.PlayKeyCommand.Execute(8);
        Assert.Equal("Gespielt A♭ · richtig ist G♭", intervals.ResultText);
    }

    [Fact]
    public void AfterTheChosenTimeItGoesOnByItself()
    {
        _settings.Update(settings => settings.WithAnswerTime(TimeSpan.FromSeconds(3)));
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        practice.StartCommand.Execute(null);
        Wait(10);
        Assert.Equal("Aufgabe 1 von 2", practice.ProgressText); // ohne Antwort wartet sie

        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        Wait(2.9);
        Assert.True(intervals.IsCorrect);
        intervals.PlaySoundCommand.Execute(null); // was noch klingt, wird nicht abgeschnitten
        Wait(0.2);
        Assert.True(intervals.IsCorrect);
        Wait(1);
        Assert.Equal(("Aufgabe 1 von 2", true), (practice.ProgressText, intervals.IsCorrect));
        Wait(2);
        Assert.Equal(("Aufgabe 2 von 2", true), (practice.ProgressText, intervals.IsWaiting));

        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        practice.SetShown(false);
        Wait(10);
        practice.SetShown(true);
        Wait(1);
        Assert.False(practice.IsFinished);
        Wait(2.1);
        Assert.True(practice.IsFinished);
        Assert.Equal(0, practice.Countdown); // unter dem Hinweis am Ende läuft nichts mehr
        Wait(10);
        Assert.True(practice.IsFinished);

        void Wait(double seconds)
        {
            _time.Advance(TimeSpan.FromSeconds(seconds));
            practice.Tick();
        }
    }

    [Fact]
    public void TheTallySurvivesABreakAndNothingCountsBelowTheRoundNotice()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third); // zwei Aufgaben
        practice.StartCommand.Execute(null);
        Assert.True(practice.ShowsTally);
        Play(practice, 60 + Current(intervals).Root.Pitch);
        Assert.Equal("1 falsch", practice.WrongText); // gleich, nicht erst nach „Weiter“
        practice.Next();
        practice.ChangeSetupCommand.Execute(null);
        Assert.False(practice.ShowsTally);

        (practice, _, intervals) = Create();
        practice.SetShown(true);
        practice.ResumeCommand.Execute(null);
        Assert.Equal(("0 richtig", "1 falsch", "0 übersprungen"), (practice.RightText, practice.WrongText, practice.SkippedText));
        practice.Next(); // die letzte übersprungen
        Assert.True(practice.IsRoundOver);
        Play(practice, 60 + Current(intervals).Target.Pitch);
        _time.Advance(TimeSpan.FromSeconds(10));
        practice.Tick();
        Assert.Equal((true, true, "1 übersprungen"), (practice.IsRoundOver, intervals.IsWaiting, practice.SkippedText));

        practice.ChangeSetupCommand.Execute(null);
        Assert.Equal((false, false, true), (practice.IsRoundOver, practice.IsRunning, practice.CanResume));
    }

    [Fact]
    public void LooksBackAtEveryTaskAndAnswersOnlySkippedOnes()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        Assert.False(practice.LookBackCommand.CanExecute(null));
        var first = intervals.TaskText;
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Root.Pitch);
        var result = intervals.ResultText;
        practice.Next();
        var second = Current(intervals);
        practice.Next(); // übersprungen
        var third = intervals.TaskText;
        Assert.Equal([TaskOutcome.Wrong, TaskOutcome.Skipped, TaskOutcome.Open, TaskOutcome.Open], practice.Progress!.Outcomes);
        Assert.False(practice.ReturnCommand.CanExecute(null));

        practice.LookBackCommand.Execute(null);
        practice.LookBackCommand.Execute(null);
        Assert.Equal((first, result, "Rückblick: Aufgabe 1 von 4", "Weiter"), (intervals.TaskText, intervals.ResultText, practice.ProgressText, practice.NextText));
        Assert.Equal((0, 2, true), (practice.Progress.Shown, practice.Progress.Active, practice.IsLookingBack));
        Assert.False(practice.LookBackCommand.CanExecute(null));
        Play(practice, 60); // zählt hier nicht
        _time.Advance(TimeSpan.FromSeconds(10));
        practice.Tick();
        Assert.Equal((first, result), (intervals.TaskText, intervals.ResultText));

        // Die übersprungene lässt sich noch beantworten, aber nur einmal; von selbst geht dann nichts weiter.
        practice.Next();
        Assert.Equal((true, "Rückblick: Aufgabe 2 von 4"), (intervals.IsWaiting, practice.ProgressText));
        Play(practice, 60 + second.Target.Pitch);
        Assert.Equal((true, "1 richtig", "1 falsch", "0 übersprungen"), (intervals.IsCorrect, practice.RightText, practice.WrongText, practice.SkippedText));
        Play(practice, 60 + second.Root.Pitch);
        _time.Advance(TimeSpan.FromSeconds(10));
        practice.Tick();
        Assert.Equal((true, TaskOutcome.Right), (intervals.IsCorrect, practice.Progress.Outcomes[1]));

        practice.LookCommand.Execute(0);
        practice.ReturnCommand.Execute(null);
        Assert.Equal((third, true, "Aufgabe 3 von 4"), (intervals.TaskText, intervals.IsWaiting, practice.ProgressText));

        // Von einer beantworteten zurück und wieder vor: Die Zeit beginnt neu.
        intervals.Pads.PlayKeyCommand.Execute(Current(intervals).Target.Pitch);
        practice.LookBackCommand.Execute(null);
        practice.Next();
        Assert.True(intervals.IsCorrect);
        _time.Advance(TimeSpan.FromSeconds(3.1));
        practice.Tick();
        Assert.Equal("Aufgabe 4 von 4", practice.ProgressText);
    }

    [Fact]
    public void AfterABreakEarlierTasksStillShowWhatIsRight()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third, IntervalKind.Fifth);
        practice.StartCommand.Execute(null);
        Play(practice, 60 + Current(intervals).Root.Pitch);
        practice.Next();
        practice.Next(); // übersprungen

        (practice, _, intervals) = Create();
        practice.SetShown(true);
        practice.ResumeCommand.Execute(null);
        Assert.Equal([TaskOutcome.Wrong, TaskOutcome.Skipped, TaskOutcome.Open, TaskOutcome.Open], practice.Progress!.Outcomes);
        practice.LookCommand.Execute(0);
        Assert.True(intervals.IsWrong);
        Assert.StartsWith("Das war falsch · richtig ist ", intervals.ResultText, StringComparison.Ordinal);
        practice.LookCommand.Execute(1);
        Play(practice, 60 + Current(intervals).Root.Pitch);
        Assert.Equal((true, "2 falsch", "0 übersprungen"), (intervals.IsWrong, practice.WrongText, practice.SkippedText));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(55, 5)]
    [InlineData(99, 6)] // weiter als bis zu der, die dran ist, geht es nicht
    [InlineData(-5, 0)]
    public void ATapOnTheProgressBarFindsTheTask(double x, int expected) =>
        Assert.Equal(expected, PracticeProgressBar.PositionAt(x, 100, new PracticeProgress(new TaskOutcome[10], Shown: 2, Active: 6)));

    [Fact]
    public void ThePromptFitsTheInput()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.Third);
        practice.StartCommand.Execute(null);
        Assert.Equal("Spiel den Ton.", intervals.PromptText);
        setup.Input.Choose(ScreenInput.NoteNames);
        Assert.Equal("Wähle den Ton.", intervals.PromptText);
        setup.Input.Choose(ScreenInput.Staff);
        Assert.Equal("Zeichne die Note.", intervals.PromptText);
        setup.Input.Choose(ScreenInput.Microphone);
        Assert.Equal("Spiel den Ton.", intervals.PromptText);
    }

    [Fact]
    public void ExactlyOneInputIsChosen()
    {
        var input = Create().Setup.Input;
        Assert.Equal(["Mikrofon", "Bildschirmklaviatur", "Tonnamen", "Noten"], input.Options.Options.Select(option => option.Title));
        Assert.Equal(ScreenInput.Keyboard, input.Value); // ohne eigene Wahl; das Mikrofon geht nie ungefragt an

        input.Options.Options[2].SelectCommand.Execute(null);
        Assert.Equal((false, true, false, false), (input.ShowsKeyboard, input.ShowsNoteNames, input.ShowsStaff, input.UsesMicrophone));
        input.Choose(ScreenInput.Microphone);
        Assert.Equal((false, false, false, true), (input.ShowsKeyboard, input.ShowsNoteNames, input.ShowsStaff, input.UsesMicrophone));
        Assert.Equal(ScreenInput.Microphone, Create().Setup.Input.Value);
    }

    [Fact]
    public void ANoteNameCountsOnlyWhenSpelledRight()
    {
        var (practice, setup, intervals) = Create();
        Choose(setup, IntervalKind.FlatSeventh);
        practice.StartCommand.Execute(null);
        var target = Current(intervals).Target;

        var alike = intervals.Pads.Names.All.First(key => key.Note.Pitch == target.Pitch && key.Note != target).Note;
        Tap(intervals, alike);
        Assert.True(intervals.IsWrong);
        Assert.Contains("klingt gleich", intervals.ResultText, StringComparison.Ordinal);
        Assert.True(intervals.Pads.Names.All.Single(key => key.Note == target).IsCorrect);
        Assert.True(intervals.Pads.Names.All.Single(key => key.Note == alike).IsWrong);

        Tap(intervals, target); // nach der Antwort nur noch zum Ausprobieren
        Assert.True(intervals.IsWrong);
        Assert.Equal(2, _tones.Played.Count);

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
