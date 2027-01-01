using JustPractise.App.Shell;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class ToolStripTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly FakeTool _tool = new();

    public ToolStripTests() => _memory = Memory();

    public async ValueTask DisposeAsync()
    {
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<DeviceMemory> Memory() => new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));

    private ToolStrip Create(AppMode mode = AppMode.PlayAlong) => new(_tool, mode, _memory);

    [Theory]
    [InlineData(AppMode.PlayAlong, true)]
    [InlineData(AppMode.Technique, true)]
    [InlineData(AppMode.Theory, false)]
    public void StartsCollapsedAndHiddenOnlyInTheory(AppMode mode, bool shown)
    {
        var strip = Create(mode);
        Assert.Equal((shown, false), (strip.IsShown, strip.IsExpanded));
        Assert.Empty(_memory.Value.ToolStrips);
    }

    [Fact]
    public async Task RemembersItsStateForEachMode()
    {
        var strip = Create();
        strip.ToggleExpandedCommand.Execute(null);
        strip.ShowMode(AppMode.Technique);
        Assert.Equal((true, false), (strip.IsShown, strip.IsExpanded));
        strip.IsShown = false;
        strip.ShowMode(AppMode.Theory);
        strip.IsShown = true;
        await _memory.FlushAsync();

        var again = new ToolStrip(_tool, AppMode.PlayAlong, Memory());
        Assert.Equal((true, true), (again.IsShown, again.IsExpanded));
        again.ShowMode(AppMode.Technique);
        Assert.False(again.IsShown);
        again.ShowMode(AppMode.Theory);
        Assert.Equal((true, false), (again.IsShown, again.IsExpanded));
    }

    [Fact]
    public void SavesOnlyWhatDiffersFromTheDefault()
    {
        var strip = Create(AppMode.Theory);
        strip.IsShown = true;
        Assert.Equal(["theory.tuner"], _memory.Value.ToolStrips.Keys);
        strip.IsShown = false;
        Assert.Empty(_memory.Value.ToolStrips);
    }

    [Fact]
    public void KeepsRunningWhereItIsAlsoShownAndStopsWhereItIsNot()
    {
        var strip = Create();
        strip.ShowMode(AppMode.Technique);
        Assert.Equal(0, _tool.SwitchedOff);
        strip.ShowMode(AppMode.Theory);
        Assert.Equal(1, _tool.SwitchedOff);
    }

    [Fact]
    public void HidingStopsAndCollapsesIt()
    {
        var strip = Create();
        strip.ToggleExpandedCommand.Execute(null);
        strip.IsShown = false;
        Assert.Equal((1, false), (_tool.SwitchedOff, strip.IsExpanded));
        strip.IsShown = true;
        Assert.False(strip.IsExpanded);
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
