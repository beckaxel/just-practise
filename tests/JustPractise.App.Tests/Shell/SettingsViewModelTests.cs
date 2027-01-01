using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Metronome;
using JustPractise.App.Tests.Metronome;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.FileBrowser;
using JustPractise.App.Localization;
using JustPractise.App.Shell;
using JustPractise.App.Tests.Updates;
using JustPractise.App.Updates;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

using JustPractise.App.Tests.FileBrowser;

namespace JustPractise.App.Tests.Shell;

public sealed class SettingsViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), null, CultureInfo.GetCultureInfo("en-US"));

    public SettingsViewModelTests()
    {
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private SettingsViewModel Create()
    {
        var time = TimeProvider.System;
        var scope = new InstrumentScope();
        var picker = new FakeClickFilePicker();
        var metronome = new MetronomeViewModel(new FakeMetronome(), _settings, time, _translator, picker, scope);
        var tuner = new TunerViewModel(new PitchTracker(new Tuner.ToneInput(), time), _settings, _memory, _translator, time);
        var timer = new TimerViewModel(time, _settings);
        var rootGenerator = new RootGeneratorViewModel(_settings, _translator, new Random(1));
        var sound = new ExerciseSound(_settings, new ExerciseStore(_settings, scope), _memory, _translator, new Exercises.FakeTones(), new Exercises.FakeMidi(), time);
        var clef = new JustPractise.App.Practice.ClefChoice(new ExerciseStore(_settings, scope), scope, _translator);
        return new SettingsViewModel(
            _translator,
            _settings,
            new FileBrowserViewModel(_memory, new NoPicker(), new FakeRemoveFolderDialog(), scope),
            new UpdatesViewModel(new FakeUpdateService(), _translator),
            new DeveloperMode(_memory),
            new ThemeChoice(_settings),
            new DisplaySize(_memory),
            new TimerAlarmViewModel(timer, new Timer.FakeAlarm(), _settings, scope, picker, time),
            metronome,
            tuner,
            sound,
            rootGenerator,
            new ToolStrips(tuner, metronome, timer, _memory),
            clef,
            new JustPractise.App.Practice.AnswerTimeChoice(_settings, _translator));
    }

    [Fact]
    public void AtMostOneToolIsExpanded()
    {
        var strips = Create().Strips;
        Assert.Equal((false, false), Expanded(strips));
        strips.Tuner.ToggleExpandedCommand.Execute(null);
        Assert.Equal((true, false), Expanded(strips));
        strips.Metronome.ToggleExpandedCommand.Execute(null);
        Assert.Equal((false, true), Expanded(strips));
        Assert.Equal((false, true), Expanded(Create().Strips)); // bleibt gemerkt
        Assert.True(strips.Collapse());
        Assert.Equal((false, false), Expanded(strips));
        Assert.False(strips.Collapse());
    }

    [Fact]
    public void EachModeKeepsItsOwnExpandedTool()
    {
        var strips = Create().Strips;
        strips.Tuner.ToggleExpandedCommand.Execute(null);
        strips.ShowMode(AppMode.Technique);
        Assert.Equal((false, false), Expanded(strips));
        strips.Metronome.ToggleExpandedCommand.Execute(null);
        strips.ShowMode(AppMode.PlayAlong);
        Assert.Equal((true, false), Expanded(strips));
        strips.ShowMode(AppMode.Technique);
        Assert.Equal((false, true), Expanded(strips));
    }

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, false, false)] // zu bleibt, was man nicht sieht
    public void OfSeveralRememberedAsExpandedOnlyOneStaysOpen(bool tunerShown, bool metronomeShown, bool tunerOpen, bool metronomeOpen)
    {
        var expanded = ToolStripState.Default with { Expanded = true };
        _memory.Update(memory => memory
            .WithToolStrip("tuner", expanded with { Shown = tunerShown ? null : false })
            .WithToolStrip("metronome", expanded with { Shown = metronomeShown ? null : false }));
        Assert.Equal((tunerOpen, metronomeOpen), Expanded(Create().Strips));
    }

    private static (bool Tuner, bool Metronome) Expanded(ToolStrips strips) => (strips.Tuner.IsExpanded, strips.Metronome.IsExpanded);

    [Fact]
    public void TheTimeToTheNextTaskHasFixedChoices()
    {
        var times = Create().AnswerTime.Times;
        Assert.Equal([1500, 2000, 2500, 3000, 4000, 5000], times.Options.Select(option => option.Value));
        Assert.Equal((3000, "3 s"), (times.Value, times.CurrentText));

        times.Options[2].SelectCommand.Execute(null);
        Assert.Equal(TimeSpan.FromSeconds(2.5), _settings.Value.EffectiveAnswerTime);
        Assert.Equal(2500, Create().AnswerTime.Times.Value);
        times.Options[3].SelectCommand.Execute(null);
        Assert.Null(_settings.Value.AnswerSeconds);
        Assert.Equal(TimeSpan.FromSeconds(3), (_settings.Value with { AnswerSeconds = 7 }).EffectiveAnswerTime);
    }

    [Fact]
    public async Task TurnsTheDeveloperModeOnAndOffAndSavesItForThisComputer()
    {
        var settings = Create();
        Assert.False(settings.Developer.IsEnabled);

        settings.Developer.IsEnabled = true;
        await _memory.FlushAsync();
        Assert.True(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device).Load().Value.Developer.Enabled);

        settings.Developer.IsEnabled = false;
        await _memory.FlushAsync();
        Assert.False(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device).Load().Value.Developer.Enabled);
    }

    [Fact]
    public void OffersTheSystemLanguageFirstAndSelectsItByDefault()
    {
        var settings = Create();

        Assert.True(settings.Languages[0].IsSystem);
        Assert.Contains(settings.Languages, choice => choice.Code == "de");
        Assert.Contains(settings.Languages, choice => choice.Code == "en");
        Assert.True(settings.Language.IsSystem);
    }

    [Fact]
    public async Task SwitchesTheLanguageAtOnceAndSavesIt()
    {
        var settings = Create();

        settings.Language = settings.Languages.Single(choice => choice.Code == "de");
        await _settings.FlushAsync();

        Assert.Equal("de", _translator.Language);
        Assert.Equal("de", new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings).Load().Value.Language.Ui);

        settings.Language = settings.Languages[0];
        Assert.Equal("en", _translator.Language); // wie das System (hier englisch)
        Assert.Null(_settings.Value.Language.Ui);
    }

    [Fact]
    public void SelectsTheSavedLanguage()
    {
        _settings.Update(value => value with { Language = new LanguageSettings { Ui = "de" } });

        Assert.Equal("de", Create().Language.Code);
    }

    [Fact]
    public void RequestsClosing()
    {
        var settings = Create();
        var closed = false;
        settings.CloseRequested += (_, _) => closed = true;

        settings.CloseCommand.Execute(null);

        Assert.True(closed);
    }

    private sealed class NoPicker : IFolderPicker
    {
        public Task<string?> PickFolderAsync() => Task.FromResult<string?>(null);
    }
}
