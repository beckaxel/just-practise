using JustPractise.App.Metronome;
using JustPractise.App.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Die Werkzeuge der neuen Oberfläche, die sich über die Kopfzeile ein- und ausblenden lassen.</summary>
public sealed class ToolStrips(
    TunerViewModel tuner, MetronomeViewModel metronome, DataFileKeeper<DeviceMemory> memory, DataFileKeeper<AppSettings> settings)
{
    public ToolStrip Tuner { get; } = new(tuner, belowByDefault: false, memory, settings);

    public ToolStrip Metronome { get; } = new(metronome, belowByDefault: true, memory, settings);

    /// <summary>Das Werkzeug ist zu sehen und darf auf Tastenkürzel hören; der Übetimer steht immer in der Kopfzeile.</summary>
    public bool IsShown(ToolKind tool) => tool switch
    {
        ToolKind.Tuner => Tuner.IsShown,
        ToolKind.Metronome => Metronome.IsShown,
        ToolKind.Timer => true,
        _ => false,
    };
}
