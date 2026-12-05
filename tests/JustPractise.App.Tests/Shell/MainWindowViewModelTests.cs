using System.Globalization;
using JustPractise.App.FileBrowser;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shell;
using JustPractise.App.Tests.Updates;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.App.Updates;
using JustPractise.App.Workspace;
using JustPractise.App.Shortcuts;
using JustPractise.App.Tests.Metronome;
using JustPractise.App.Tests.Player;
using JustPractise.Audio;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Workspace;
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

    public MainWindowViewModelTests()
    {
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
        var translator = new Translator(TranslationCatalog.Load(null), "en", CultureInfo.GetCultureInfo("en-US"));
        var browser = new FileBrowserViewModel(_memory, new NoPicker(), new FakeRemoveFolderDialog());
        var developer = new DeveloperMode(_memory);
        var player = new PlayerViewModel(_player);
        var metronome = new MetronomeViewModel(_metronome, _settings, TimeProvider.System, translator, new Metronome.FakeClickFilePicker());
        var timer = new TimerViewModel(TimeProvider.System, _settings);
        var tuner = new TunerViewModel(new PitchTracker(new NoInput(), TimeProvider.System), _settings, _memory, translator, TimeProvider.System);
        _shell = new MainWindowViewModel(
            browser,
            player,
            metronome,
            timer,
            tuner,
            new StatusBarViewModel(new NoDevice(), translator, developer),
            new SettingsViewModel(translator, _settings, browser, new UpdatesViewModel(new FakeUpdateService(), translator), developer),
            new Sidebar(_memory),
            new WorkspaceViewModel(_memory, player, metronome, tuner, timer),
            new AboutViewModel(translator));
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
    public void AsksTheWindowToOpenTheSettings()
    {
        var requested = 0;
        _shell.SettingsRequested += (_, _) => requested++;

        _shell.Execute(ShortcutAction.OpenSettings);
        _shell.OpenSettingsCommand.Execute(null);

        Assert.Equal(2, requested);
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
    public async Task APathCrumbOpensTheCollapsedLibraryInItsTab()
    {
        _directory.Create(Path.Combine("Musik", "a.mp3"));
        _memory.Update(memory => memory with { MusicFolders = [_directory.File("Musik")], LastFolder = _directory.File("Musik") });
        await _shell.Browser.StartAsync();
        _shell.Sidebar.ShowToolsTabCommand.Execute(null);
        _shell.Sidebar.ToggleCommand.Execute(null);
        Assert.True(_shell.Sidebar.IsCollapsed);

        await _shell.Browser.OpenBreadcrumbCommand.ExecuteAsync(_shell.Browser.Breadcrumbs[0]);

        Assert.False(_shell.Sidebar.IsCollapsed);
        Assert.True(_shell.Sidebar.IsLibrary);
    }

    [Fact]
    public void StartsWithTheDefaultLayout()
    {
        Assert.Equal(
            [ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer, ToolKind.Player],
            _shell.Workspace.Tiles.Select(tile => tile.Kind));
        Assert.Same(_shell.Player, _shell.Workspace[ToolKind.Player]!.Tool);
        Assert.Same(_shell.Timer, _shell.Workspace[ToolKind.Timer]!.Tool);
    }

    [Fact]
    public void OpensTheSettingsOfSeveralToolsAndEscClosesThemAll()
    {
        _shell.Workspace[ToolKind.Metronome]!.ToggleSettingsCommand.Execute(null);
        _shell.Execute(ShortcutAction.TimerSettings);
        Assert.True(_shell.Workspace[ToolKind.Metronome]!.IsSettingsOpen);
        Assert.True(_shell.Workspace[ToolKind.Timer]!.IsSettingsOpen);

        Assert.True(_shell.CloseTools());
        Assert.False(_shell.Workspace[ToolKind.Metronome]!.IsSettingsOpen);
        Assert.False(_shell.Workspace[ToolKind.Timer]!.IsSettingsOpen);
        Assert.False(_shell.CloseTools());
    }

    [Fact]
    public void SwitchingAToolOffRemovesItsTileStopsItAndIgnoresItsShortcuts()
    {
        _shell.Execute(ShortcutAction.MetronomeStartStop);
        Assert.True(_shell.Metronome.IsRunning);

        _shell.Workspace.MetronomeSwitch.IsOn = false;

        Assert.False(_shell.Workspace.IsOn(ToolKind.Metronome));
        Assert.DoesNotContain(_shell.Workspace.Tiles, tile => tile.Kind == ToolKind.Metronome);
        Assert.False(_shell.Metronome.IsRunning);
        _shell.Execute(ShortcutAction.MetronomeStartStop);
        Assert.False(_shell.Metronome.IsRunning);
    }

    [Fact]
    public void SwitchingTheTimerOffPausesIt()
    {
        _shell.Execute(ShortcutAction.TimerStartPause);
        _shell.Workspace.TimerSwitch.IsOn = false;

        Assert.False(_shell.Timer.IsRunning);
    }

    [Fact]
    public void ThePlayerCannotBeSwitchedOff()
    {
        _shell.Workspace.PlayerSwitch.IsOn = false;

        Assert.True(_shell.Workspace.PlayerSwitch.IsOn);
        Assert.False(_shell.Workspace.PlayerSwitch.CanSwitch);
        Assert.True(_shell.Workspace.IsOn(ToolKind.Player));
    }

    [Theory]
    [InlineData(Avalonia.Input.Key.D1, ShortcutAction.ShowPlayer)]
    [InlineData(Avalonia.Input.Key.D2, ShortcutAction.ShowTimer)]
    [InlineData(Avalonia.Input.Key.NumPad3, ShortcutAction.ShowMetronome)]
    [InlineData(Avalonia.Input.Key.D4, ShortcutAction.ShowTuner)]
    public void NumbersShowTheTools(Avalonia.Input.Key key, ShortcutAction action) =>
        Assert.Equal(action, Shortcut.Match(key, Avalonia.Input.KeyModifiers.None, null));

    [Fact]
    public void ANumberSwitchesAToolBackOnAndAsksToScrollToIt()
    {
        var shown = new List<ToolKind>();
        _shell.Workspace.ShowRequested += (_, tool) => shown.Add(tool);
        _shell.Workspace.TimerSwitch.IsOn = false;

        _shell.Execute(ShortcutAction.ShowTimer);

        Assert.True(_shell.Workspace.TimerSwitch.IsOn);
        Assert.Equal(ToolKind.Timer, _shell.Workspace.Tiles[^1].Kind);
        Assert.Equal([ToolKind.Timer], shown);
    }

    [Fact]
    public async Task RemembersTheLayoutAndTheLastSizeOfAToolThatIsOff()
    {
        _shell.Workspace[ToolKind.Metronome]!.Columns = 3;
        _shell.Workspace[ToolKind.Metronome]!.Rows = 3;
        _shell.Workspace.MetronomeSwitch.IsOn = false;
        await _memory.FlushAsync();

        var next = new WorkspaceViewModel(_memory, _shell.Player, _shell.Metronome, _shell.Tuner, _shell.Timer);
        Assert.Equal([ToolKind.Tuner, ToolKind.Timer, ToolKind.Player], next.Tiles.Select(tile => tile.Kind));
        Assert.False(next.MetronomeSwitch.IsOn);

        next.MetronomeSwitch.IsOn = true;
        var metronome = next[ToolKind.Metronome]!;
        Assert.Equal((3, 3), (metronome.Columns, metronome.Rows));
        Assert.Same(metronome, next.Tiles[^1]);
    }

    [Fact]
    public void RestoringTheDefaultLayoutSwitchesEverythingOnAndStoresNothing()
    {
        _shell.Workspace.TunerSwitch.IsOn = false;
        _shell.Workspace[ToolKind.Player]!.Rows = 5;

        _shell.Workspace.ResetLayoutCommand.Execute(null);

        Assert.Equal(WorkspaceLayout.Default.Tiles, _shell.Workspace.Tiles.Select(tile => new ToolTile(tile.Kind, tile.Columns, tile.Rows)));
        Assert.True(_shell.Workspace.TunerSwitch.IsOn);
        Assert.True(_memory.Value.Workspace.IsDefault);
    }

    [Fact]
    public void ArrangingClosesTheSettingsAndMarksEveryTileEvenNewOnes()
    {
        var workspace = _shell.Workspace;
        workspace[ToolKind.Metronome]!.IsSettingsOpen = true;
        workspace.TimerSwitch.IsOn = false;

        workspace.ToggleArrangingCommand.Execute(null);
        workspace.TimerSwitch.IsOn = true;

        Assert.All(workspace.Tiles, tile => Assert.True(tile.IsArranging));
        Assert.False(workspace[ToolKind.Metronome]!.IsSettingsOpen);
        Assert.True(workspace.FinishArranging());
        Assert.All(workspace.Tiles, tile => Assert.False(tile.IsArranging));
        Assert.False(workspace.FinishArranging());
    }

    [Fact]
    public void MovesATileAndStoresTheOrder()
    {
        var workspace = _shell.Workspace;

        workspace.Move(workspace[ToolKind.Player]!, 0);

        Assert.Equal([ToolKind.Player, ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer], workspace.Tiles.Select(tile => tile.Kind));
        Assert.Equal(["player", "tuner", "metronome", "timer"], _memory.Value.Workspace.Tiles!.Select(tile => tile.Tool));
    }

    [Fact]
    public void ResizesATileWithinTheGridAndTheToolsMinimum()
    {
        var workspace = _shell.Workspace;
        var metronome = workspace[ToolKind.Metronome]!;

        workspace.Resize(metronome, 3, 3);
        Assert.Equal("3 × 3", metronome.SizeText);
        Assert.Equal(3, _memory.Value.Workspace.Tiles!.Single(tile => tile.Tool == "metronome").Rows);

        workspace.Resize(metronome, 9, 0);
        Assert.Equal((6, 2), (metronome.Columns, metronome.Rows));
    }

    [Fact]
    public void InsertsAToolFromTheListAtAPlaceOrMovesItThere()
    {
        var workspace = _shell.Workspace;
        workspace.TunerSwitch.IsOn = false;

        workspace.Insert(ToolKind.Tuner, 1);
        Assert.Equal([ToolKind.Metronome, ToolKind.Tuner, ToolKind.Timer, ToolKind.Player], workspace.Tiles.Select(tile => tile.Kind));
        Assert.True(workspace.TunerSwitch.IsOn);

        workspace.Insert(ToolKind.Player, 0);
        Assert.Equal(ToolKind.Player, workspace.Tiles[0].Kind);
    }

    [Fact]
    public void TheCrossRemovesAToolButNotThePlayer()
    {
        var workspace = _shell.Workspace;

        workspace.RemoveTileCommand.Execute(workspace[ToolKind.Timer]);
        workspace.RemoveTileCommand.Execute(workspace[ToolKind.Player]);

        Assert.False(workspace.TimerSwitch.IsOn);
        Assert.True(workspace.IsOn(ToolKind.Player));
        Assert.False(workspace[ToolKind.Player]!.CanRemove);
    }

    [Fact]
    public void ThePlayerHasNoSettingsInItsTile()
    {
        var player = _shell.Workspace[ToolKind.Player]!;
        player.ToggleSettingsCommand.Execute(null);

        Assert.False(player.HasSettings);
        Assert.False(player.IsSettingsOpen);
    }

    [Theory]
    [InlineData(Avalonia.Input.Key.D2, ShortcutAction.TimerSettings)]
    [InlineData(Avalonia.Input.Key.D3, ShortcutAction.MetronomeSettings)]
    [InlineData(Avalonia.Input.Key.NumPad4, ShortcutAction.TunerSettings)]
    public void CtrlWithANumberTogglesTheSettingsOfATool(Avalonia.Input.Key key, ShortcutAction action)
    {
        Assert.Equal(action, Shortcut.Match(key, Avalonia.Input.KeyModifiers.Control, null));
        Assert.Null(Shortcut.Match(Avalonia.Input.Key.D1, Avalonia.Input.KeyModifiers.Control, null));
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
    public void STogglesTheTunerAndItsSettingsOpenWithCtrl4()
    {
        Assert.Equal(ShortcutAction.TunerToggle, Shortcut.Match(Avalonia.Input.Key.S, Avalonia.Input.KeyModifiers.None, "s"));

        _shell.Execute(ShortcutAction.TunerToggle);
        Assert.True(_shell.Tuner.IsUnavailable); // im Test gibt es kein Mikrofon

        _shell.Execute(ShortcutAction.TunerSettings);
        Assert.True(_shell.Workspace[ToolKind.Tuner]!.IsSettingsOpen);
        _shell.Execute(ShortcutAction.TunerSettings);
        Assert.False(_shell.Workspace[ToolKind.Tuner]!.IsSettingsOpen);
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
    public void F11AsksTheWindowToToggleFullScreen()
    {
        var requests = 0;
        _shell.FullScreenToggleRequested += (_, _) => requests++;

        _shell.Execute(ShortcutAction.ToggleFullScreen);

        Assert.Equal(1, requests);
        Assert.Equal(ShortcutAction.ToggleFullScreen, Shortcut.Match(Avalonia.Input.Key.F11, Avalonia.Input.KeyModifiers.None, null));
    }

    private sealed class NoInput : IAudioInput
    {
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

    private sealed class NoDevice : IAudioDevice
    {
        public bool IsAvailable => false;

        public string? Name => null;

        public long LateCallbacks => 0;
    }
}
