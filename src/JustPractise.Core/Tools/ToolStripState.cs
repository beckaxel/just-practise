using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Tools;

/// <summary>
/// Ob ein Werkzeug zu sehen und ob sein Streifen aufgeklappt ist; gespeichert wird nur, was von der Grundeinstellung des
/// Werkzeugs abweicht.
/// </summary>
public sealed record ToolStripState : IDataSection
{
    public static ToolStripState Default { get; } = new();

    public bool? Shown { get; init; }

    public bool? Expanded { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Shown is null && Expanded is null && Unknown is not { Count: > 0 };
}
