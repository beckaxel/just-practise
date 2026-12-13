using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;

namespace JustPractise.Core.Instruments;

/// <summary>Die eigenen Instrumente und welches davon gerade geübt wird.</summary>
public sealed record InstrumentSettings : IDataSection
{
    public static InstrumentSettings Default { get; } = new();

    public IReadOnlyList<Instrument> Own { get; init; } = [];

    /// <summary>Die <see cref="Instrument.Id"/> des gewählten Instruments; <c>null</c>, solange keines gewählt ist.</summary>
    public string? Selected { get; init; }

    /// <summary>
    /// Das Hauptinstrument: Ihm gehört alles, was es schon vor den Instrumenten gab (Musikordner, Metronom, Übungen,
    /// Einstellungen in den Sidecar-Dateien), an der bisherigen Stelle. Weitere Instrumente haben eigene Abschnitte.
    /// Bleibt stehen, auch wenn es entfernt wird. <c>null</c>: das gewählte.
    /// </summary>
    public string? Main { get; init; }

    /// <summary>Das Metronom der weiteren Instrumente, über deren <see cref="Instrument.Id"/>.</summary>
    public IReadOnlyDictionary<string, MetronomeSettings> Metronomes { get; init; } = new Dictionary<string, MetronomeSettings>();

    /// <summary>Die Übungen der weiteren Instrumente, über deren <see cref="Instrument.Id"/>.</summary>
    public IReadOnlyDictionary<string, ExerciseSettings> Exercises { get; init; } = new Dictionary<string, ExerciseSettings>();

    /// <summary>Unter welcher Kennung die Daten des gewählten Instruments stehen; <c>null</c> für das Hauptinstrument.</summary>
    [JsonIgnore]
    public string? Scope =>
        Selected is null || Selected == (Main ?? Selected) || Own.All(instrument => instrument.Id != Selected) ? null : Selected;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => Own.Count == 0 && Selected is null && Main is null && Metronomes.Count == 0 && Exercises.Count == 0 && Unknown is not { Count: > 0 };
}
