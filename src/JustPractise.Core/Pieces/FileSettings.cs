using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.Analysis;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Instruments;

namespace JustPractise.Core.Pieces;

/// <summary>Einstellungen einer Audiodatei in der Sidecar-Datei. <c>null</c> heißt Standardwert.</summary>
public sealed record FileSettings : IDataSection
{
    public const double MinTempo = 0.5;
    public const double MaxTempo = 1.5;
    public const int MinBpm = 30;
    public const int MaxBpm = 400;

    /// <summary>So viele Halbtöne geht das Transponieren höchstens nach oben und nach unten.</summary>
    public const int MaxTranspose = 6;

    public static FileSettings Default { get; } = new();

    /// <summary>Tempo als Faktor, 0.8 entspricht 80 %.</summary>
    public double? Tempo { get; init; }

    /// <summary>Verstärkung in dB, 0 heißt unverändert.</summary>
    public double? VolumeDb { get; init; }

    /// <summary>Die Übeabschnitte, der erste beginnt bei 0. <c>null</c> heißt ein einziger Abschnitt, ohne Übemarker.</summary>
    public IReadOnlyList<SectionSettings>? Sections { get; init; }

    /// <summary>Der gewählte Übeabschnitt, <c>null</c> heißt das ganze Stück.</summary>
    public int? Selected { get; init; }

    /// <summary>Die Auswahl wird nahtlos wiederholt. <c>null</c> heißt aus.</summary>
    public bool? Loop { get; init; }

    /// <summary>Die Tonart von Hand, z. B. <c>Ebm</c>. <c>null</c> heißt: aus dem Namen oder erkannt.</summary>
    public string? Key { get; init; }

    /// <summary>Das Tempo des Stücks in BPM von Hand. <c>null</c> heißt: aus dem Namen oder erkannt.</summary>
    public int? Bpm { get; init; }

    /// <summary>Um so viele Halbtöne ist das Stück transponiert, −6 bis +6. <c>null</c> heißt wie aufgenommen.</summary>
    public int? Transpose { get; init; }

    /// <summary>Gleicht aus, wie weit die Aufnahme neben dem Kammerton liegt. <c>null</c> heißt aus.</summary>
    public bool? FineTune { get; init; }

    /// <summary>
    /// Abweichende Einstellungen weiterer Instrumente, über deren Kennung; die Felder darüber gelten für das
    /// Hauptinstrument (siehe <see cref="JustPractise.Core.Instruments.InstrumentSettings.Main"/>). Tonart und BPM beschreiben die
    /// Aufnahme und stehen deshalb nur oben.
    /// </summary>
    public IReadOnlyDictionary<string, FileSettings>? Instruments { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public int EffectiveTranspose => Math.Clamp(Transpose ?? 0, -MaxTranspose, MaxTranspose);

    [JsonIgnore]
    public double EffectiveTempo => Math.Clamp(Tempo ?? 1.0, MinTempo, MaxTempo);

    [JsonIgnore]
    public double EffectiveVolumeDb => VolumeDb ?? 0.0;

    [JsonIgnore]
    public bool IsDefault => Tempo is null && VolumeDb is null && Sections is null && Selected is null && Loop is null && Key is null && Bpm is null && Transpose is null && FineTune is null && Instruments is not { Count: > 0 } && Unknown is not { Count: > 0 };

    /// <summary>Was für ein Instrument gilt; <c>null</c> für das Hauptinstrument.</summary>
    public FileSettings For(string? instrument)
    {
        if (instrument is null)
        {
            return this with { Instruments = null };
        }

        var own = Instruments?.GetValueOrDefault(instrument) ?? Default;
        return own with { Key = Key, Bpm = Bpm };
    }

    /// <summary>Übernimmt die Einstellungen eines Instruments; die der anderen bleiben. Tonart und BPM gelten für alle.</summary>
    public FileSettings With(string? instrument, FileSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (instrument is null)
        {
            return settings with { Instruments = Instruments };
        }

        var instruments = (Instruments ?? new Dictionary<string, FileSettings>())
            .With(instrument, settings with { Key = null, Bpm = null, Instruments = null });
        return this with { Key = settings.Key, Bpm = settings.Bpm, Instruments = instruments.Count > 0 ? instruments : null };
    }

    /// <summary>Setzt das Tempo, auf ganze Prozent gerundet. 100 % wird nicht gespeichert.</summary>
    public FileSettings WithTempo(double tempo)
    {
        var rounded = Math.Round(Math.Clamp(tempo, MinTempo, MaxTempo), 2);
        return this with { Tempo = rounded == 1.0 ? null : rounded };
    }

    /// <summary>Setzt die Lautstärke, auf 0,1 dB gerundet. 0 dB wird nicht gespeichert.</summary>
    public FileSettings WithVolumeDb(double volumeDb)
    {
        var rounded = Math.Round(volumeDb, 1);
        return this with { VolumeDb = rounded == 0.0 ? null : rounded };
    }

    /// <summary>Schaltet den Loop. Aus wird nicht gespeichert.</summary>
    public FileSettings WithLoop(bool loop) => this with { Loop = loop ? true : null };

    /// <summary>Setzt die Tonart von Hand; <c>null</c> nimmt wieder die aus dem Namen oder die erkannte.</summary>
    public FileSettings WithKey(PieceKey? key) => this with { Key = key?.ToFile() };

    /// <summary>Setzt das Tempo des Stücks von Hand; <c>null</c> nimmt wieder das aus dem Namen oder das erkannte.</summary>
    public FileSettings WithBpm(int? bpm) => this with { Bpm = bpm is { } value ? Math.Clamp(value, MinBpm, MaxBpm) : null };

    /// <summary>Transponiert um Halbtöne. 0 wird nicht gespeichert.</summary>
    public FileSettings WithTranspose(int semitones)
    {
        var clamped = Math.Clamp(semitones, -MaxTranspose, MaxTranspose);
        return this with { Transpose = clamped == 0 ? null : clamped };
    }

    /// <summary>Schaltet die Feinstimmung. Aus wird nicht gespeichert.</summary>
    public FileSettings WithFineTune(bool fineTune) => this with { FineTune = fineTune ? true : null };

    /// <summary>Übernimmt Übemarker und Auswahl. Ohne Übemarker und mit dem ganzen Stück gewählt wird nichts gespeichert.</summary>
    public FileSettings WithSections(PracticeSections sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        if (sections.Markers.Count == 0)
        {
            return this with { Sections = null, Selected = null };
        }

        // Bekannte Abschnitte behalten unbekannte Felder (z. B. Namen aus einer neueren Version).
        var known = (Sections ?? []).GroupBy(section => section.StartMs).ToDictionary(group => group.Key, group => group.First());
        var list = new List<SectionSettings>(sections.Count);
        for (var i = 0; i < sections.Count; i++)
        {
            var start = sections.StartMs(i);
            list.Add(known.TryGetValue(start, out var existing) ? existing : new SectionSettings { StartMs = start });
        }

        return this with { Sections = list, Selected = sections.Selected };
    }
}

/// <summary>Ein Übeabschnitt, in ganzen Millisekunden vom Anfang des Stücks.</summary>
public sealed record SectionSettings
{
    public int StartMs { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }
}
