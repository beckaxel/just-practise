using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Tools;

/// <summary>Der Werkzeugbereich in <c>device.json</c>: Reihenfolge und ausgeschaltete Werkzeuge, pro Rechner.</summary>
public sealed record ToolsState : IDataSection
{
    public static ToolsState Default { get; } = new();

    /// <summary>Alle Werkzeuge in ihrer Reihenfolge; leer für die Grundanordnung.</summary>
    public IReadOnlyList<string> Order { get; init; } = [];

    /// <summary>Die ausgeschalteten Werkzeuge.</summary>
    public IReadOnlyList<string> Off { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Order.Count == 0 && Off.Count == 0 && Unknown is not { Count: > 0 };
}
