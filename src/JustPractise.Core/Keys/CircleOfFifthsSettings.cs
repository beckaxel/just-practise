using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;

namespace JustPractise.Core.Keys;

/// <summary>Der Quintenzirkel in <c>settings.json</c>: die gewählte Tonart, welche Tonarten schon dran waren und der gewählte Tab.</summary>
public sealed record CircleOfFifthsSettings : IDataSection
{
    public static CircleOfFifthsSettings Default { get; } = new();

    private static readonly ScaleTask DefaultScale = new(0, ScaleKind.Major);

    /// <summary>Notierter Grundton und Tonleiter, z. B. <c>Eb dorian</c>; ohne Angabe C-Dur. Gelesen über <see cref="EffectiveScale"/>.</summary>
    public string? Scale { get; init; }

    /// <summary>Die Dur- und Molltonarten, die in dieser Runde schon dran waren, z. B. <c>Eb major</c>.</summary>
    public IReadOnlyList<string> Used { get; init; } = [];

    /// <summary>Der Tab neben dem Zirkel, <c>root</c> oder <c>trainer</c>; ohne Angabe die Tonleiter. Gelesen über <see cref="EffectiveTab"/>.</summary>
    public string? Tab { get; init; }

    /// <summary>
    /// Wie der Tonleitertrainer durch die Tonleiter geht (Bewegung, Umfang, Rhythmus, Moll melodisch abwärts); ohne Angabe Ton für
    /// Ton über eine Oktave ohne Rhythmus. Gelesen über <see cref="EffectiveScales"/>.
    /// </summary>
    public ScaleExerciseSettings? Scales { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public ScaleTask EffectiveScale => ScaleTask.FromFile(Scale) ?? DefaultScale;

    [JsonIgnore]
    public ScaleExerciseSettings EffectiveScales => Scales ?? DefaultScales;

    private static ScaleExerciseSettings DefaultScales { get; } = ScaleExerciseSettings.Default.WithLevel(ScaleRhythm.MinLevel);

    public CircleOfFifthsSettings WithScales(ScaleExerciseSettings scales) => this with { Scales = scales == DefaultScales ? null : scales };

    [JsonIgnore]
    public CircleTab EffectiveTab => Tab switch
    {
        "root" => CircleTab.Root,
        "trainer" => CircleTab.Trainer,
        _ => CircleTab.Scale,
    };

    [JsonIgnore]
    public bool IsDefault => Scale is null && Tab is null && Scales is null && Used.Count == 0 && Unknown is not { Count: > 0 };

    /// <summary>Die schon benutzten Tonarten; unbekannte Namen zählen nicht.</summary>
    [JsonIgnore]
    public IReadOnlySet<ScaleTask> UsedKeys => Used.Select(ScaleTask.FromFile).OfType<ScaleTask>().ToHashSet();

    public CircleOfFifthsSettings WithUsed(IEnumerable<ScaleTask> keys) => this with { Used = [.. keys.Select(key => key.ToFile())] };

    public CircleOfFifthsSettings WithTab(CircleTab tab) => this with
    {
        Tab = tab switch
        {
            CircleTab.Root => "root",
            CircleTab.Trainer => "trainer",
            _ => null,
        },
    };

    public CircleOfFifthsSettings WithScale(ScaleTask scale) => this with { Scale = scale == DefaultScale ? null : scale.ToFile() };
}
