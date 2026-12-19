using JustPractise.App.Shell;
using JustPractise.App.Timer;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class HeaderToolTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;

    public HeaderToolTests()
    {
        _settings = new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = Memory();
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<DeviceMemory> Memory() => new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));

    [Fact]
    public async Task IsShownByDefaultAndRemembersWhenItIsHidden()
    {
        var timer = new TimerViewModel(TimeProvider.System, _settings);
        var tool = new HeaderTool(timer, _memory);
        Assert.True(tool.IsShown);

        tool.IsShown = false;
        await _memory.FlushAsync();
        Assert.False(new HeaderTool(timer, Memory()).IsShown);

        tool.IsShown = true;
        Assert.Empty(_memory.Value.ToolStrips); // wieder die Grundeinstellung
    }

    [Fact]
    public void AHiddenTimerDoesNotKeepRunning()
    {
        var timer = new TimerViewModel(TimeProvider.System, _settings);
        var tool = new HeaderTool(timer, _memory);
        timer.StartPause();
        Assert.True(timer.IsRunning);

        tool.IsShown = false;
        Assert.False(timer.IsRunning);
    }
}
