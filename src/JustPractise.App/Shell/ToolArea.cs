using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Der Werkzeugbereich: welche Werkzeugkarten über dem Übungsbereich stehen und in welcher Reihenfolge. Beides merkt
/// sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class ToolArea : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;

    public ToolArea(DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        Arrangement = ToolArrangement.From(memory.Value.Tools);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKeyOfTheWeekOn), nameof(IsTunerOn), nameof(IsMetronomeOn), nameof(IsTimerOn), nameof(HasTools))]
    public partial ToolArrangement Arrangement { get; private set; }

    /// <summary>Mindestens ein Werkzeug ist an; sonst nimmt der Werkzeugbereich keine Höhe ein.</summary>
    public bool HasTools => Arrangement.Shown.Count > 0;

    public bool IsKeyOfTheWeekOn
    {
        get => Arrangement.IsOn(ToolKind.KeyOfTheWeek);
        set => Switch(ToolKind.KeyOfTheWeek, value);
    }

    public bool IsTunerOn
    {
        get => Arrangement.IsOn(ToolKind.Tuner);
        set => Switch(ToolKind.Tuner, value);
    }

    public bool IsMetronomeOn
    {
        get => Arrangement.IsOn(ToolKind.Metronome);
        set => Switch(ToolKind.Metronome, value);
    }

    public bool IsTimerOn
    {
        get => Arrangement.IsOn(ToolKind.Timer);
        set => Switch(ToolKind.Timer, value);
    }

    public bool IsOn(ToolKind tool) => Arrangement.IsOn(tool);

    /// <summary>Das eingeschaltete Werkzeug an Stelle <paramref name="position"/> (ab 0), z. B. für Strg+1.</summary>
    public ToolKind? ShownAt(int position) => position >= 0 && position < Arrangement.Shown.Count ? Arrangement.Shown[position] : null;

    public void Switch(ToolKind tool, bool on) => Apply(Arrangement.Switch(tool, on));

    /// <summary>Setzt ein Werkzeug an die Stelle <paramref name="index"/> aller Werkzeuge (auch der ausgeschalteten).</summary>
    public void Move(ToolKind tool, int index) => Apply(Arrangement.Move(tool, index));

    private void Apply(ToolArrangement arrangement)
    {
        if (arrangement.SameAs(Arrangement))
        {
            return;
        }

        Arrangement = arrangement;
        var state = arrangement.ToState();
        _memory.Update(value => value with { Tools = state.IsDefault ? ToolsState.Default : state });
    }
}
