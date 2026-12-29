using JustPractise.App.Shell;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class ToolStripTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly FakeTool _tool = new();

    public ToolStripTests() => (_settings, _memory) = (Settings(), Memory());

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<AppSettings> Settings() => new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    private DataFileKeeper<DeviceMemory> Memory() => new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StartsShownAndCollapsedAtItsDefaultPlace(bool below)
    {
        var strip = new ToolStrip(_tool, below, _memory, _settings);
        Assert.Equal((true, false, below), (strip.IsShown, strip.IsExpanded, strip.IsBelow));
    }

    [Fact]
    public async Task RemembersWhatIsShownAndWhere()
    {
        var strip = new ToolStrip(_tool, belowByDefault: false, _memory, _settings) { IsShown = true, IsBelow = true };
        strip.ToggleExpandedCommand.Execute(null);
        await _settings.FlushAsync();
        await _memory.FlushAsync();

        var again = new ToolStrip(_tool, belowByDefault: false, Memory(), Settings());
        Assert.Equal((true, true, true), (again.IsShown, again.IsExpanded, again.IsBelow));

        strip.IsAbove = true;
        Assert.Empty(_settings.Value.ToolPositions); // wieder die Grundeinstellung
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void ArrowPointsWhereTheStripMoves(bool below, bool upWhenCollapsed)
    {
        var strip = new ToolStrip(_tool, below, _memory, _settings);
        Assert.Equal(upWhenCollapsed, strip.PointsUp);
        strip.ToggleExpandedCommand.Execute(null);
        Assert.Equal(!upWhenCollapsed, strip.PointsUp);
    }

    [Fact]
    public async Task RemembersWhenItIsHidden()
    {
        var strip = new ToolStrip(_tool, belowByDefault: false, _memory, _settings) { IsShown = false };
        await _memory.FlushAsync();
        Assert.False(new ToolStrip(_tool, belowByDefault: false, Memory(), Settings()).IsShown);
        strip.IsShown = true;
        Assert.Empty(_memory.Value.ToolStrips); // wieder die Grundeinstellung
    }

    [Fact]
    public void WhereItIsNotOfferedItStopsButKeepsItsState()
    {
        var strip = new ToolStrip(_tool, belowByDefault: false, _memory, _settings);
        strip.ToggleExpandedCommand.Execute(null);
        strip.IsOffered = false;
        Assert.Equal((false, true, true, 1), (strip.IsVisible, strip.IsShown, strip.IsExpanded, _tool.SwitchedOff));
        strip.IsOffered = true;
        Assert.True(strip.IsVisible);
    }

    [Fact]
    public void AHiddenToolDoesNotKeepRunning()
    {
        var strip = new ToolStrip(_tool, belowByDefault: true, _memory, _settings) { IsShown = true };
        Assert.Equal(0, _tool.SwitchedOff);
        strip.IsShown = false;
        Assert.Equal(1, _tool.SwitchedOff);
    }

    private sealed class FakeTool : ITool
    {
        public ToolKind Kind => ToolKind.Tuner;

        public int SwitchedOff { get; private set; }

        public void Trigger()
        {
        }

        public void SwitchOff() => SwitchedOff++;
    }
}
