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
        var area = new ToolArea(memory);

        Assert.Equal(ToolArrangement.DefaultOrder, area.Arrangement.Shown);
        Assert.True(area.HasTools);
        Assert.True(memory.Value.Tools.IsDefault);
    }

    [Fact]
    public async Task RemembersSwitchAndOrderAfterARestart()
    {
        var memory = Memory();
        var area = new ToolArea(memory);
        area.IsTunerOn = false;
        area.Move(ToolKind.Timer, 0);
        await memory.FlushAsync();

        var again = new ToolArea(Memory());

        Assert.False(again.IsTunerOn);
        Assert.Equal([ToolKind.Timer, ToolKind.KeyOfTheWeek, ToolKind.Tuner, ToolKind.Metronome], again.Arrangement.Order);
        Assert.Equal([ToolKind.Timer, ToolKind.KeyOfTheWeek, ToolKind.Metronome], again.Arrangement.Shown);
    }

    [Fact]
    public void HasNoToolsWhenAllAreOff()
    {
        var area = new ToolArea(Memory());
        var changed = new List<string?>();
        area.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        area.IsKeyOfTheWeekOn = false;
        area.IsTunerOn = false;
        area.IsMetronomeOn = false;
        area.IsTimerOn = false;

        Assert.False(area.HasTools);
        Assert.Contains(nameof(ToolArea.HasTools), changed);
        Assert.Null(area.ShownAt(0));
    }

    [Fact]
    public void ForgetsTheStateWhenEverythingIsBackToTheDefault()
    {
        var memory = Memory();
        var area = new ToolArea(memory);
        area.IsTimerOn = false;
        Assert.False(memory.Value.Tools.IsDefault);

        area.IsTimerOn = true;

        Assert.True(memory.Value.Tools.IsDefault);
    }
}
