using System.Text.Json;
using System.Text.Json.Serialization;

namespace JustPractise.Core.Exercises;

/// <summary>Eine selbst benannte Auswahl von Intervallen; sie gilt für alle Instrumente.</summary>
public sealed record IntervalPreset
{
    public string Name { get; init; } = "";

    /// <summary>Die Intervalle wie <c>flatSeventh</c>.</summary>
    public IReadOnlyList<string> Intervals { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>Die Intervalle, kleinste zuerst; unbekannte (z. B. aus einer neueren Version) fehlen.</summary>
    [JsonIgnore]
    public IReadOnlyList<IntervalKind> Kinds => Exercises.Intervals.FromFile(Intervals);

    public static IntervalPreset Create(string name, IEnumerable<IntervalKind> kinds) =>
        new() { Name = name, Intervals = Exercises.Intervals.ToFile(kinds) };

    /// <summary>Groß- und Kleinschreibung unterscheidet keine Namen.</summary>
    public bool IsNamed(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);
}
