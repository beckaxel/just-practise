using JustPractise.App.Shell;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class ToolAreaTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly List<DataFileKeeper<DeviceMemory>> _memories = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var memory in _memories)
        {
            await memory.FlushAsync();
        }

        _directory.Dispose();
    }

    private DataFileKeeper<DeviceMemory> Memory()
    {
        var memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
        _memories.Add(memory);
        return memory;
    }

    [Fact]
    public void StartsWithAllToolsInTheDefaultOrderAndSavesNothing()
    {
        var memory = Memory();
        var area = new ToolArea(memory, FakeTool.All());

        Assert.Equal(ToolArrangement.DefaultOrder, area.Arrangement.Shown);
        Assert.True(area.HasTools);
        Assert.True(memory.Value.Tools.IsDefault);
    }

    [Fact]
    public async Task RemembersSwitchAndOrderAfterARestart()
    {
        var memory = Memory();
        var area = new ToolArea(memory, FakeTool.All());
        area.Tuner.IsOn = false;
        area.Move(ToolKind.Timer, 0);
        await memory.FlushAsync();

        var again = new ToolArea(Memory(), FakeTool.All());

        Assert.False(again.Tuner.IsOn);
        Assert.Equal([ToolKind.Timer, ToolKind.RootGenerator, ToolKind.Tuner, ToolKind.Metronome], again.Arrangement.Order);
        Assert.Equal([ToolKind.Timer, ToolKind.RootGenerator, ToolKind.Metronome], again.Arrangement.Shown);
    }

    [Fact]
    public void HasNoToolsWhenAllAreOff()
    {
        var area = new ToolArea(Memory(), FakeTool.All());
        var changed = new List<string?>();
        area.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        area.RootGenerator.IsOn = false;
        area.Tuner.IsOn = false;
        area.Metronome.IsOn = false;
        area.Timer.IsOn = false;

        Assert.False(area.HasTools);
        Assert.Contains(nameof(ToolArea.HasTools), changed);
        Assert.Null(area.ShownAt(0));
    }

    [Fact]
    public void ForgetsTheStateWhenEverythingIsBackToTheDefault()
    {
        var memory = Memory();
        var area = new ToolArea(memory, FakeTool.All());
        area.Timer.IsOn = false;
        Assert.False(memory.Value.Tools.IsDefault);

        area.Timer.IsOn = true;

        Assert.True(memory.Value.Tools.IsDefault);
    }

    [Fact]
    public void OpensTheSettingsOfOneToolAtATime()
    {
        var area = new ToolArea(Memory(), FakeTool.All());

        area.Timer.Open();
        area.Tuner.Open();

        Assert.False(area.Timer.IsOpen);
        Assert.True(area.Tuner.IsOpen);
        Assert.Equal(["settings"], ((FakeTool)area.Tuner.Tool).Calls);

        area.Timer.Close(); // schließt nur sich selbst
        Assert.True(area.Tuner.IsOpen);

        area.Tuner.Close();
        Assert.False(area.HasOpened);
    }

    [Fact]
    public void SwitchingOffStopsTheToolAndClosesItsSettings()
    {
        var area = new ToolArea(Memory(), FakeTool.All());
        area.Metronome.Open();
        var changed = new List<string?>();
        area.Metronome.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        area.Metronome.IsOn = false;

        Assert.False(area.Metronome.IsOpen);
        Assert.Equal(["settings", "off"], ((FakeTool)area.Metronome.Tool).Calls);
        Assert.Empty(((FakeTool)area.Timer.Tool).Calls);
        Assert.Contains(nameof(ToolSlot.IsOn), changed);
        Assert.Contains(nameof(ToolSlot.IsOpen), changed);
    }
}
