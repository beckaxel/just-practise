using JustPractise.App.Keys;
using JustPractise.App.Metronome;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Die Werkzeuge der neuen Oberfläche, die sich über die Kopfzeile ein- und ausblenden lassen.</summary>
public sealed class ToolStrips(
    TunerViewModel tuner, MetronomeViewModel metronome, RootGeneratorViewModel rootGenerator, TimerViewModel timer,
    DataFileKeeper<DeviceMemory> memory, DataFileKeeper<AppSettings> settings)
{
    public ToolStrip Tuner { get; } = new(tuner, belowByDefault: false, memory, settings);

    public ToolStrip Metronome { get; } = new(metronome, belowByDefault: true, memory, settings);

    public HeaderTool RootGenerator { get; } = new(rootGenerator, memory);

    public HeaderTool Timer { get; } = new(timer, memory);

    /// <summary>Das Werkzeug ist zu sehen und darf auf Tastenkürzel hören.</summary>
    public bool IsShown(ToolKind tool) => tool switch
    {
        ToolKind.Tuner => Tuner.IsShown,
        ToolKind.Metronome => Metronome.IsShown,
        ToolKind.Timer => Timer.IsShown,
        ToolKind.RootGenerator => RootGenerator.IsShown,
        _ => false,
    };
}
