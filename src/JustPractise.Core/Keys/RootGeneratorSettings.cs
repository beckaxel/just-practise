using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Keys;

/// <summary>
/// Der Grundton-Generator in <c>settings.json</c>: gewählte Töne, F♯ oder G♭, die offene Karte und der restliche
/// Stapel. Liegt in den Einstellungen, damit der Stapel jeden Neustart übersteht und mit der Datei umzieht.
/// </summary>
public sealed record RootGeneratorSettings : IDataSection
{
    public static RootGeneratorSettings Default { get; } = new();

    /// <summary>Die gewählten Töne; leer heißt alle zwölf.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>G♭ statt F♯; <c>null</c> heißt F♯.</summary>
    public bool? FlatSixth { get; init; }

    /// <summary>Die offene Karte; <c>null</c>, bevor man zum ersten Mal zieht.</summary>
    public string? Current { get; init; }

    /// <summary>Der restliche Stapel von oben nach unten.</summary>
    public IReadOnlyList<string> Deck { get; init; } = [];

    /// <summary>Die Karten dieser Runde vor der offenen, die älteste zuerst; damit geht es nach einem Neustart auch zurück.</summary>
    public IReadOnlyList<string> Drawn { get; init; } = [];

    /// <summary>Alle Karten der vorherigen Runde, die älteste zuerst.</summary>
    public IReadOnlyList<string> Previous { get; init; } = [];

    /// <summary>Beim Zurückblättern in der vorherigen Runde: die Karten der laufenden.</summary>
    public IReadOnlyList<string> Upcoming { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool EffectiveFlatSixth => FlatSixth ?? false;

    [JsonIgnore]
    public bool IsDefault => Keys.Count == 0 && FlatSixth is null && Current is null && Deck.Count == 0 && Drawn.Count == 0
        && Previous.Count == 0 && Upcoming.Count == 0 && Unknown is not { Count: > 0 };

    /// <summary>Der Stapel aus der Datei; unbekannte Namen zählen nicht.</summary>
    public KeyDeck ToDeck() => new(Parse(Keys), KeyName.FromFile(Current), Parse(Deck), Parse(Drawn), Parse(Previous), Parse(Upcoming));

    /// <summary>Übernimmt den Stapel; alle zwölf gewählt wird nicht gespeichert.</summary>
    public RootGeneratorSettings WithDeck(KeyDeck deck)
    {
        ArgumentNullException.ThrowIfNull(deck);
        var flat = EffectiveFlatSixth;
        return this with
        {
            Keys = deck.Selected.Count == KeyDeck.Circle.Count ? [] : [.. deck.Selected.Select(key => KeyName.ToFile(key, flat))],
            Current = deck.Current is { } current ? KeyName.ToFile(current, flat) : null,
            Deck = [.. deck.Deck.Select(key => KeyName.ToFile(key, flat))],
            Drawn = [.. deck.Drawn.Select(key => KeyName.ToFile(key, flat))],
            Previous = [.. deck.Previous.Select(key => KeyName.ToFile(key, flat))],
            Upcoming = [.. deck.Upcoming.Select(key => KeyName.ToFile(key, flat))],
        };
    }

    /// <summary>F♯ oder G♭; die Namen in der Datei folgen.</summary>
    public RootGeneratorSettings WithFlatSixth(bool flat) =>
        (this with { FlatSixth = flat ? true : null }).WithDeck(ToDeck());

    private static IEnumerable<int> Parse(IEnumerable<string> names) => names.Select(KeyName.FromFile).OfType<int>();
}
