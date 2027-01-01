using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Ein Werkzeug in der Leiste unter dem Inhalt. Zugeklappt steht es dort flach und ist voll bedienbar, aufgeklappt in
/// voller Breite darüber und zeigt mehr. Ob es zu sehen und ob es aufgeklappt ist, merkt sich das gerätespezifische
/// Gedächtnis für jeden Modus; in „Theorie“ ist es ab Werk ausgeblendet.
/// </summary>
public sealed partial class ToolStrip : ObservableObject
{
    private readonly ITool _tool;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private AppMode _mode;
    private bool _isLoading;

    public ToolStrip(ITool tool, AppMode mode, DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(memory);
        _tool = tool;
        _memory = memory;
        ShowMode(mode);
    }

    /// <summary>Es ist in diesem Modus zu sehen. Ausgeblendet läuft das Werkzeug nicht weiter und klappt zu.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; private set; }

    private bool IsShownByDefault => _mode != AppMode.Theory;

    /// <summary>In „Mitspielen“ steht es wie früher, als es nur dort Werkzeuge gab, allein unter seinem Namen.</summary>
    private string Key => _mode switch
    {
        AppMode.Technique => "technique.",
        AppMode.Theory => "theory.",
        _ => "",
    } + ToolName.ToFile(_tool.Kind);

    /// <summary>Ist es im neuen Modus auch zu sehen, läuft es weiter, z. B. das Metronom.</summary>
    public void ShowMode(AppMode mode)
    {
        _isLoading = true;
        _mode = mode;
        var state = _memory.Value.ToolStrips.GetValueOrDefault(Key) ?? ToolStripState.Default;
        IsShown = state.Shown ?? IsShownByDefault;
        IsExpanded = IsShown && state.Expanded == true;
        _isLoading = false;
    }

    public void Collapse() => IsExpanded = false;

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    partial void OnIsShownChanged(bool value)
    {
        Remember(state => state with { Shown = value == IsShownByDefault ? null : value });
        if (!value)
        {
            _tool.SwitchOff();
            Collapse();
        }
    }

    partial void OnIsExpandedChanged(bool value) => Remember(state => state with { Expanded = value ? true : null });

    private void Remember(Func<ToolStripState, ToolStripState> change)
    {
        if (_isLoading)
        {
            return;
        }

        _memory.Update(memory =>
        {
            var before = memory.ToolStrips.GetValueOrDefault(Key) ?? ToolStripState.Default;
            var after = change(before);
            return after == before ? memory : memory.WithToolStrip(Key, after);
        });
    }
}
