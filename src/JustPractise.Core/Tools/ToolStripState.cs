using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Tools;

/// <summary>Ob der Streifen eines Werkzeugs zu sehen und ob er aufgeklappt ist; ab Werk beides nicht.</summary>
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
