using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.FileBrowser;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shell;
using JustPractise.App.Tests.Updates;
using JustPractise.App.Timer;
using JustPractise.App.Exercises;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.App.Updates;
using JustPractise.App.Shortcuts;
using JustPractise.App.Tests.Metronome;
using JustPractise.App.Tests.Player;
using JustPractise.Audio;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

using JustPractise.App.Tests.FileBrowser;

namespace JustPractise.App.Tests.Shell;

public sealed class MainWindowViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly FakePlayer _player = new();
    private readonly FakeMetronome _metronome = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly MainWindowViewModel _shell;
    private readonly Exercises.FakeTones _tones = new();
    private readonly Exercises.FakeMidi _midi = new();
    private readonly Timer.FakeAlarm _alarm = new();

    public MainWindowViewModelTests()
    {
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
        var translator = new Translator(TranslationCatalog.Load(null), "en", CultureInfo.GetCultureInfo("en-US"));
        var browser = new FileBrowserViewModel(_memory, new NoPicker(), new FakeRemoveFolderDialog(), new InstrumentScope());
        var developer = new DeveloperMode(_memory);
        var rootGenerator = new RootGeneratorViewModel(_settings, translator, new Random(1));
        var store = new ExerciseStore(_settings, new InstrumentScope());
        var sound = new ExerciseSound(_settings, store, _memory, translator, _tones, _midi, TimeProvider.System);
        var input = new ExerciseInput(_settings, _memory, translator, new PitchTracker(new NoInput(), TimeProvider.System), _midi, sound);
        var player = new PlayerViewModel(_player, new KeyTempoViewModel(translator, _settings, TimeProvider.System), new AnalysisCache(new AppDataLocation(_directory.Path).Analysis()), new InstrumentScope());
        var metronome = new MetronomeViewModel(_metronome, _settings, TimeProvider.System, translator, new Metronome.FakeClickFilePicker(), new InstrumentScope());
        var timer = new TimerViewModel(TimeProvider.System, _settings);
        var tuner = new TunerViewModel(new PitchTracker(new NoInput(), TimeProvider.System), _settings, _memory, translator, TimeProvider.System);
        var tools = new ToolArea(_memory, [rootGenerator, tuner, metronome, timer]);
        var clef = new JustPractise.App.Practice.ClefChoice(store, new InstrumentScope(), translator);
        var trainer = new ScaleTrainer(_settings, translator, rootGenerator, clef, new InstrumentScope(), _metronome, TimeProvider.System);
        var circle = new CircleOfFifthsViewModel(_settings, translator, rootGenerator, sound, clef, new InstrumentScope(), trainer);
        var pane = new LibraryPane(_memory);
        var exercises = new ExercisesViewModel(
            _memory,
            translator,
            new ScaleExerciseViewModel(_settings, store, translator, rootGenerator, new Random(2)),
            new IntervalExerciseViewModel(store, translator, rootGenerator, sound, input, new Random(3)),
            new ChordExerciseViewModel(store, translator, rootGenerator, sound, input, TimeProvider.System, new Random(4)),
            input);
        _shell = new MainWindowViewModel(
            browser,
            player,
            metronome,
            timer,
            tuner,
            rootGenerator,
            new StatusBarViewModel(new NoDevice(), translator, developer),
            new SettingsViewModel(translator, _settings, browser, new UpdatesViewModel(new FakeUpdateService(), translator), developer, new ThemeChoice(_settings), new DisplaySize(_memory),
                new TimerAlarmViewModel(timer, _alarm, _settings, new InstrumentScope(), new FakeClickFilePicker(), TimeProvider.System), metronome, tuner, sound, rootGenerator,
                new ToolStrips(tuner, circle, metronome, timer, _memory, _settings),
                clef, new JustPractise.App.Practice.AnswerTimeChoice(_settings, translator)),
            pane,
            tools,
            new AboutViewModel(translator, new HelpLinks(translator)),
            exercises,
            new ShortcutRunner(player, metronome, timer, tuner, rootGenerator, tools, exercises, pane));
    }

    public async ValueTask DisposeAsync()
    {
        await _shell.Player.FlushAsync();
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    [Fact]
    public async Task LoadsTheFileChosenInTheBrowser()
    {
        _directory.Create(Path.Combine("Musik", "Blues.mp3"));
        _memory.Update(memory => memory with { MusicFolders = [_directory.File("Musik")], LastFolder = _directory.File("Musik") });
        await _shell.Browser.StartAsync();

        await _shell.Browser.ActivateCommand.ExecuteAsync(_shell.Browser.Rows.Single(row => row.IsFile));
        await WaitUntil(() => _shell.Player.IsReady);

        Assert.Contains("load Blues.mp3", _player.Calls);
    }

    [Fact]
    public async Task SendsShortcutsToPlayerAndMetronome()
    {
        await _shell.Player.OpenAsync(new PieceFile(_directory.Path, "Blues", "Blues.mp3"));

        _shell.Execute(ShortcutAction.PlayPause);
        _shell.Execute(ShortcutAction.TempoDown);
        _shell.Execute(ShortcutAction.VolumeDown);
        _shell.Execute(ShortcutAction.SeekForward);
        _shell.Execute(ShortcutAction.MetronomeStartStop);
        _shell.Execute(ShortcutAction.MetronomeMuchFaster);
        _shell.Execute(ShortcutAction.MetronomeSlower);

        Assert.Contains("play", _player.Calls);
        Assert.Contains("seek 5", _player.Calls);
        Assert.Equal(0.95, _player.Tempo);
        Assert.Equal(-1, _player.VolumeDb);
        Assert.True(_metronome.IsRunning);
        Assert.Equal(129, _metronome.Bpm);
    }

    [Fact]
    public async Task PausesThePlayerWhenTheExercisesAreChosen()
    {
        await _shell.Player.OpenAsync(new PieceFile(_directory.Path, "Blues", "Blues.mp3"));
        _shell.Execute(ShortcutAction.PlayPause);
        Assert.True(_shell.Player.IsPlaying);

        _shell.LibraryPane.ShowExercisesCommand.Execute(null);

        Assert.False(_shell.Player.IsPlaying);
        Assert.Contains("pause", _player.Calls);
        Assert.Equal("exercises", _memory.Value.Layout.Sidebar);
    }

    [Fact]
    public void NewRhythmWorksOnlyWhileAnExerciseIsShown()
    {
        var first = _shell.Exercises.Scales.Score;
        _shell.Execute(ShortcutAction.ExerciseNext);
        Assert.Same(first, _shell.Exercises.Scales.Score);

        _shell.LibraryPane.ShowExercisesCommand.Execute(null);
        _shell.Execute(ShortcutAction.ExerciseNext);

        Assert.NotSame(first, _shell.Exercises.Scales.Score);
    }

    [Fact]
    public void KeepsTheWrittenScaleAndSaysHowItSoundsForTheTunersTransposition()
    {
        _settings.Update(settings => settings with
        {
            Exercises = settings.Exercises with { Scales = settings.Exercises.Scales.WithFixedRoot(0, false).WithFixedScale(Core.Exercises.ScaleKind.Major) },
        });
        _shell.Exercises.Scales.Next();
        Assert.Equal("C Major", _shell.Exercises.Scales.TitleText);

        _shell.Tuner.Transposition = 9;

        Assert.Equal("C Major", _shell.Exercises.Scales.TitleText);
        Assert.Equal("in E♭ · sounding E♭ Major", _shell.Exercises.Scales.TranspositionText);
    }

    [Fact]
    public void TheExercisesCrumbOpensTheListEvenWhenCollapsed()
    {
        _shell.LibraryPane.ToggleCommand.Execute(null);

        _shell.OpenExerciseListCommand.Execute(null);

        Assert.False(_shell.LibraryPane.IsCollapsed);
        Assert.True(_shell.LibraryPane.IsExercises);
        Assert.Equal("Scales", _shell.Exercises.SelectedTitle);
    }

    [Fact]
    public void EscClosesTheExerciseSettings()
    {
        _shell.Exercises.Scales.IsSettingsOpen = true;

        Assert.True(_shell.CloseTools());
        Assert.False(_shell.Exercises.Scales.IsSettingsOpen);
    }

    [Fact]
    public void AsksTheWindowToOpenTheSettings()
    {
        var requested = 0;
        _shell.SettingsRequested += (_, _) => requested++;

        _shell.Execute(ShortcutAction.OpenSettings);
        _shell.OpenSettingsCommand.Execute(null);
        Assert.Null(_shell.Settings.StartGroup);
        _shell.OpenSettingsAt(SettingsGroup.Timer);
        Assert.Equal(SettingsGroup.Timer, _shell.Settings.StartGroup);

        Assert.Equal(3, requested);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    [Fact]
    public async Task APathCrumbOpensTheCollapsedLibrary()
    {
        _directory.Create(Path.Combine("Musik", "a.mp3"));
        _memory.Update(memory => memory with { MusicFolders = [_directory.File("Musik")], LastFolder = _directory.File("Musik") });
        await _shell.Browser.StartAsync();
        _shell.LibraryPane.ToggleCommand.Execute(null);
        Assert.True(_shell.LibraryPane.IsCollapsed);

        await _shell.Browser.OpenBreadcrumbCommand.ExecuteAsync(_shell.Browser.Breadcrumbs[0]);

        Assert.False(_shell.LibraryPane.IsCollapsed);
    }

    [Fact]
    public void OpensOneToolAtATimeAndClosesThemAll()
    {
        _shell.Tools.Metronome.OpenCommand.Execute(null);
        _shell.Tools.Timer.OpenCommand.Execute(null);
        Assert.False(_shell.Tools.Metronome.IsOpen);
        Assert.True(_shell.Tools.Timer.IsOpen);

        Assert.True(_shell.CloseTools());
        Assert.False(_shell.Tools.Timer.IsOpen);
        Assert.False(_shell.CloseTools());
    }

    [Fact]
    public void TimerShortcutsStartResetAndChangeTheDuration()
    {
        Assert.Equal(ShortcutAction.TimerStartPause, Shortcut.Match(Avalonia.Input.Key.T, Avalonia.Input.KeyModifiers.None, "t"));
        Assert.Equal(ShortcutAction.TimerReset, Shortcut.Match(Avalonia.Input.Key.T, Avalonia.Input.KeyModifiers.Shift, "T"));
        Assert.Equal(ShortcutAction.TimerLonger, Shortcut.Match(Avalonia.Input.Key.Up, Avalonia.Input.KeyModifiers.Shift, null));
        Assert.Equal(ShortcutAction.TimerShorter, Shortcut.Match(Avalonia.Input.Key.Down, Avalonia.Input.KeyModifiers.Shift, null));

        _shell.Execute(ShortcutAction.TimerLonger);
        Assert.Equal(11, _shell.Timer.CurrentMinutes);
        _shell.Execute(ShortcutAction.TimerStartPause);
        Assert.True(_shell.Timer.IsRunning);
        _shell.Execute(ShortcutAction.TimerReset);
        Assert.False(_shell.Timer.IsRunning);
        Assert.True(_shell.Timer.IsReady);
    }

    [Fact]
    public void STogglesTheTunerAndOnlyOneToolIsOpen()
    {
        Assert.Equal(ShortcutAction.TunerToggle, Shortcut.Match(Avalonia.Input.Key.S, Avalonia.Input.KeyModifiers.None, "s"));

        _shell.Execute(ShortcutAction.TunerToggle);
        Assert.True(_shell.Tuner.IsUnavailable); // im Test gibt es kein Mikrofon

        _shell.Tools.Timer.OpenCommand.Execute(null);
        _shell.Tools.Tuner.OpenCommand.Execute(null);
        Assert.False(_shell.Tools.Timer.IsOpen);
        Assert.True(_shell.Tools.Tuner.IsOpen);
    }

    [Fact]
    public void AsksTheWindowToShowAbout()
    {
        var requests = 0;
        _shell.AboutRequested += (_, _) => requests++;
        _shell.Settings.AboutRequested += (_, _) => requests++;

        _shell.OpenAboutCommand.Execute(null);
        _shell.Settings.OpenAboutCommand.Execute(null);

        Assert.Equal(2, requests);
    }

    [Fact]
    public void OpensAndClosesTheMetronomeSettings()
    {
        _shell.Tools.Metronome.OpenCommand.Execute(null);
        Assert.True(_shell.Tools.Metronome.IsOpen);

        _shell.Tools.Metronome.CloseCommand.Execute(null);
        Assert.False(_shell.Tools.Metronome.IsOpen);
    }

    [Fact]
    public void F11AsksTheWindowToToggleFullScreen()
    {
        var requests = 0;
        _shell.FullScreenToggleRequested += (_, _) => requests++;

        _shell.Execute(ShortcutAction.ToggleFullScreen);

        Assert.Equal(1, requests);
        Assert.Equal(ShortcutAction.ToggleFullScreen, Shortcut.Match(Avalonia.Input.Key.F11, Avalonia.Input.KeyModifiers.None, null));
    }

    [Fact]
    public void StopsTheMetronomeAndClosesItsSettingsWhenItIsSwitchedOff()
    {
        _shell.Execute(ShortcutAction.MetronomeStartStop);
        _shell.Tools.Metronome.OpenCommand.Execute(null);

        _shell.Tools.Metronome.IsOn = false;

        Assert.False(_metronome.IsRunning);
        Assert.False(_shell.Tools.Metronome.IsOpen);
    }

    [Fact]
    public void PausesTheTimerWhenItIsSwitchedOff()
    {
        _shell.Execute(ShortcutAction.TimerStartPause);

        _shell.Tools.Timer.IsOn = false;

        Assert.False(_shell.Timer.IsRunning);
    }

    [Fact]
    public void IgnoresTheShortcutsOfAToolThatIsOff()
    {
        _shell.Tools.Metronome.IsOn = false;

        _shell.Execute(ShortcutAction.MetronomeStartStop);

        Assert.False(_metronome.IsRunning);
    }

    [Fact]
    public void OpensTheSettingsOfTheToolAtAPositionAndClosesThemAgain()
    {
        _shell.Tools.Move(ToolKind.Timer, 0);

        _shell.Execute(ShortcutAction.ToolSettings1);
        Assert.True(_shell.Tools.Timer.IsOpen);

        _shell.Execute(ShortcutAction.ToolSettings4);
        Assert.True(_shell.Tools.Metronome.IsOpen);
        Assert.False(_shell.Tools.Timer.IsOpen);

        _shell.Execute(ShortcutAction.ToolSettings4);
        Assert.False(_shell.Tools.Metronome.IsOpen);

        _shell.Execute(ShortcutAction.ToolSettings2);
        Assert.True(_shell.Tools.RootGenerator.IsOpen);
    }

    [Fact]
    public void CountsOnlyToolsThatAreOnForThePosition()
    {
        _shell.Tools.RootGenerator.IsOn = false;
        _shell.Tools.Tuner.IsOn = false;

        _shell.Execute(ShortcutAction.ToolSettings1);
        Assert.True(_shell.Tools.Metronome.IsOpen);

        _shell.CloseTools();
        _shell.Execute(ShortcutAction.ToolSettings3);
        Assert.False(_shell.Tools.Metronome.IsOpen || _shell.Tools.Timer.IsOpen || _shell.Tools.Tuner.IsOpen);
    }

    [Fact]
    public void DrawsTheNextCardWithK()
    {
        Assert.Equal(ShortcutAction.RootGeneratorDraw, Shortcut.Match(Avalonia.Input.Key.K, Avalonia.Input.KeyModifiers.None, "k"));

        _shell.Execute(ShortcutAction.RootGeneratorDraw);
        Assert.True(_shell.RootGenerator.HasCard);
        Assert.Equal("1 / 12", _shell.RootGenerator.ProgressText);

        _shell.Tools.RootGenerator.IsOn = false;
        _shell.Execute(ShortcutAction.RootGeneratorDraw);
        Assert.Equal("1 / 12", _shell.RootGenerator.ProgressText);
    }

    [Fact]
    public void ClosesTheRootGeneratorSettingsWhenItIsSwitchedOffButKeepsTheDeck()
    {
        _shell.RootGenerator.Draw();
        var card = _shell.RootGenerator.CardText;
        _shell.Tools.RootGenerator.Open();
        Assert.True(_shell.Tools.RootGenerator.IsOpen);

        _shell.Tools.RootGenerator.IsOn = false;

        Assert.False(_shell.Tools.RootGenerator.IsOpen);
        Assert.Equal(card, _shell.RootGenerator.CardText);
    }

    private sealed class NoInput : IAudioInput
    {
        public string? DeviceName => null;

        public int SampleRate => 48000;

        public IReadOnlyList<string> DeviceNames() => [];

        public bool Open(string? deviceName, InputRing ring) => false;

        public void Close()
        {
        }
    }

    private sealed class NoPicker : IFolderPicker
    {
        public Task<string?> PickFolderAsync() => Task.FromResult<string?>(null);
    }

    [Fact]
    public void PlaysAndSolvesTheChordOnlyWhileItIsShown()
    {
        _shell.Execute(ShortcutAction.ExercisePlayTarget);
        Assert.Empty(_tones.Played);

        _shell.LibraryPane.ShowExercises();
        _shell.Exercises.SelectCommand.Execute(_shell.Exercises.Items.Single(item => item.Kind == ExerciseKind.Chords));
        Assert.True(_midi.IsRunning);
        Assert.Equal("Chords", _shell.Exercises.SelectedTitle);

        _shell.Execute(ShortcutAction.ExercisePlayTarget);
        Assert.Equal(_shell.Exercises.Chords.Task.Tones.Count, _tones.Played.Count);

        _shell.Execute(ShortcutAction.ExerciseShowSolution);
        Assert.True(_shell.Exercises.Chords.IsRevealed);

        _shell.LibraryPane.ShowLibrary();
        Assert.False(_midi.IsRunning);
    }

    private sealed class NoDevice : IAudioDevice
    {
        public IReadOnlyList<string> DeviceNames() => [];

        public bool UseDevice(string? name) => false;

        public bool IsAvailable => false;

        public string? Name => null;

        public long LateCallbacks => 0;

        public void SetMasterVolume(double volumeDb)
        {
        }
    }
}
