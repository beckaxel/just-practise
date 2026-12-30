using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Keys;
using JustPractise.Core.Metronome;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Timer;

namespace JustPractise.Core.Settings;

/// <summary>Inhalt von <c>settings.json</c>: alles, was der Nutzer einstellt.</summary>
public sealed record AppSettings
{
    public const int CurrentFormat = 1;

    [JsonPropertyOrder(-1)]
    public int Format { get; init; } = CurrentFormat;

    public LanguageSettings Language { get; init; } = LanguageSettings.Default;

    public AppearanceSettings Appearance { get; init; } = AppearanceSettings.Default;

    public InstrumentSettings Instruments { get; init; } = InstrumentSettings.Default;

    public MetronomeSettings Metronome { get; init; } = MetronomeSettings.Default;

    public TimerSettings Timer { get; init; } = TimerSettings.Default;

    public TunerSettings Tuner { get; init; } = TunerSettings.Default;

    /// <summary>In der Datei noch unter dem früheren Namen, damit vorhandene Stapel erhalten bleiben.</summary>
    [JsonPropertyName("keyOfTheWeek")]
    public RootGeneratorSettings RootGenerator { get; init; } = RootGeneratorSettings.Default;

    public CircleOfFifthsSettings CircleOfFifths { get; init; } = CircleOfFifthsSettings.Default;

    public ExerciseSettings Exercises { get; init; } = ExerciseSettings.Default;

    /// <summary>Eigene Vorlagen der Intervallübung, für alle Instrumente.</summary>
    public IReadOnlyList<IntervalPreset> IntervalPresets { get; init; } = [];

    /// <summary>
    /// Nach so vielen Sekunden kommt in den Übungen nach der Antwort von selbst die nächste Aufgabe, für alle Übungen
    /// und Instrumente; ohne Angabe 3. Gelesen über <see cref="EffectiveAnswerTime"/>.
    /// </summary>
    public double? AnswerSeconds { get; init; }

    /// <summary>
    /// Ob in den Übungen nach der Antwort von selbst die nächste Aufgabe kommt, für alle Übungen und Instrumente; ohne
    /// Angabe ja. Gelesen über <see cref="EffectiveAutoAdvance"/>.
    /// </summary>
    [JsonPropertyName("autoPlay")] // hieß früher so; die Dateien behalten den Namen
    public bool? AutoAdvance { get; init; }

    /// <summary>
    /// Wo ein Werkzeug steht, <c>above</c> über oder <c>below</c> unter dem Player, über seinen Namen, z. B.
    /// <c>tuner</c>; ohne Angabe die Grundeinstellung.
    /// </summary>
    public IReadOnlyDictionary<string, string> ToolPositions { get; init; } = new Dictionary<string, string>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>Die Werte, die für <see cref="AnswerSeconds"/> zur Wahl stehen.</summary>
    public static IReadOnlyList<TimeSpan> AnswerTimes { get; } =
        [.. new[] { 1.5, 2, 2.5, 3, 4, 5 }.Select(TimeSpan.FromSeconds)];

    private static readonly TimeSpan DefaultAnswerTime = TimeSpan.FromSeconds(3);

    /// <summary>Die Zeit bis zur nächsten Aufgabe; was nicht zur Wahl steht, zählt als keine Angabe.</summary>
    [JsonIgnore]
    public TimeSpan EffectiveAnswerTime => AnswerTimes.FirstOrDefault(time => time.TotalSeconds == AnswerSeconds, DefaultAnswerTime);

    [JsonIgnore]
    public bool EffectiveAutoAdvance => AutoAdvance ?? true;

    public AppSettings WithAutoAdvance(bool on) => this with { AutoAdvance = on ? null : false };

    public AppSettings WithAnswerTime(TimeSpan time) =>
        this with { AnswerSeconds = time == DefaultAnswerTime ? null : time.TotalSeconds };

    /// <summary>Speichert eine Vorlage; heißt schon eine so, wird sie an ihrer Stelle ersetzt.</summary>
    public AppSettings WithIntervalPreset(IntervalPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        return this with
        {
            IntervalPresets = IntervalPresets.Any(other => other.IsNamed(preset.Name))
                ? [.. IntervalPresets.Select(other => other.IsNamed(preset.Name) ? preset : other)]
                : [.. IntervalPresets, preset],
        };
    }

    public AppSettings WithoutIntervalPreset(string name) =>
        this with { IntervalPresets = [.. IntervalPresets.Where(preset => !preset.IsNamed(name))] };

    /// <summary>Das Metronom eines Instruments; <c>null</c> für das Hauptinstrument.</summary>
    public MetronomeSettings MetronomeFor(string? instrument) => instrument is null
        ? Metronome
        : Instruments.Metronomes.GetValueOrDefault(instrument) ?? MetronomeSettings.Default;

    public AppSettings WithMetronome(string? instrument, MetronomeSettings metronome)
    {
        ArgumentNullException.ThrowIfNull(metronome);
        if (instrument is null)
        {
            return this with { Metronome = metronome };
        }

        return this with { Instruments = Instruments with { Metronomes = Instruments.Metronomes.With(instrument, metronome) } };
    }

    /// <summary>Die Übungen eines Instruments; <c>null</c> für das Hauptinstrument.</summary>
    public ExerciseSettings ExercisesFor(string? instrument) => instrument is null
        ? Exercises
        : Instruments.Exercises.GetValueOrDefault(instrument) ?? ExerciseSettings.Default;

    public AppSettings WithExercises(string? instrument, ExerciseSettings exercises)
    {
        ArgumentNullException.ThrowIfNull(exercises);
        return instrument is null
            ? this with { Exercises = exercises }
            : this with { Instruments = Instruments with { Exercises = Instruments.Exercises.With(instrument, exercises) } };
    }
}

public sealed record LanguageSettings : IDataSection
{
    public static LanguageSettings Default { get; } = new();

    /// <summary>Sprache der Oberfläche, z. B. <c>de</c>. <c>null</c> folgt dem System.</summary>
    public string? Ui { get; init; }

    /// <summary>
    /// Vorzeichen der Tonnamen: <c>flat</c> für b (Es, B♭), <c>both</c> für beide (D♯/E♭); sonst Kreuz (Dis, A♯), wie in der MIDI-Spezifikation.
    /// </summary>
    public string? Accidentals { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public Tuner.Accidentals EffectiveAccidentals => Accidentals switch
    {
        "flat" => Tuner.Accidentals.Flat,
        "both" => Tuner.Accidentals.Both,
        _ => Tuner.Accidentals.Sharp,
    };

    [JsonIgnore]
    public bool IsDefault => Ui is null && Accidentals is null && Unknown is not { Count: > 0 };

    public LanguageSettings WithAccidentals(Tuner.Accidentals accidentals) =>
        this with
        {
            Accidentals = accidentals switch
            {
                Tuner.Accidentals.Flat => "flat",
                Tuner.Accidentals.Both => "both",
                _ => null,
            },
        };
}

/// <summary>Helles oder dunkles Design, oder wie es das System vorgibt.</summary>
public enum Theme
{
    System,
    Light,
    Dark,
}

public sealed record AppearanceSettings : IDataSection
{
    public static AppearanceSettings Default { get; } = new();

    /// <summary><c>light</c> oder <c>dark</c>; <c>null</c> folgt dem System. Bleibt Text, damit ein unbekanntes erhalten bleibt.</summary>
    public string? Theme { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public Theme EffectiveTheme => Theme switch
    {
        "light" => Settings.Theme.Light,
        "dark" => Settings.Theme.Dark,
        _ => Settings.Theme.System,
    };

    [JsonIgnore]
    public bool IsDefault => Theme is null && Unknown is not { Count: > 0 };

    public AppearanceSettings WithTheme(Theme theme) => this with
    {
        Theme = theme switch
        {
            Settings.Theme.Light => "light",
            Settings.Theme.Dark => "dark",
            _ => null,
        },
    };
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

    /// <summary>Schläge fallen zufällig aus; <c>null</c> heißt nein.</summary>
    public bool? Skip { get; init; }

    /// <summary>Wie viele Schläge im Schnitt ausfallen, in Prozent von 5 bis 90; <c>null</c> heißt 20.</summary>
    public int? SkipPercent { get; init; }

    /// <summary>Die Eins betonen; <c>null</c> heißt ja (Standard), gespeichert wird nur <c>false</c>.</summary>
    public bool? AccentFirst { get; init; }

    /// <summary>Die weiteren betonten Schläge, gezählt ab 1, also ab 2 aufwärts; <c>null</c> heißt keine.</summary>
    public IReadOnlyList<int>? Accents { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>Beim ersten Einschalten ein sanfter Swing, etwas weniger als triolisch, wie bei Duke Ellington oder Count Basie.</summary>
    public const int DefaultSwingPercent = 60;
    public const int MinSwingPercent = 50;
    public const int MaxSwingPercent = 75;

    public const int DefaultSkipPercent = 20;
    public const int MinSkipPercent = 5;
    public const int MaxSkipPercent = 90;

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
    public bool EffectiveSkip => Skip ?? false;

    [JsonIgnore]
    public int EffectiveSkipPercent => Math.Clamp(SkipPercent ?? DefaultSkipPercent, MinSkipPercent, MaxSkipPercent);

    [JsonIgnore]
    public BeatAccents EffectiveAccents => (Accents ?? []).Where(beat => beat > 1)
        .Aggregate(BeatAccents.First.With(0, AccentFirst ?? true), (accents, beat) => accents.With(beat - 1, true));

    [JsonIgnore]
    public int EffectiveSubdivisions => Math.Clamp(Subdivisions ?? 1, 1, BeatClock.MaxSubdivisions);

    [JsonIgnore]
    public int EffectiveBpm => Math.Clamp(Bpm ?? DefaultBpm, MinBpm, MaxBpm);

    [JsonIgnore]
    public Meter EffectiveMeter =>
        Metronome.Meter.TryParse(Meter, out var meter) ? meter : Metronome.Meter.FourFour;

    [JsonIgnore]
    public bool IsDefault => Bpm is null && Meter is null && Subdivisions is null && AccentFirst is null && Accents is not { Count: > 0 } && Swing is null && SwingPercent is null && Skip is null && SkipPercent is null && Trainer is null && TrainerBars is null && TrainerStepBpm is null && Unknown is not { Count: > 0 };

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

    public MetronomeSetup WithSkip(bool skip) => this with { Skip = skip ? true : null };

    public MetronomeSetup WithSkipPercent(int percent)
    {
        var clamped = Math.Clamp(percent, MinSkipPercent, MaxSkipPercent);
        return this with { SkipPercent = clamped == DefaultSkipPercent ? null : clamped };
    }

    public MetronomeSetup WithAccents(BeatAccents accents)
    {
        int[] others = [.. Enumerable.Range(2, 31).Where(beat => accents.Contains(beat - 1))];
        return this with { AccentFirst = accents.Contains(0) ? null : false, Accents = others.Length == 0 ? null : others };
    }

    public MetronomeSetup WithSubdivisions(int subdivisions)
    {
        var clamped = Math.Clamp(subdivisions, 1, BeatClock.MaxSubdivisions);
        return this with { Subdivisions = clamped == 1 ? null : clamped };
    }

    public MetronomeSetup WithMeter(Meter meter) =>
        this with { Meter = meter == Metronome.Meter.FourFour ? null : meter.ToString() };
}

/// <summary>Ob und womit sich der abgelaufene Übetimer bemerkbar macht; ab Werk still.</summary>
public sealed record TimerSoundSettings : IDataSection
{
    public const double MinVolumeDb = -30;
    public const double MaxVolumeDb = 6;

    public static TimerSoundSettings Default { get; } = new();

    public bool? Enabled { get; init; }

    /// <summary>Der Klang als Name, z. B. <c>bell</c>; <c>null</c> heißt Gong. Bleibt Text, damit ein unbekannter erhalten bleibt.</summary>
    public string? Sound { get; init; }

    /// <summary>Die eigene Audiodatei; bleibt stehen, auch wenn ein anderer Klang gewählt ist.</summary>
    public string? File { get; init; }

    public double? VolumeDb { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsEnabled => Enabled == true;

    [JsonIgnore]
    public TimerSound EffectiveSound =>
        Enum.TryParse<TimerSound>(Sound, ignoreCase: true, out var sound) && Enum.IsDefined(sound) ? sound : TimerSound.Gong;

    [JsonIgnore]
    public double EffectiveVolumeDb => Math.Clamp(VolumeDb ?? 0, MinVolumeDb, MaxVolumeDb);

    [JsonIgnore]
    public bool IsDefault => Enabled is null && Sound is null && File is null && VolumeDb is null && Unknown is not { Count: > 0 };

    public TimerSoundSettings WithEnabled(bool enabled) => this with { Enabled = enabled ? true : null };

    public TimerSoundSettings WithSound(TimerSound sound) =>
        this with { Sound = sound == TimerSound.Gong ? null : JsonNamingPolicy.CamelCase.ConvertName(sound.ToString()) };

    /// <summary>Setzt die Lautstärke, auf 0,1 dB gerundet.</summary>
    public TimerSoundSettings WithVolumeDb(double volumeDb)
    {
        var rounded = Math.Round(Math.Clamp(volumeDb, MinVolumeDb, MaxVolumeDb), 1);
        return this with { VolumeDb = rounded == 0 ? null : rounded };
    }
}

/// <summary>Der Übetimer: die zuletzt eingestellte Dauer in ganzen Minuten und sein Klang beim Ablaufen.</summary>
public sealed record TimerSettings : IDataSection
{
    public const int DefaultMinutes = 10;
    public const int MinMinutes = 1;
    public const int MaxMinutes = 60;

    public static TimerSettings Default { get; } = new();

    /// <summary>Unter diesem Namen stehen in <see cref="OwnSounds"/> die Einstellungen des Hauptinstruments.</summary>
    public const string MainInstrument = "main";

    public int? Minutes { get; init; }

    /// <summary>Der Klang für alle Instrumente.</summary>
    public TimerSoundSettings Sound { get; init; } = TimerSoundSettings.Default;

    /// <summary>Jedes Instrument hat seinen eigenen Klang; <c>null</c> heißt, <see cref="Sound"/> gilt für alle.</summary>
    public bool? SoundPerInstrument { get; init; }

    /// <summary>Die eigenen Klänge der Instrumente; sie bleiben stehen, auch solange der gemeinsame gilt.</summary>
    public IReadOnlyDictionary<string, TimerSoundSettings> OwnSounds { get; init; } = new Dictionary<string, TimerSoundSettings>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public int EffectiveMinutes => Math.Clamp(Minutes ?? DefaultMinutes, MinMinutes, MaxMinutes);

    [JsonIgnore]
    public bool IsDefault => Minutes is null && Sound.IsDefault && SoundPerInstrument is null && OwnSounds.Count == 0 && Unknown is not { Count: > 0 };

    /// <summary>
    /// Der Klang, der für ein Instrument gilt (<c>null</c> für das Hauptinstrument). Solange es noch keinen eigenen
    /// hat, ist es der gemeinsame.
    /// </summary>
    public TimerSoundSettings SoundFor(string? instrument) =>
        SoundPerInstrument == true ? OwnSounds.GetValueOrDefault(instrument ?? MainInstrument) ?? Sound : Sound;

    /// <summary>Ändert den Klang, der gerade gilt: den gemeinsamen oder den des Instruments.</summary>
    public TimerSettings WithSoundFor(string? instrument, TimerSoundSettings sound) => SoundPerInstrument == true
        ? this with { OwnSounds = new Dictionary<string, TimerSoundSettings>(OwnSounds) { [instrument ?? MainInstrument] = sound } }
        : this with { Sound = sound };

    /// <summary>Vergisst den eigenen Klang eines entfernten Instruments.</summary>
    public TimerSettings WithoutInstrument(string instrument) => OwnSounds.ContainsKey(instrument)
        ? this with { OwnSounds = OwnSounds.Where(own => own.Key != instrument).ToDictionary() }
        : this;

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

    /// <summary>Das Stimmgerät zeigt den klingenden Ton statt des notierten; gehört wie die Stimmung zum gewählten Instrument.</summary>
    public bool? ShowsSounding { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public double EffectiveReferenceHz => Math.Clamp(ReferenceHz ?? DefaultReferenceHz, MinReferenceHz, MaxReferenceHz);

    [JsonIgnore]
    public int EffectiveTransposeSemitones => Math.Clamp(TransposeSemitones ?? 0, -24, 24);

    [JsonIgnore]
    public bool IsDefault => ReferenceHz is null && TransposeSemitones is null && ShowsSounding is null && Unknown is not { Count: > 0 };

    public TunerSettings WithReferenceHz(double hz)
    {
        var clamped = Math.Clamp(Math.Round(hz, 1), MinReferenceHz, MaxReferenceHz);
        return this with { ReferenceHz = clamped == DefaultReferenceHz ? null : clamped };
    }

    public TunerSettings WithTransposeSemitones(int semitones) =>
        this with { TransposeSemitones = semitones == 0 ? null : semitones };

    public TunerSettings WithShowsSounding(bool value) => this with { ShowsSounding = value ? true : null };
}
