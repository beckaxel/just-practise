using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>
/// Ein Werkzeug als Kachel im Arbeitsbereich: welches, wie groß und ob statt seiner Anzeige gerade seine
/// Einstellungen zu sehen sind.
/// </summary>
public sealed partial class ToolTileViewModel : ObservableObject
{
    public ToolTileViewModel(ToolTile tile, object tool)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(tool);
        Kind = tile.Tool;
        Tool = tool;
        Columns = tile.Columns;
        Rows = tile.Rows;
    }

    public ToolKind Kind { get; }

    /// <summary>Das View-Model des Werkzeugs, z. B. das Metronom.</summary>
    public object Tool { get; }

    /// <summary>Breite in Spalten des Rasters (1 oder 2).</summary>
    [ObservableProperty]
    public partial int Columns { get; set; }

    /// <summary>Höhe in Zeilen des Rasters.</summary>
    [ObservableProperty]
    public partial int Rows { get; set; }

    /// <summary>Der Player hat keine eigenen Einstellungen in der Kachel.</summary>
    public bool HasSettings => Kind != ToolKind.Player;

    /// <summary>Die Kachel zeigt die Einstellungen des Werkzeugs statt seiner Anzeige.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [RelayCommand]
    public void ToggleSettings() => IsSettingsOpen = HasSettings && !IsSettingsOpen;
}
