using System.Collections.ObjectModel;
using System.ComponentModel;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>
/// Der Arbeitsbereich: die eingeschalteten Werkzeuge als Kacheln in ihrer Reihenfolge (siehe funktionen.md,
/// „Arbeitsbereich und Werkzeuge“).
/// </summary>
public sealed class WorkspaceViewModel
{
    private readonly TunerViewModel _tuner;

    public WorkspaceViewModel(
        WorkspaceLayout layout,
        PlayerViewModel player,
        MetronomeViewModel metronome,
        TunerViewModel tuner,
        TimerViewModel timer)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _tuner = tuner;
        Tiles = [.. layout.Tiles.Select(tile => new ToolTileViewModel(tile, tile.Tool switch
        {
            ToolKind.Player => player,
            ToolKind.Metronome => metronome,
            ToolKind.Tuner => tuner,
            ToolKind.Timer => (object)timer,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), tile.Tool, null),
        }))];
        foreach (var tile in Tiles)
        {
            tile.PropertyChanged += OnTileChanged;
        }
    }

    public ObservableCollection<ToolTileViewModel> Tiles { get; }

    /// <summary>Die Kachel eines Werkzeugs; <c>null</c>, wenn es nicht im Arbeitsbereich steht.</summary>
    public ToolTileViewModel? this[ToolKind tool] => Tiles.FirstOrDefault(tile => tile.Kind == tool);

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

    /// <summary>Die Eingabegeräte können sich geändert haben, seit das Stimmgerät gestartet ist.</summary>
    private void OnTileChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ToolTileViewModel.IsSettingsOpen)
            && sender is ToolTileViewModel { Kind: ToolKind.Tuner, IsSettingsOpen: true })
        {
            _tuner.RefreshDevices();
        }
    }
}
