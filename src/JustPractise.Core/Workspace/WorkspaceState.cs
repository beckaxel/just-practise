using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Workspace;

/// <summary>
/// Das Layout des Arbeitsbereichs in <c>device.json</c> (<c>workspace</c>): die eingeschalteten Werkzeuge in ihrer
/// Reihenfolge mit Spalten und Zeilen, dazu die zuletzt benutzte Größe ausgeschalteter Werkzeuge. Bildschirme
/// gehören zum Rechner, deshalb steht es hier und nicht in den Einstellungen.
/// </summary>
public sealed record WorkspaceState : IDataSection
{
    public static WorkspaceState Default { get; } = new();

    /// <summary>Die eingeschalteten Werkzeuge in ihrer Reihenfolge; <c>null</c> für das Grundlayout.</summary>
    public IReadOnlyList<TileState>? Tiles { get; init; }

    /// <summary>Die zuletzt benutzte Größe ausgeschalteter Werkzeuge; eingeschaltet bekommen sie sie wieder.</summary>
    public IReadOnlyList<TileState> Off { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Tiles is null && Off.Count == 0 && Unknown is not { Count: > 0 };
}

/// <summary>Eine Kachel in <c>device.json</c>; das Werkzeug als Name, damit unbekannte Namen einfach wegfallen.</summary>
public sealed record TileState
{
    /// <summary><c>player</c>, <c>metronome</c>, <c>tuner</c> oder <c>timer</c>.</summary>
    public string Tool { get; init; } = "";

    public int Columns { get; init; } = 1;

    public int Rows { get; init; } = 1;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    public static TileState From(ToolTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return new TileState { Tool = Name(tile.Tool), Columns = tile.Columns, Rows = tile.Rows };
    }

    /// <summary>Die Kachel; <c>null</c> für ein unbekanntes Werkzeug, z. B. aus einer neueren Version.</summary>
    public ToolTile? ToTile() =>
        Enum.GetValues<ToolKind>().Where(kind => Name(kind) == Tool).Select(kind => new ToolTile(kind, Columns, Rows).Clamped())
            .Cast<ToolTile?>().FirstOrDefault();

    private static string Name(ToolKind tool) => JsonNamingPolicy.CamelCase.ConvertName(tool.ToString());
}
