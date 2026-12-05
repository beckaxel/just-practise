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

    /// <summary>Breite in Spalten des Rasters (1 bis 6).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SizeText))]
    public partial int Columns { get; set; }

    /// <summary>Höhe in Zeilen des Rasters.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SizeText))]
    public partial int Rows { get; set; }

    /// <summary>„3 × 2“: die Größe, wie sie im Bearbeitungsmodus auf der Kachel steht.</summary>
    public string SizeText => $"{Columns} × {Rows}";

    /// <summary>Der Player lässt sich nicht entfernen.</summary>
    public bool CanRemove => Kind != ToolKind.Player;

    /// <summary>
    /// Der Arbeitsbereich ist im Bearbeitungsmodus: Die Kachel zeigt Griffe zum Verschieben und für die Größe und ein ✕,
    /// das Werkzeug darunter nimmt keine Tipps an.
    /// </summary>
    [ObservableProperty]
    public partial bool IsArranging { get; set; }

    /// <summary>Die Kachel wird gerade gezogen (verschoben oder in der Größe geändert).</summary>
    [ObservableProperty]
    public partial bool IsDragged { get; set; }

    /// <summary>Der Player hat keine eigenen Einstellungen in der Kachel.</summary>
    public bool HasSettings => Kind != ToolKind.Player;

    /// <summary>Die Kachel zeigt die Einstellungen des Werkzeugs statt seiner Anzeige.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [RelayCommand]
    public void ToggleSettings() => IsSettingsOpen = HasSettings && !IsSettingsOpen;
}
