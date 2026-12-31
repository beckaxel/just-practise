using JustPractise.App.Shell;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class DisplaySizeTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private DataFileKeeper<DeviceMemory> Memory() =>
        new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));

    [Fact]
    public async Task IsTheSizeOfTheSystemUntilChosenAndRemembersTheChoice()
    {
        var memory = Memory();
        var size = new DisplaySize(memory);
        Assert.Equal((1.0, "100 %"), (size.Scale, size.Options.CurrentText));
        var changes = 0;
        size.PropertyChanged += (_, _) => changes++;

        size.Options.Choose(80);
        await memory.FlushAsync();
        Assert.Equal((0.8, 1), (size.Scale, changes));
        Assert.Equal((0.8, 80), (new DisplaySize(Memory()).Scale, new DisplaySize(Memory()).Options.Value));

        size.Options.Choose(100);
        Assert.Null(memory.Value.DisplayPercent);
        await memory.FlushAsync();
    }

    [Fact]
    public async Task AnUnknownSizeCountsAsTheSizeOfTheSystem()
    {
        var memory = Memory();
        memory.Update(value => value with { DisplayPercent = 5 });
        Assert.Equal((1.0, 100), (new DisplaySize(memory).Scale, new DisplaySize(memory).Options.Value));
        await memory.FlushAsync();
    }
}
