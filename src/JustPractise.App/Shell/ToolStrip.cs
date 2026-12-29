using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Ein Werkzeug der neuen Oberfläche als breiter, niedriger Streifen über oder unter dem Player. Ab Werk ist
/// er da, im Menü lässt er sich ausblenden; aufgeklappt ist er größer und zeigt mehr. Ob er ausgeblendet ist, merkt sich
/// das gerätespezifische Gedächtnis; die Lage ist eine Einstellung. Im Modus „Üben“ gibt es ihn nicht.
/// </summary>
public sealed partial class ToolStrip : ObservableObject, IExpandable
{
    private const string AboveName = "above";
    private const string BelowName = "below";

    private readonly ITool _tool;
    private readonly bool _belowByDefault;
    private readonly string _key;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly DataFileKeeper<AppSettings> _settings;

    public ToolStrip(ITool tool, bool belowByDefault, DataFileKeeper<DeviceMemory> memory, DataFileKeeper<AppSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(settings);
        _tool = tool;
        _belowByDefault = belowByDefault;
        _key = ToolName.ToFile(tool.Kind);
        _memory = memory;
        _settings = settings;
        var state = memory.Value.ToolStrips.GetValueOrDefault(_key) ?? ToolStripState.Default;
        IsShown = state.Shown != false;
        IsExpanded = state.Expanded == true;
        IsBelow = settings.Value.ToolPositions.GetValueOrDefault(_key) switch
        {
            AboveName => false,
            BelowName => true,
            _ => belowByDefault,
        };
    }

    /// <summary>Im Menü eingeschaltet. Ausgeblendet läuft das Werkzeug nicht weiter und klappt zu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    public partial bool IsShown { get; set; }

    /// <summary>Der Modus sieht das Werkzeug vor. Sonst läuft es nicht weiter, bleibt aber auf- oder zugeklappt, wie es war.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    public partial bool IsOffered { get; set; } = true;

    /// <summary>Der Streifen ist gerade zu sehen.</summary>
    public bool IsVisible => IsShown && IsOffered;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PointsUp))]
    public partial bool IsExpanded { get; private set; }

    /// <summary>Er steht unter dem Player, sonst darüber.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAbove), nameof(PointsUp))]
    public partial bool IsBelow { get; set; }

    public bool IsAbove
    {
        get => !IsBelow;
        set => IsBelow = !value;
    }

    /// <summary>Der Pfeil zeigt, wohin der Streifen wächst oder schrumpft: unten angedockt wächst er nach oben.</summary>
    public bool PointsUp => IsExpanded != IsBelow;

    public void Expand() => IsExpanded = true;

    public void Collapse() => IsExpanded = false;

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    partial void OnIsShownChanged(bool value)
    {
        Remember(state => state with { Shown = value ? null : false });
        if (!value)
        {
            _tool.SwitchOff();
            Collapse();
        }
    }

    partial void OnIsOfferedChanged(bool value)
    {
        if (!value)
        {
            _tool.SwitchOff();
        }
    }

    partial void OnIsExpandedChanged(bool value) => Remember(state => state with { Expanded = value ? true : null });

    partial void OnIsBelowChanged(bool value) => _settings.Update(settings =>
    {
        var saved = value == _belowByDefault ? null : value ? BelowName : AboveName;
        if (settings.ToolPositions.GetValueOrDefault(_key) == saved)
        {
            return settings;
        }

        var positions = settings.ToolPositions.Where(position => position.Key != _key).ToDictionary();
        if (saved is not null)
        {
            positions[_key] = saved;
        }

        return settings with { ToolPositions = positions };
    });

    private void Remember(Func<ToolStripState, ToolStripState> change) => _memory.Update(memory =>
    {
        var before = memory.ToolStrips.GetValueOrDefault(_key) ?? ToolStripState.Default;
        var after = change(before);
        return after == before ? memory : memory.WithToolStrip(_key, after);
    });
}
