using System.Text.Json;
using System.Text.Json.Serialization;

namespace JustPractise.Core.Instruments;

/// <summary>Ein eigenes Instrument, aus einer <see cref="InstrumentTemplate">Vorlage</see> oder selbst angelegt.</summary>
public sealed record Instrument
{
    public const int MinNote = 12;
    public const int MaxNote = 120;

    private const int DefaultLowest = 60;
    private const int DefaultHighest = 84;

    /// <summary>Kennung, die beim Umbenennen gleich bleibt; andere Einstellungen können sich darauf beziehen.</summary>
    public string Id { get; init; } = "";

    /// <summary>Die Vorlage, aus der es entstand; <c>null</c> für ein selbst angelegtes.</summary>
    public string? Template { get; init; }

    /// <summary>Der eigene Name; <c>null</c> heißt wie die Vorlage, in der Sprache der Oberfläche.</summary>
    public string? Name { get; init; }

    /// <summary>Halbtöne, die der notierte Ton über dem klingenden liegt, z. B. 2 für B; <c>null</c> für C.</summary>
    public int? TransposeSemitones { get; init; }

    /// <summary>Das Stimmgerät zeigt bei diesem Instrument den klingenden Ton; ohne Angabe den notierten.</summary>
    public bool? TunerShowsSounding { get; init; }

    /// <summary>Der tiefste Ton als MIDI-Nummer, wie er in den Noten des Instruments steht.</summary>
    public int? Lowest { get; init; }

    /// <summary>Der höchste Ton als MIDI-Nummer, wie er in den Noten des Instruments steht.</summary>
    public int? Highest { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public int EffectiveTransposeSemitones => Math.Clamp(TransposeSemitones ?? 0, -24, 24);

    [JsonIgnore]
    public int EffectiveLowest => Math.Clamp(Lowest ?? DefaultLowest, MinNote, MaxNote);

    /// <summary>Nie unter <see cref="EffectiveLowest"/>, auch wenn die Datei von Hand geändert wurde.</summary>
    [JsonIgnore]
    public int EffectiveHighest => Math.Clamp(Highest ?? DefaultHighest, EffectiveLowest, MaxNote);

    [JsonIgnore]
    public NoteRange Range => new(EffectiveLowest, EffectiveHighest);

    /// <summary>Ein neues Instrument aus <paramref name="template"/>, ohne Vorlage ein leeres in C über zwei Oktaven.</summary>
    public static Instrument Create(string id, InstrumentTemplate? template) => new()
    {
        Id = id,
        Template = template?.Id,
        Lowest = template?.Lowest ?? DefaultLowest,
        Highest = template?.Highest ?? DefaultHighest,
        TransposeSemitones = template?.TransposeSemitones is null or 0 ? null : template.TransposeSemitones,
    };

    /// <summary>Setzt den Namen; leer heißt wieder wie die Vorlage.</summary>
    public Instrument WithName(string? name) => this with { Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim() };

    public Instrument WithTransposeSemitones(int semitones) => this with { TransposeSemitones = semitones == 0 ? null : semitones };

    public Instrument WithTunerShowsSounding(bool value) => this with { TunerShowsSounding = value ? true : null };

    /// <summary>Setzt den tiefsten Ton, höchstens bis zum höchsten.</summary>
    public Instrument WithLowest(int note) => this with { Lowest = Math.Clamp(note, MinNote, EffectiveHighest) };

    /// <summary>Setzt den höchsten Ton, mindestens den tiefsten.</summary>
    public Instrument WithHighest(int note) => this with { Highest = Math.Clamp(note, EffectiveLowest, MaxNote) };
}
