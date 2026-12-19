using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Der Werkzeugbereich: welche Werkzeugkarten über dem Übungsbereich stehen, in welcher Reihenfolge, und wessen
/// Einstellungen aufgeklappt sind (höchstens eines). Auswahl und Reihenfolge merkt sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class ToolArea : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Dictionary<ToolKind, ToolSlot> _slots;

    /// <param name="tools">jedes Werkzeug genau einmal</param>
    public ToolArea(DataFileKeeper<DeviceMemory> memory, IEnumerable<ITool> tools)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(tools);
        _memory = memory;
        _slots = tools.ToDictionary(tool => tool.Kind, tool => new ToolSlot(tool, this));
        Arrangement = ToolArrangement.From(memory.Value.Tools);
    }

    public ToolSlot RootGenerator => this[ToolKind.RootGenerator];

    public ToolSlot Tuner => this[ToolKind.Tuner];

    public ToolSlot Metronome => this[ToolKind.Metronome];

    public ToolSlot Timer => this[ToolKind.Timer];

    public ToolSlot this[ToolKind tool] => _slots[tool];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTools))]
    public partial ToolArrangement Arrangement { get; private set; }

    /// <summary>Das Werkzeug, dessen Einstellungen aufgeklappt sind.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOpened))]
    public partial ToolSlot? Opened { get; private set; }

    public bool HasOpened => Opened is not null;

    /// <summary>Mindestens ein Werkzeug ist an; sonst nimmt der Werkzeugbereich keine Höhe ein.</summary>
    public bool HasTools => Arrangement.Shown.Count > 0;

    public bool IsOn(ToolKind tool) => Arrangement.IsOn(tool);

    /// <summary>Das eingeschaltete Werkzeug an Stelle <paramref name="position"/> (ab 0), z. B. für Strg+1.</summary>
    public ToolSlot? ShownAt(int position) => position >= 0 && position < Arrangement.Shown.Count ? this[Arrangement.Shown[position]] : null;

    /// <summary>
    /// Schaltet ein Werkzeug ein oder aus. Ein ausgeschaltetes läuft nicht unsichtbar weiter, und seine Einstellungen
    /// klappen zu.
    /// </summary>
    public void Switch(ToolKind tool, bool on)
    {
        if (IsOn(tool) == on)
        {
            return;
        }

        Apply(Arrangement.Switch(tool, on));
        if (!on)
        {
            this[tool].Close();
            this[tool].Tool.SwitchOff();
        }
    }

    /// <summary>Setzt ein Werkzeug an die Stelle <paramref name="index"/> aller Werkzeuge (auch der ausgeschalteten).</summary>
    public void Move(ToolKind tool, int index) => Apply(Arrangement.Move(tool, index));

    /// <summary>Klappt die Einstellungen eines Werkzeugs auf, mit <c>null</c> alle zu.</summary>
    public void Open(ToolSlot? slot)
    {
        slot?.Tool.PrepareSettings();
        Opened = slot;
    }

    public void Tick()
    {
        foreach (var slot in _slots.Values)
        {
            slot.Tool.Tick();
        }
    }

    partial void OnOpenedChanged(ToolSlot? oldValue, ToolSlot? newValue)
    {
        oldValue?.Refresh();
        newValue?.Refresh();
    }

    private void Apply(ToolArrangement arrangement)
    {
        if (arrangement.SameAs(Arrangement))
        {
            return;
        }

        Arrangement = arrangement;
        foreach (var slot in _slots.Values)
        {
            slot.Refresh();
        }

        var state = arrangement.ToState();
        _memory.Update(value => value with { Tools = state.IsDefault ? ToolsState.Default : state });
    }
}
