using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Keys;
using JustPractise.Core.Metronome;
using JustPractise.Core.Exercises;

namespace JustPractise.Core.Settings;

/// <summary>Inhalt von <c>settings.json</c>: alles, was der Nutzer einstellt.</summary>
public sealed record AppSettings
{
    public const int CurrentFormat = 1;

    [JsonPropertyOrder(-1)]
    public int Format { get; init; } = CurrentFormat;

    public LanguageSettings Language { get; init; } = LanguageSettings.Default;

    public MetronomeSettings Metronome { get; init; } = MetronomeSettings.Default;

    public TimerSettings Timer { get; init; } = TimerSettings.Default;

    public TunerSettings Tuner { get; init; } = TunerSettings.Default;

    public KeyOfTheWeekSettings KeyOfTheWeek { get; init; } = KeyOfTheWeekSettings.Default;

    public ExerciseSettings Exercises { get; init; } = ExerciseSettings.Default;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }
}

public sealed record LanguageSettings : IDataSection
{
    public static LanguageSettings Default { get; } = new();

    /// <summary>Sprache der Oberfläche, z. B. <c>de</c>. <c>null</c> folgt dem System.</summary>
    public string? Ui { get; init; }

    /// <summary>
    /// Vorzeichen der Tonnamen: <c>flat</c> für b (Es, B♭); sonst Kreuz (Dis, A♯), wie in der MIDI-Spezifikation.
    /// </summary>
    public string? Accidentals { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public Tuner.Accidentals EffectiveAccidentals => Accidentals == "flat" ? Tuner.Accidentals.Flat : Tuner.Accidentals.Sharp;

    [JsonIgnore]
    public bool IsDefault => Ui is null && Accidentals is null && Unknown is not { Count: > 0 };

    public LanguageSettings WithAccidentals(Tuner.Accidentals accidentals) =>
        this with { Accidentals = accidentals == Tuner.Accidentals.Flat ? "flat" : null };
}

public sealed record MetronomeSettings : IDataSection
{
    public static MetronomeSettings Default { get; } = new();

    /// <summary>Die zuletzt verwendete Einstellung.</summary>
    public MetronomeSetup Current { get; init; } = MetronomeSetup.Default;

    /// <summary>Lautstärke der Schläge und damit des Metronoms in dB, unabhängig vom Player. Gehört nicht zu einer Einstellung.</summary>
    public double? VolumeDb { get; init; }

    /// <summary>Das Klangset als Name, z. B. <c>woodblock</c>; <c>null</c> heißt Klick. Bleibt Text, damit ein unbekanntes erhalten bleibt.</summary>
    public string? Sound { get; init; }

    /// <summary>Die erweiterten Einstellungen (Swing, Tempotrainer, Klang) sind aufgeklappt; <c>null</c> heißt zu.</summary>
    public bool? ShowAdvanced { get; init; }

    /// <summary>Eigene Klänge (Klangset <c>custom</c>): Pfade der Audiodateien; <c>null</c> heißt dort der Klick.</summary>
    public string? CustomAccentFile { get; init; }

    public string? CustomBeatFile { get; init; }

    public string? CustomSubdivisionFile { get; init; }

    [JsonIgnore]
    public CustomClickFiles CustomFiles => new(CustomAccentFile, CustomBeatFile, CustomSubdivisionFile);

    /// <summary>Lautstärke der betonten Eins in dB, auf derselben Skala; <c>null</c> heißt Standard (+4 dB).</summary>
    public double? AccentVolumeDb { get; init; }

    /// <summary>Lautstärke der Unterteilung in dB, auf derselben Skala; <c>null</c> heißt Standard (−6 dB).</summary>
    public double? SubdivisionVolumeDb { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public double EffectiveVolumeDb => EffectiveVolume(ClickLevel.Beat);

    [JsonIgnore]
    public ClickSet EffectiveSound => Enum.TryParse<ClickSet>(Sound, ignoreCase: true, out var set) && Enum.IsDefined(set) ? set : ClickSet.Click;

    [JsonIgnore]
    public bool IsDefault =>
        Current.IsDefault && ShowAdvanced is null && Sound is null && CustomAccentFile is null && CustomBeatFile is null && CustomSubdivisionFile is null && VolumeDb is null && AccentVolumeDb is null && SubdivisionVolumeDb is null && Unknown is not { Count: > 0 };

    public double EffectiveVolume(ClickLevel level) => Math.Clamp(
        level switch
        {
            ClickLevel.Accent => AccentVolumeDb,
            ClickLevel.Subdivision => SubdivisionVolumeDb,
            _ => VolumeDb,
        } ?? ClickLevels.DefaultDb(level),
        ClickLevels.MinDb,
        ClickLevels.MaxDb);

    public MetronomeSettings WithVolumeDb(double volumeDb) => WithVolume(ClickLevel.Beat, volumeDb);

    public MetronomeSettings WithCustomFiles(CustomClickFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        return this with { CustomAccentFile = files.Accent, CustomBeatFile = files.Beat, CustomSubdivisionFile = files.Subdivision };
    }

    /// <summary>Setzt das Klangset; der Klick wird nicht gespeichert.</summary>
    public MetronomeSettings WithSound(ClickSet set) =>
        this with { Sound = set == ClickSet.Click ? null : JsonNamingPolicy.CamelCase.ConvertName(set.ToString()) };

    /// <summary>Setzt eine Lautstärke, auf 0,1 dB gerundet. Der Standard wird nicht gespeichert.</summary>
    public MetronomeSettings WithVolume(ClickLevel level, double volumeDb)
    {
        var rounded = Math.Round(volumeDb, 1);
        double? stored = rounded == ClickLevels.DefaultDb(level) ? null : rounded;
        return level switch
        {
            ClickLevel.Accent => this with { AccentVolumeDb = stored },
            ClickLevel.Subdivision => this with { SubdivisionVolumeDb = stored },
            _ => this with { VolumeDb = stored },
        };
    }
}

/// <summary>Eine Metronom-Einstellung: Tempo, Taktart und Unterteilung. Später auch für benannte Einstellungen.</summary>
public sealed record MetronomeSetup : IDataSection
{
    public const int DefaultBpm = 120;
    public const int MinBpm = BeatClock.MinBpm;
    public const int MaxBpm = BeatClock.MaxBpm;

    public static MetronomeSetup Default { get; } = new();

    public int? Bpm { get; init; }

    /// <summary>Taktart als Text wie <c>4/4</c>. Bleibt als Text, damit eine unbekannte Angabe erhalten bleibt.</summary>
    public string? Meter { get; init; }

    /// <summary>Klicks pro Schlag, 2 bis 6; <c>null</c> heißt ohne Unterteilung.</summary>
    public int? Subdivisions { get; init; }

    /// <summary>Der Tempotrainer ist an; <c>null</c> heißt aus.</summary>
    public bool? Trainer { get; init; }

    /// <summary>Nach so vielen Takten steigt das Tempo; <c>null</c> heißt 4.</summary>
    public int? TrainerBars { get; init; }

    /// <summary>Um so viele BPM steigt das Tempo; <c>null</c> heißt 4.</summary>
    public int? TrainerStepBpm { get; init; }

    /// <summary>Swing ist an; <c>null</c> heißt aus.</summary>
    public bool? Swing { get; init; }

    /// <summary>Wie stark der Swing ist, in Prozent von 50 (gerade) bis 75 (punktiert); <c>null</c> heißt 60.</summary>
    public int? SwingPercent { get; init; }

    /// <summary>Die Eins betonen; <c>null</c> heißt ja (Standard), gespeichert wird nur <c>false</c>.</summary>
    public bool? AccentFirst { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>Beim ersten Einschalten ein sanfter Swing, etwas weniger als triolisch, wie bei Duke Ellington oder Count Basie.</summary>
    public const int DefaultSwingPercent = 60;
    public const int MinSwingPercent = 50;
    public const int MaxSwingPercent = 75;

    [JsonIgnore]
    public bool EffectiveTrainer => Trainer ?? false;

    [JsonIgnore]
    public int EffectiveTrainerBars => Math.Clamp(TrainerBars ?? TempoTrainer.DefaultBars, 1, TempoTrainer.MaxBars);

    [JsonIgnore]
    public int EffectiveTrainerStepBpm => Math.Clamp(TrainerStepBpm ?? TempoTrainer.DefaultStepBpm, 1, TempoTrainer.MaxStepBpm);

    [JsonIgnore]
    public bool EffectiveSwing => Swing ?? false;

    [JsonIgnore]
    public int EffectiveSwingPercent => Math.Clamp(SwingPercent ?? DefaultSwingPercent, MinSwingPercent, MaxSwingPercent);

    [JsonIgnore]
    public bool EffectiveAccentFirst => AccentFirst ?? true;

    [JsonIgnore]
    public int EffectiveSubdivisions => Math.Clamp(Subdivisions ?? 1, 1, BeatClock.MaxSubdivisions);

    [JsonIgnore]
    public int EffectiveBpm => Math.Clamp(Bpm ?? DefaultBpm, MinBpm, MaxBpm);

    [JsonIgnore]
    public Meter EffectiveMeter =>
        Metronome.Meter.TryParse(Meter, out var meter) ? meter : Metronome.Meter.FourFour;

    [JsonIgnore]
    public bool IsDefault => Bpm is null && Meter is null && Subdivisions is null && AccentFirst is null && Swing is null && SwingPercent is null && Trainer is null && TrainerBars is null && TrainerStepBpm is null && Unknown is not { Count: > 0 };

    public MetronomeSetup WithBpm(int bpm)
    {
        var clamped = Math.Clamp(bpm, MinBpm, MaxBpm);
        return this with { Bpm = clamped == DefaultBpm ? null : clamped };
    }

    public MetronomeSetup WithTrainer(bool trainer) => this with { Trainer = trainer ? true : null };

    public MetronomeSetup WithTrainerBars(int bars)
    {
        var clamped = Math.Clamp(bars, 1, TempoTrainer.MaxBars);
        return this with { TrainerBars = clamped == TempoTrainer.DefaultBars ? null : clamped };
    }

    public MetronomeSetup WithTrainerStepBpm(int stepBpm)
    {
        var clamped = Math.Clamp(stepBpm, 1, TempoTrainer.MaxStepBpm);
        return this with { TrainerStepBpm = clamped == TempoTrainer.DefaultStepBpm ? null : clamped };
    }

    public MetronomeSetup WithSwing(bool swing) => this with { Swing = swing ? true : null };

    public MetronomeSetup WithSwingPercent(int percent)
    {
        var clamped = Math.Clamp(percent, MinSwingPercent, MaxSwingPercent);
        return this with { SwingPercent = clamped == DefaultSwingPercent ? null : clamped };
    }

    public MetronomeSetup WithAccentFirst(bool accent) => this with { AccentFirst = accent ? null : false };

    public MetronomeSetup WithSubdivisions(int subdivisions)
    {
        var clamped = Math.Clamp(subdivisions, 1, BeatClock.MaxSubdivisions);
        return this with { Subdivisions = clamped == 1 ? null : clamped };
    }

    public MetronomeSetup WithMeter(Meter meter) =>
        this with { Meter = meter == Metronome.Meter.FourFour ? null : meter.ToString() };
}

/// <summary>Der Übetimer: die zuletzt eingestellte Dauer in ganzen Minuten.</summary>
public sealed record TimerSettings : IDataSection
{
    public const int DefaultMinutes = 10;
    public const int MinMinutes = 1;
    public const int MaxMinutes = 60;

    public static TimerSettings Default { get; } = new();

    public int? Minutes { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public int EffectiveMinutes => Math.Clamp(Minutes ?? DefaultMinutes, MinMinutes, MaxMinutes);

    [JsonIgnore]
    public bool IsDefault => Minutes is null && Unknown is not { Count: > 0 };

    public TimerSettings WithMinutes(int minutes)
    {
        var clamped = Math.Clamp(minutes, MinMinutes, MaxMinutes);
        return this with { Minutes = clamped == DefaultMinutes ? null : clamped };
    }
}

/// <summary>Das Stimmgerät: Kammerton und Stimmung des Instruments.</summary>
public sealed record TunerSettings : IDataSection
{
    public const double DefaultReferenceHz = 440;
    public const double MinReferenceHz = 415;
    public const double MaxReferenceHz = 466;

    public static TunerSettings Default { get; } = new();

    /// <summary>Kammerton (A4) in Hz, 415 bis 466; ohne Angabe 440.</summary>
    public double? ReferenceHz { get; init; }

    /// <summary>
    /// Stimmung als Halbtöne, die der notierte Ton über dem klingenden liegt: 2 für B, 9 für Es, 7 für F, 3 für A;
    /// ohne Angabe 0 (C, klingend).
    /// </summary>
    public int? TransposeSemitones { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public double EffectiveReferenceHz => Math.Clamp(ReferenceHz ?? DefaultReferenceHz, MinReferenceHz, MaxReferenceHz);

    [JsonIgnore]
    public int EffectiveTransposeSemitones => Math.Clamp(TransposeSemitones ?? 0, -24, 24);

    [JsonIgnore]
    public bool IsDefault => ReferenceHz is null && TransposeSemitones is null && Unknown is not { Count: > 0 };

    public TunerSettings WithReferenceHz(double hz)
    {
        var clamped = Math.Clamp(Math.Round(hz, 1), MinReferenceHz, MaxReferenceHz);
        return this with { ReferenceHz = clamped == DefaultReferenceHz ? null : clamped };
    }

    public TunerSettings WithTransposeSemitones(int semitones) =>
        this with { TransposeSemitones = semitones == 0 ? null : semitones };
}
