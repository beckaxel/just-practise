using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Keys;

namespace JustPractise.Core.Trainings;

/// <summary>Die Trainings in <c>settings.json</c>, jedes in seinem eigenen Abschnitt.</summary>
public sealed record TrainingSettings : IDataSection
{
    public static TrainingSettings Default { get; } = new();

    public ScaleTrainingSettings Scales { get; init; } = ScaleTrainingSettings.Default;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Scales.IsDefault && Unknown is not { Count: > 0 };
}

/// <summary>
/// Das Tonleiter-Training: woher der Grundton kommt und was gewählt ist. Eine leere Liste heißt Standard; die Namen
/// stehen englisch in der Datei, unbekannte (z. B. aus einer neueren Version) zählen nicht.
/// </summary>
public sealed record ScaleTrainingSettings : IDataSection
{
    public static ScaleTrainingSettings Default { get; } = new();

    /// <summary>Immer der Ton der Tonart der Woche statt eines zufälligen; <c>null</c> heißt zufällig.</summary>
    public bool? UseKeyOfTheWeek { get; init; }

    /// <summary>Die Grundtöne zur Auswahl wie <c>Eb</c>; leer heißt alle zwölf.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>Die Arten von Tonleitern; leer heißt Dur und die drei Moll.</summary>
    public IReadOnlyList<string> Scales { get; init; } = [];

    /// <summary>Die Rhythmen; leer heißt alle.</summary>
    public IReadOnlyList<string> Rhythms { get; init; } = [];

    /// <summary>Die Phrasierungen; leer heißt alle.</summary>
    public IReadOnlyList<string> Phrasings { get; init; } = [];

    /// <summary>Die Abläufe; leer heißt nur „auf und ab“.</summary>
    public IReadOnlyList<string> Patterns { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool EffectiveUseKeyOfTheWeek => UseKeyOfTheWeek ?? false;

    [JsonIgnore]
    public IReadOnlyList<int> EffectiveKeys
    {
        get
        {
            var keys = Keys.Select(KeyName.FromFile).OfType<int>().ToHashSet();
            return keys.Count == 0 ? KeyDeck.Circle : [.. KeyDeck.Circle.Where(keys.Contains)];
        }
    }

    [JsonIgnore]
    public IReadOnlyList<ScaleKind> EffectiveScales => Parse(Scales, ScaleKinds.All, ScaleKinds.Default);

    [JsonIgnore]
    public IReadOnlyList<Rhythm> EffectiveRhythms => Parse(Rhythms, Trainings.Rhythms.All, Trainings.Rhythms.All);

    [JsonIgnore]
    public IReadOnlyList<Phrasing> EffectivePhrasings => Parse(Phrasings, Trainings.Rhythms.AllPhrasings, Trainings.Rhythms.AllPhrasings);

    [JsonIgnore]
    public IReadOnlyList<ScalePattern> EffectivePatterns => Parse(Patterns, Trainings.Rhythms.AllPatterns, Trainings.Rhythms.DefaultPatterns);

    [JsonIgnore]
    public bool IsDefault =>
        UseKeyOfTheWeek is null && Keys.Count == 0 && Scales.Count == 0 && Rhythms.Count == 0 && Phrasings.Count == 0
        && Patterns.Count == 0 && Unknown is not { Count: > 0 };

    public ScaleTrainingSettings WithUseKeyOfTheWeek(bool use) => this with { UseKeyOfTheWeek = use ? true : null };

    /// <summary>Die Grundtöne; alle zwölf oder keiner wird nicht gespeichert.</summary>
    public ScaleTrainingSettings WithKeys(IEnumerable<int> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var chosen = keys.Select(key => ((key % 12) + 12) % 12).ToHashSet();
        return this with
        {
            Keys = chosen.Count is 0 or 12 ? [] : [.. KeyDeck.Circle.Where(chosen.Contains).Select(key => KeyName.ToFile(key, flatSixth: false))],
        };
    }

    public ScaleTrainingSettings WithScales(IEnumerable<ScaleKind> scales) =>
        this with { Scales = Store(scales, ScaleKinds.All, ScaleKinds.Default) };

    public ScaleTrainingSettings WithRhythms(IEnumerable<Rhythm> rhythms) =>
        this with { Rhythms = Store(rhythms, Trainings.Rhythms.All, Trainings.Rhythms.All) };

    public ScaleTrainingSettings WithPhrasings(IEnumerable<Phrasing> phrasings) =>
        this with { Phrasings = Store(phrasings, Trainings.Rhythms.AllPhrasings, Trainings.Rhythms.AllPhrasings) };

    public ScaleTrainingSettings WithPatterns(IEnumerable<ScalePattern> patterns) =>
        this with { Patterns = Store(patterns, Trainings.Rhythms.AllPatterns, Trainings.Rhythms.DefaultPatterns) };

    private static List<T> Parse<T>(IReadOnlyList<string> names, IReadOnlyList<T> all, IReadOnlyList<T> fallback)
        where T : struct, Enum
    {
        var chosen = names
            .Select(name => Enum.TryParse<T>(name, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value : (T?)null)
            .OfType<T>()
            .ToHashSet();
        return chosen.Count == 0 ? [.. fallback] : [.. all.Where(chosen.Contains)];
    }

    /// <summary>In der Reihenfolge von <paramref name="all"/>; der Standard und eine leere Wahl werden nicht gespeichert.</summary>
    private static List<string> Store<T>(IEnumerable<T> values, IReadOnlyList<T> all, IReadOnlyList<T> fallback)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(values);
        var chosen = values.ToHashSet();
        var ordered = all.Where(chosen.Contains).ToList();
        return ordered.Count == 0 || ordered.SequenceEqual(fallback)
            ? []
            : [.. ordered.Select(value => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()))];
    }
}
