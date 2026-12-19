using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Ein Werkzeug, das ganz in der Kopfzeile steht; ab Werk ist es zu sehen. Ob man es ausgeblendet hat, merkt sich das
/// gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class HeaderTool : ObservableObject
{
    private readonly ITool _tool;
    private readonly string _key;
    private readonly DataFileKeeper<DeviceMemory> _memory;

    public HeaderTool(ITool tool, DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(memory);
        _tool = tool;
        _key = JsonNamingPolicy.CamelCase.ConvertName(tool.Kind.ToString());
        _memory = memory;
        IsShown = memory.Value.ToolStrips.GetValueOrDefault(_key)?.Shown != false;
    }

    /// <summary>Es ist zu sehen. Ausgeblendet läuft das Werkzeug nicht weiter.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; set; }

    partial void OnIsShownChanged(bool value)
    {
        _memory.Update(memory =>
        {
            var before = memory.ToolStrips.GetValueOrDefault(_key) ?? ToolStripState.Default;
            var after = before with { Shown = value ? null : false };
            return after == before ? memory : memory.WithToolStrip(_key, after);
        });
        if (!value)
        {
            _tool.SwitchOff();
        }
    }
}
