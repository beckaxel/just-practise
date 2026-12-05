using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Workspace;
using JustPractise.Storage;

namespace JustPractise.App.Workspace;

/// <summary>
/// Der Arbeitsbereich: die eingeschalteten Werkzeuge als Kacheln in ihrer Reihenfolge, dazu die Schalter im Tab
/// „Werkzeuge“ (siehe funktionen.md, „Arbeitsbereich und Werkzeuge“). Das Layout merkt sich das gerätespezifische
/// Gedächtnis.
/// </summary>
public sealed partial class WorkspaceViewModel : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly PlayerViewModel _player;
    private readonly MetronomeViewModel _metronome;
    private readonly TunerViewModel _tuner;
    private readonly TimerViewModel _timer;

    /// <summary>Die zuletzt benutzte Größe ausgeschalteter Werkzeuge.</summary>
    private readonly Dictionary<ToolKind, ToolTile> _offSizes = [];

    public WorkspaceViewModel(
        DataFileKeeper<DeviceMemory> memory,
        PlayerViewModel player,
        MetronomeViewModel metronome,
        TunerViewModel tuner,
        TimerViewModel timer)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        _player = player;
        _metronome = metronome;
        _tuner = tuner;
        _timer = timer;

        var state = memory.Value.Workspace;
        foreach (var tile in state.Off.Select(off => off.ToTile()).OfType<ToolTile>())
        {
            _offSizes[tile.Tool] = tile;
        }

        Tiles = [.. WorkspaceLayout.From(state).Tiles.Select(CreateTile)];
        PlayerSwitch = CreateSwitch(ToolKind.Player);
        TimerSwitch = CreateSwitch(ToolKind.Timer);
        MetronomeSwitch = CreateSwitch(ToolKind.Metronome);
        TunerSwitch = CreateSwitch(ToolKind.Tuner);
    }

    /// <summary>Die Oberfläche soll ein Werkzeug in den sichtbaren Teil des Arbeitsbereichs scrollen.</summary>
    public event EventHandler<ToolKind>? ShowRequested;

    public ObservableCollection<ToolTileViewModel> Tiles { get; }

    public ToolSwitchViewModel PlayerSwitch { get; }

    public ToolSwitchViewModel TimerSwitch { get; }

    public ToolSwitchViewModel MetronomeSwitch { get; }

    public ToolSwitchViewModel TunerSwitch { get; }

    /// <summary>
    /// Bearbeitungsmodus: Kacheln lassen sich verschieben, in der Größe ändern und entfernen. Sonst ist das Layout
    /// gesperrt, damit man beim Üben per Touch nichts aus Versehen verschiebt. Die Werkzeuge laufen weiter.
    /// </summary>
    [ObservableProperty]
    public partial bool IsArranging { get; set; }

    /// <summary>Die Kachel eines Werkzeugs; <c>null</c>, wenn es nicht im Arbeitsbereich steht.</summary>
    public ToolTileViewModel? this[ToolKind tool] => Tiles.FirstOrDefault(tile => tile.Kind == tool);

    public bool IsOn(ToolKind tool) => this[tool] is not null;

    /// <summary>Schaltet ein Werkzeug ein (ans Ende, in seiner zuletzt benutzten Größe) oder aus.</summary>
    public void Switch(ToolKind tool, bool on)
    {
        if (on)
        {
            if (!IsOn(tool))
            {
                Insert(tool, Tiles.Count);
            }
        }
        else
        {
            Remove(tool);
        }
    }

    /// <summary>
    /// Schaltet ein Werkzeug an einer bestimmten Stelle ein, z. B. aus der Liste dorthin gezogen; steht es schon im
    /// Arbeitsbereich, rückt es dorthin.
    /// </summary>
    public void Insert(ToolKind tool, int index)
    {
        if (this[tool] is { } tile)
        {
            Move(tile, index);
            return;
        }

        var size = _offSizes.GetValueOrDefault(tool) ?? WorkspaceLayout.DefaultTile(tool);
        Tiles.Insert(Math.Clamp(index, 0, Tiles.Count), CreateTile(size));
        Changed();
    }

    /// <summary>Verschiebt eine Kachel an eine andere Stelle der Reihenfolge; die anderen rücken nach.</summary>
    public void Move(ToolTileViewModel tile, int index)
    {
        var from = Tiles.IndexOf(tile);
        var to = Math.Clamp(index, 0, Tiles.Count - 1);
        if (from < 0 || from == to)
        {
            return;
        }

        Tiles.Move(from, to);
        Changed();
    }

    /// <summary>Ändert die Größe einer Kachel, im Raster und nicht unter der Mindestgröße des Werkzeugs.</summary>
    public void Resize(ToolTileViewModel tile, int columns, int rows)
    {
        ArgumentNullException.ThrowIfNull(tile);
        if (!Tiles.Contains(tile))
        {
            return;
        }

        var size = new ToolTile(tile.Kind, columns, rows).Clamped();
        tile.Columns = size.Columns;
        tile.Rows = size.Rows;
    }

    /// <summary>Beendet den Bearbeitungsmodus („Fertig“ oder Esc); gibt zurück, ob er an war.</summary>
    public bool FinishArranging()
    {
        var was = IsArranging;
        IsArranging = false;
        return was;
    }

    /// <summary>Entfernt eine Kachel (das ✕ im Bearbeitungsmodus): Das Werkzeug ist dann aus.</summary>
    [RelayCommand]
    private void RemoveTile(ToolTileViewModel? tile)
    {
        if (tile is not null)
        {
            Remove(tile.Kind);
        }
    }

    [RelayCommand]
    private void ToggleArranging() => IsArranging = !IsArranging;

    partial void OnIsArrangingChanged(bool value)
    {
        foreach (var tile in Tiles)
        {
            tile.IsArranging = value;
            tile.IsSettingsOpen = false;
        }
    }

    private void Remove(ToolKind tool)
    {
        if (this[tool] is not { } tile || tool == ToolKind.Player)
        {
            return;
        }

        _offSizes[tool] = new ToolTile(tool, tile.Columns, tile.Rows);
        tile.PropertyChanged -= OnTileChanged;
        Tiles.Remove(tile);
        Stop(tool);
        Changed();
    }

    /// <summary>Zeigt ein Werkzeug (Tasten 1 bis 4): schaltet es an, falls es aus ist, und scrollt hin.</summary>
    public void Show(ToolKind tool)
    {
        Switch(tool, true);
        ShowRequested?.Invoke(this, tool);
    }

    /// <summary>Öffnet oder schließt die Einstellungen eines Werkzeugs, z. B. mit Strg+2.</summary>
    public void ToggleSettings(ToolKind tool) => this[tool]?.ToggleSettings();

    /// <summary>Zeigt in jeder Kachel wieder die Anzeige; gibt zurück, ob Einstellungen offen waren (für Esc).</summary>
    public bool CloseSettings()
    {
        var open = false;
        foreach (var tile in Tiles.Where(tile => tile.IsSettingsOpen))
        {
            tile.IsSettingsOpen = false;
            open = true;
        }

        return open;
    }

    /// <summary>Stellt das Grundlayout wieder her: alle Werkzeuge an, in Grundreihenfolge und -größe.</summary>
    [RelayCommand]
    private void ResetLayout()
    {
        foreach (var tile in Tiles)
        {
            tile.PropertyChanged -= OnTileChanged;
        }

        Tiles.Clear();
        _offSizes.Clear();
        foreach (var tile in WorkspaceLayout.Default.Tiles)
        {
            Tiles.Add(CreateTile(tile));
        }

        Changed();
    }

    private ToolTileViewModel CreateTile(ToolTile tile)
    {
        var viewModel = new ToolTileViewModel(tile, tile.Tool switch
        {
            ToolKind.Player => _player,
            ToolKind.Metronome => _metronome,
            ToolKind.Tuner => _tuner,
            ToolKind.Timer => (object)_timer,
            _ => throw new ArgumentOutOfRangeException(nameof(tile), tile.Tool, null),
        });
        viewModel.IsArranging = IsArranging;
        viewModel.PropertyChanged += OnTileChanged;
        return viewModel;
    }

    private ToolSwitchViewModel CreateSwitch(ToolKind tool) => new(tool, IsOn(tool), Switch);

    /// <summary>Ein ausgeschaltetes Werkzeug läuft nicht weiter: Metronom und Timer halten an, das Mikrofon geht zu.</summary>
    private void Stop(ToolKind tool)
    {
        switch (tool)
        {
            case ToolKind.Metronome when _metronome.IsRunning:
                _metronome.StartStop();
                break;
            case ToolKind.Timer when _timer.IsRunning:
                _timer.StartPause();
                break;
            case ToolKind.Tuner when _tuner.IsOn:
                _tuner.Toggle();
                break;
        }
    }

    /// <summary>Schalter aktualisieren und das Layout merken.</summary>
    private void Changed()
    {
        foreach (var toolSwitch in new[] { PlayerSwitch, TimerSwitch, MetronomeSwitch, TunerSwitch })
        {
            toolSwitch.Update(IsOn(toolSwitch.Kind));
        }

        var layout = new WorkspaceLayout(Tiles.Select(tile => new ToolTile(tile.Kind, tile.Columns, tile.Rows)));
        var state = layout.ToState(_offSizes.Values);
        _memory.Update(value => value.Workspace == state ? value : value with { Workspace = state });
    }

    private void OnTileChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Die Eingabegeräte können sich geändert haben, seit das Stimmgerät gestartet ist.
        if (e.PropertyName == nameof(ToolTileViewModel.IsSettingsOpen)
            && sender is ToolTileViewModel { Kind: ToolKind.Tuner, IsSettingsOpen: true })
        {
            _tuner.RefreshDevices();
        }
        else if (e.PropertyName is nameof(ToolTileViewModel.Columns) or nameof(ToolTileViewModel.Rows))
        {
            Changed();
        }
    }
}
