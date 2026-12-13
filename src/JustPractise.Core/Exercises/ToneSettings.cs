using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Die Töne zum Anhören, gemeinsam für Intervall- und Akkordübung: Lautstärke, Lage und ob die Klaviertastatur klingt.
/// </summary>
public sealed record ToneSettings : IDataSection
{
    public static ToneSettings Default { get; } = new();

    /// <summary>Der Wert von <see cref="Range"/> für die tiefe Lage.</summary>
    public const string LowRange = "low";

    public const double MinVolumeDb = -30;

    /// <summary>Die Töne haben bei 0 dB 0,4 Spitze; lauter als +6 dB würden sie übersteuern.</summary>
    public const double MaxVolumeDb = 6;

    /// <summary>Die Lautstärke aller Töne in dB; ohne Angabe 0.</summary>
    public double? VolumeDb { get; init; }

    /// <summary>Die Lage: <c>low</c> (Grundton C3 bis H3); ohne Angabe hoch (C4 bis H4).</summary>
    public string? Range { get; init; }

    /// <summary>Ob die Klaviertastatur beim Antippen klingt; ohne Angabe ja.</summary>
    public bool? KeyboardSound { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public double EffectiveVolumeDb => Math.Clamp(VolumeDb ?? 0, MinVolumeDb, MaxVolumeDb);

    [JsonIgnore]
    public bool IsLow => string.Equals(Range, LowRange, StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool KeyboardSounds => KeyboardSound ?? true;

    [JsonIgnore]
    public bool IsDefault => VolumeDb is null && Range is null && KeyboardSound is null && Unknown is not { Count: > 0 };

    /// <summary>
    /// Der klingende Grundton als MIDI-Zahl in der gewählten Lage: hoch zwischen C4 (60) und H4, tief zwischen C3 und
    /// H3. Ein E♭-Instrument liest „A“, es klingt ein C; <paramref name="transposition"/> ist dafür 9.
    /// </summary>
    public int SoundingRoot(int writtenRoot, int transposition) =>
        (IsLow ? 48 : 60) + ((((writtenRoot - transposition) % 12) + 12) % 12);

    /// <summary>
    /// Der klingende Ton einer Taste der Klaviertastatur als MIDI-Zahl; <paramref name="key"/> zählt die Halbtöne über
    /// ihrem untersten C. Sie ist beschriftet, wie das Instrument liest, und klingt deshalb transponiert wie die Töne
    /// der Aufgabe. Das unterste C liegt so, dass zwei Oktaven jeden Grundton in seiner Lage enthalten.
    /// </summary>
    public int SoundingKey(int key, int transposition) =>
        (IsLow ? 48 : 60) - (((transposition % 12) + 12) % 12) + key;

    /// <summary>Die Lautstärke, auf 0,1 dB gerundet; 0 dB wird nicht gespeichert.</summary>
    public ToneSettings WithVolumeDb(double volumeDb)
    {
        var rounded = Math.Round(volumeDb, 1);
        return this with { VolumeDb = rounded == 0 ? null : rounded };
    }

    public ToneSettings WithLow(bool low) => this with { Range = low ? LowRange : null };

    public ToneSettings WithKeyboardSound(bool sounds) => this with { KeyboardSound = sounds ? null : false };
}
