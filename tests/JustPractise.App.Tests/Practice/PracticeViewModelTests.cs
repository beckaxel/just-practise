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
using JustPractise.Storage;

namespace JustPractise.App.Tests.Practice;

public sealed class PracticeViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly InstrumentScope _scope = new();
    private readonly FakeMidi _midi = new();
    private readonly SteppedTime _time = new();
    private DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;

    public PracticeViewModelTests()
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

    private (PracticeViewModel Practice, ScaleSetup Setup, ScalePractice Scales, RootGeneratorViewModel Cards) Create()
    {
        var translator = new Translator(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("en-US"));
        var store = new ExerciseStore(_settings, _scope);
        var cards = new RootGeneratorViewModel(_settings, translator, new Random(1));
        var setup = new ScaleSetup(store, translator, cards, _memory, _scope);
        var scales = new ScalePractice(_settings, store, setup, translator, cards, _scope, new Random(2));
        var sound = new ExerciseSound(_settings, store, _memory, translator, new FakeTones(), _midi, _time);
        var input = new ExerciseInput(_settings, store, _memory, translator, new PitchTracker(new ToneInput(), _time), _midi, sound);
        return (new PracticeViewModel(translator, store, _memory, input, [scales]), setup, scales, cards);
    }

    private static void Only(ScaleSetup setup, int key, ScaleKind kind)
    {
        setup.Keys.SelectNoneCommand.Execute(null);
        setup.Keys.Keys.Single(choice => choice.Key == key).ToggleCommand.Execute(null);
        setup.SelectNoScalesCommand.Execute(null);
        setup.Scales.Single(choice => choice.Value.Equals(kind)).IsSelected = true;
    }

    [Fact]
    public async Task BeginsWithTheSetupWithoutWritingSettings()
    {
        var (practice, setup, scales, _) = Create();
        await _settings.FlushAsync();

        Assert.False(practice.IsRunning);
        Assert.True(practice.StartCommand.CanExecute(null));
        Assert.Null(scales.Score);
        Assert.NotNull(setup.Example);
        Assert.Equal("alle Tonarten · 4 Tonleitern · Schrittweise · Ein Takt, der sich wiederholt", setup.Summary);
        Assert.False(File.Exists(_directory.File("settings.json")));
    }

    [Fact]
    public void PlaysWhatWasChosenAndGoesBackToTheSetup()
    {
        var (practice, setup, scales, _) = Create();
        Only(setup, 2, ScaleKind.Dorian);
        setup.Motions.Single(motion => motion.Value == (int)ScaleMotion.Thirds).SelectCommand.Execute(null);
        setup.Octaves[1].SelectCommand.Execute(null);
        Assert.Equal("D · Dorisch · In Terzen · zwei Oktaven · Ein Takt, der sich wiederholt", setup.Summary);

        setup.Scales.Single(choice => choice.Value.Equals(ScaleKind.Blues)).IsSelected = true;
        Assert.Equal("2 Aufgaben", practice.CountText);
        setup.Scales.Single(choice => choice.Value.Equals(ScaleKind.Blues)).IsSelected = false;
        Assert.Equal("1 Aufgabe", practice.CountText);

        practice.StartCommand.Execute(null);
        Assert.True(practice.IsRunning);
        Assert.Equal("D Dorisch", scales.TitleText);
        Assert.Equal(("Aufgabe 1 von 1", "Fertig"), (practice.ProgressText, practice.NextText));
        Assert.Equal(58, scales.Score!.Bars.Sum(bar => bar.Events.Count(item => !item.IsRest)));

        practice.ChangeSetupCommand.Execute(null);
        Assert.False(practice.IsRunning);
        Assert.False(practice.CanResume); // noch keine Aufgabe erledigt
        var first = scales.Score;
        practice.Next();
        Assert.Same(first, scales.Score);

        practice.StartCommand.Execute(null);
        practice.SelectCommand.Execute(practice.Items[0]);
        Assert.False(practice.IsRunning);
    }

    [Fact]
    public void NeedsAKeyAndAScaleAndKeepsTheLastValidChoice()
    {
        var (practice, setup, _, _) = Create();
        Only(setup, 2, ScaleKind.Dorian);

        setup.Keys.SelectNoneCommand.Execute(null);
        Assert.Equal((false, "Wähle mindestens eine Tonart."), (practice.StartCommand.CanExecute(null), setup.MissingText));
        setup.Keys.SelectUpToOneCommand.Execute(null);
        setup.SelectNoScalesCommand.Execute(null);
        Assert.Equal((false, "Wähle mindestens eine Tonleiter."), (practice.StartCommand.CanExecute(null), setup.MissingText));

        var again = Create().Setup;
        Assert.True(again.IsComplete);
        Assert.Equal([0, 7, 5], again.Keys.Selected);
        Assert.Equal([ScaleKind.Dorian], again.Value.EffectiveScales);
    }

    [Fact]
    public void EveryCombinationComesUpOnceThenTheRunIsOver()
    {
        _settings.Update(value => value with { Exercises = value.Exercises with { Scales = value.Exercises.Scales.WithRootGeneratorRoot().WithKeys([0, 7]) } });
        var (practice, _, scales, cards) = Create();
        Assert.Equal("8 Aufgaben", practice.CountText);
        practice.StartCommand.Execute(null);
        var titles = new List<string>();
        for (var i = 1; i <= 8; i++)
        {
            Assert.Equal(($"Aufgabe {i} von 8", i == 8 ? "Fertig" : "Weiter"), (practice.ProgressText, practice.NextText));
            titles.Add(scales.TitleText);
            var before = scales.Score;
            cards.Draw();
            Assert.Same(before, scales.Score); // der Grundton-Generator spielt keine Rolle
            Assert.False(practice.IsFinished);
            practice.Next();
        }

        Assert.Equal(8, titles.Distinct().Count());
        Assert.All(titles, title => Assert.Contains(title[0], "CG"));
        Assert.Equal((true, "Du hast alles einmal gespielt: 8 Aufgaben."), (practice.IsFinished, practice.FinishedText));
        Assert.False(practice.NextCommand.CanExecute(null));
        practice.Next();
        Assert.True(practice.IsFinished);

        practice.ConfirmCommand.Execute(null);
        Assert.Equal((false, false, false), (practice.IsFinished, practice.IsRunning, practice.CanResume));
        Assert.Equal(PracticeRun.None, scales.Run);
    }

    [Fact]
    public async Task AnInterruptedRunGoesOnAfterARestart()
    {
        var (practice, setup, scales, _) = Create();
        setup.Keys.SelectUpToOneCommand.Execute(null);
        practice.StartCommand.Execute(null);
        practice.Next();
        practice.Next();
        var (title, tasks) = (scales.TitleText, scales.Run.Tasks);
        await _settings.FlushAsync();

        _settings = Open();
        (practice, setup, scales, _) = Create();
        Assert.False(practice.IsRunning);
        Assert.Equal((true, "Aufgabe 3 von 12"), (practice.CanResume, practice.ProgressText));

        // Andere Aufgaben passen nicht zum Durchlauf, dieselben wieder schon; der Rhythmus spielt keine Rolle.
        setup.Keys.SelectUpToThreeCommand.Execute(null);
        Assert.False(practice.CanResume);
        setup.Keys.SelectNoneCommand.Execute(null);
        Assert.False(practice.CanResume);
        setup.Keys.SelectUpToOneCommand.Execute(null);
        setup.Levels[4].SelectCommand.Execute(null);
        Assert.True(practice.CanResume);

        practice.ResumeCommand.Execute(null);
        Assert.Equal((true, title), (practice.IsRunning, scales.TitleText));
        Assert.Equal(tasks, scales.Run.Tasks);

        practice.ChangeSetupCommand.Execute(null);
        practice.StartCommand.Execute(null);
        Assert.Equal((0, 12), (scales.Run.Position, scales.Run.Tasks.Count));
        Assert.NotEqual(tasks, scales.Run.Tasks);
    }

    [Fact]
    public void IonianAndAeolianFollowMajorAndMinorAndCountOnce()
    {
        var (practice, setup, _, _) = Create();
        Only(setup, 0, ScaleKind.Dorian);
        var ionian = setup.ScaleGroups[2].Choices[0];
        var major = setup.ScaleGroups[0].Choices[0];
        Assert.Equal(("Ionisch (= Dur)", "Dur"), (ionian.Label, major.Label));

        ionian.IsSelected = true;
        Assert.True(major.IsSelected);
        Assert.Equal("2 Aufgaben", practice.CountText);
        major.IsSelected = false;
        Assert.False(ionian.IsSelected);
        Assert.Equal("1 Aufgabe", practice.CountText);

        setup.Scales.Single(choice => choice.Value.Equals(ScaleKind.NaturalMinor)).IsSelected = true;
        Assert.True(setup.ScaleGroups[2].Choices.Single(choice => choice.Label == "Äolisch (= Moll)").IsSelected);
        Assert.True(Create().Setup.ScaleGroups[2].Choices.Single(choice => choice.Label == "Äolisch (= Moll)").IsSelected);
    }

    [Fact]
    public async Task OnlyTheSimplestGroupsAreOpenUntilOneIsToggled()
    {
        var (_, setup, _, _) = Create();
        Assert.Equal([true, false, false, false], setup.ScaleGroups.Select(group => group.Header.IsOpen));
        Assert.Equal([true, false, false], setup.MotionGroups.Select(group => group.Header.IsOpen));
        Assert.Equal([ScaleMotion.RepeatedFour, ScaleMotion.Repeated, ScaleMotion.Steps], setup.MotionGroups[0].Motions.Select(motion => (ScaleMotion)motion.Value));
        Assert.Equal(Enum.GetValues<ScaleMotion>(), setup.Motions.Select(motion => (ScaleMotion)motion.Value).Order());

        setup.ScaleGroups[2].Header.ToggleCommand.Execute(null);
        setup.MotionGroups[0].Header.ToggleCommand.Execute(null);
        await _memory.FlushAsync();
        var stored = new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device).Load().Value.Layout.Groups;
        Assert.Equal([("scales.modes", true), ("scales.motion.stepwise", false)], stored.Select(group => (group.Key, group.Value)).Order());

        var again = Create().Setup;
        Assert.Equal([true, false, true, false], again.ScaleGroups.Select(group => group.Header.IsOpen));
        Assert.Equal([false, false, false], again.MotionGroups.Select(group => group.Header.IsOpen));

        again.ScaleGroups[2].Header.ToggleCommand.Execute(null);
        again.MotionGroups[0].Header.ToggleCommand.Execute(null);
        Assert.True(_memory.Value.Layout.IsDefault);
    }

    [Fact]
    public void AClosedGroupTellsWhatIsChosenInIt()
    {
        var (_, setup, _, _) = Create();
        Only(setup, 0, ScaleKind.Major);
        setup.Scales.Single(choice => choice.Value.Equals(ScaleKind.Dorian)).IsSelected = true;
        setup.Motions.Single(motion => motion.Value == (int)ScaleMotion.Triads).SelectCommand.Execute(null);

        Assert.Equal(["Dur", "", "Ionisch (= Dur), Dorisch", ""], setup.ScaleGroups.Select(group => group.Header.Selection));
        Assert.Equal(["", "", "In Dreiklängen"], setup.MotionGroups.Select(group => group.Header.Selection));
    }

    [Fact]
    public void OffersTwoOctavesOnlyIfTheInstrumentHasThem()
    {
        var (practice, setup, scales, _) = Create();
        setup.Octaves[1].SelectCommand.Execute(null);
        Assert.Equal((true, true, ""), (setup.Octaves[1].IsEnabled, setup.Octaves[1].IsSelected, setup.RangeHint));

        _scope.Range = new NoteRange(60, 81); // Sopran
        Assert.Equal((false, false, true), (setup.Octaves[1].IsEnabled, setup.Octaves[1].IsSelected, setup.Octaves[0].IsSelected));
        Assert.Equal("Mit dieser Auswahl passen zwei Oktaven nicht in den Tonumfang deines Instruments.", setup.RangeHint);
        Assert.DoesNotContain("zwei Oktaven", setup.Summary, StringComparison.Ordinal);

        _scope.Range = new NoteRange(58, 89); // Altsaxofon: zwei Oktaven von B3 bis F4
        Assert.Equal((true, true), (setup.Octaves[1].IsEnabled, setup.Octaves[1].IsSelected));
        Assert.Equal("Was nicht über zwei Oktaven in den Tonumfang deines Instruments passt, kommt über eine.", setup.RangeHint);
        Only(setup, 7, ScaleKind.Major);
        Assert.False(setup.Octaves[1].IsEnabled);
        Only(setup, 0, ScaleKind.Major);
        Assert.Equal((true, ""), (setup.Octaves[1].IsEnabled, setup.RangeHint));
        setup.Motions.Single(motion => motion.Value == (int)ScaleMotion.SeventhChords).SelectCommand.Execute(null);
        Assert.False(setup.Octaves[1].IsEnabled); // Vierklänge reichen weit über den oberen Grundton hinaus
        setup.Motions.Single(motion => motion.Value == (int)ScaleMotion.Steps).SelectCommand.Execute(null);

        practice.StartCommand.Execute(null);
        Assert.Equal(30, Notes());
        _scope.Range = new NoteRange(60, 81);
        Assert.Equal(16, Notes());

        int Notes() => scales.Score!.Bars.Sum(bar => bar.Events.Count(item => !item.IsRest));
    }

    [Fact]
    public void CountsMoreThanAHundredTasksOnlyRoughly()
    {
        var (practice, setup, _, _) = Create();
        Assert.Equal("48 Aufgaben", practice.CountText);
        setup.SelectAllScalesCommand.Execute(null);
        Assert.Equal("> 100 Aufgaben", practice.CountText);
        Assert.Equal(ScaleKinds.All, setup.Scales.Select(choice => (ScaleKind)choice.Value).Order());
        Assert.Equal([4, 3, 7, 8], setup.ScaleGroups.Select(group => group.Choices.Count));
    }

    [Fact]
    public void ShowsTheExampleForTheChosenLevel()
    {
        var (_, setup, _, _) = Create();
        setup.Levels[0].SelectCommand.Execute(null);
        Assert.All(setup.Example!.Bars.SelectMany(bar => bar.Events), item => Assert.Equal(2, item.Length));

        // Synkopen sind zu sehen: ein Ton, der zwischen zwei Schlägen beginnt und über den nächsten klingt.
        foreach (var motion in setup.Motions)
        {
            motion.SelectCommand.Execute(null);
            Assert.Equal(28, setup.Example!.Bars.SelectMany(bar => bar.Events).First(item => !item.IsRest).Note!.Value.Step); // immer ab C4
            foreach (var level in setup.Levels.Skip(3))
            {
                level.SelectCommand.Execute(null);
                Assert.Contains(setup.Example!.Bars[0].Events, item => !item.IsRest && item.Start % 2 == 1 && item.Length == 2);
            }
        }

        Assert.Equal([5], setup.Levels.Where(level => level.IsSelected).Select(level => level.Value));
    }
}
