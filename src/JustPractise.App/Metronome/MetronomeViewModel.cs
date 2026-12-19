using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using JustPractise.App.Controls;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.Audio;
using JustPractise.Core.Metronome;
using JustPractise.Core.Settings;
using JustPractise.Storage;
using JustPractise.App.Shell;
using JustPractise.Core.Tools;

namespace JustPractise.App.Metronome;

/// <summary>Eine Zeile der eigenen Klänge: welche Datei für Betonung, Schlag oder Unterteilung klingt.</summary>
public sealed partial class CustomClickRow(ClickLevel level, string label) : ObservableObject
{
    public ClickLevel Level { get; } = level;

    /// <summary>„Betonung“, „Schlag“ oder „Unterteilung“.</summary>
    public string Label { get; } = label;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile), nameof(FileName))]
    public partial string? Path { get; set; }

    public bool HasFile => Path is not null;

    /// <summary>Der Name der Datei ohne Ordner, ohne Datei leer.</summary>
    public string FileName => System.IO.Path.GetFileName(Path) ?? string.Empty;

    /// <summary>Die Datei ist angegeben, ließ sich aber nicht lesen (fehlt oder ist kein Audio); es klingt der Klick.</summary>
    [ObservableProperty]
    public partial bool IsUnreadable { get; set; }
}

/// <summary>Ein Punkt der Schlaganzeige.</summary>
public sealed partial class BeatDot(int index) : ObservableObject
{
    public int Index { get; } = index;

    /// <summary>Der Schlag ist betont; antippen schaltet um.</summary>
    [ObservableProperty]
    public partial bool IsAccent { get; set; }

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }
}

/// <summary>
/// Das Metronom: Tempo (mit Voreinstellungen, Tap-Tempo und Tempotrainer), Unterteilung mit Swing, Schläge pro Takt (jeder lässt sich betonen), Lautstärke, Start/Stopp und
/// Schlaganzeige. Die letzte Einstellung
/// steht in den App-Einstellungen und ist beim nächsten Start wieder da; ob es lief, wird nicht gemerkt.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread. Den Schlag holt <see cref="Tick"/>, das die Oberfläche regelmäßig aufruft.</remarks>
public sealed partial class MetronomeViewModel : ObservableObject, ITool
{
    public const int MinBpm = MetronomeSetup.MinBpm;
    public const int MaxBpm = MetronomeSetup.MaxBpm;
    public const double MinVolumeDb = ClickLevels.MinDb;
    public const double MaxVolumeDb = ClickLevels.MaxDb;

    /// <summary>Schläge pro Takt; jeder Schlag ist ein Klick.</summary>
    public const int MinBeats = 1;
    public const int MaxBeats = 16;

    /// <summary>Tempo-Voreinstellungen: von 40 in Zwanzigern bis 200.</summary>
    private static readonly int[] PresetBpms = [40, 60, 80, 100, 120, 140, 160, 180, 200];

    /// <summary>Swing zur schnellen Auswahl: leicht, sanft (Standard), triolisch, punktiert.</summary>
    private static readonly int[] PresetSwings = [55, 60, 67, 75];

    /// <summary>Ausfallende Schläge zur schnellen Auswahl: ab und zu bis fast alle.</summary>
    private static readonly int[] PresetSkips = [10, 20, 35, 50, 75];

    /// <summary>Schritt von − und + bei den ausfallenden Schlägen, in Prozent.</summary>
    private const int SkipStep = 5;

    /// <summary>Schläge pro Takt zur schnellen Auswahl; alle anderen über − und +.</summary>
    private static readonly int[] PresetBeats = [2, 3, 4, 6, 8, 16];

    private readonly IMetronome _metronome;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly TimeProvider _time;
    private readonly Translator _translator;
    private readonly IClickFilePicker _picker;
    private readonly TapTempo _tapTempo = new();
    private readonly TempoTrainer _trainer = new();

    private readonly InstrumentScope _scope;

    /// <summary>Erst nach dem Laden stellen Änderungen das Metronom ein und werden gespeichert.</summary>
    private bool _ready;

    public MetronomeViewModel(IMetronome metronome, DataFileKeeper<AppSettings> settings, TimeProvider time, Translator translator, IClickFilePicker picker, InstrumentScope scope)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(scope);
        _metronome = metronome;
        _settings = settings;
        _time = time;
        _translator = translator;
        _picker = picker;
        _scope = scope;
        translator.PropertyChanged += OnTranslatorChanged; // lebt so lange wie die App

        TempoPresets = [.. PresetBpms.Select(bpm => new NumberChoice(bpm))];
        BeatChoices = [.. PresetBeats.Select(beats => new NumberChoice(beats))];
        CustomRows =
        [
            new CustomClickRow(ClickLevel.Accent, translator.Get("metronome.accentLevel")),
            new CustomClickRow(ClickLevel.Beat, translator.Get("metronome.beatLevel")),
            new CustomClickRow(ClickLevel.Subdivision, translator.Get("metronome.subdivisionLevel")),
        ];
        Beats = [];
        Load();
        scope.PropertyChanged += (_, _) =>
        {
            // Ein anderes Instrument hat sein eigenes Metronom; mitten im Takt das Tempo zu wechseln, hilft niemandem.
            if (_metronome.IsRunning)
            {
                StartStop();
            }

            Load();
        };
    }

    /// <summary>Stellt ein, was für das gewählte Instrument gespeichert ist.</summary>
    private void Load()
    {
        _ready = false; // Beim Laden soll nichts geschrieben werden.
        var saved = _settings.Value.MetronomeFor(_scope.Instrument);
        var previousSound = Sound;
        Bpm = saved.Current.EffectiveBpm;
        Meter = Normalize(saved.Current.EffectiveMeter);
        Subdivisions = saved.Current.EffectiveSubdivisions;
        Accents = saved.Current.EffectiveAccents;
        ShowAdvanced = saved.ShowAdvanced == true;
        Sound = saved.EffectiveSound;
        foreach (var row in CustomRows)
        {
            row.Path = saved.CustomFiles.For(row.Level);
            row.IsUnreadable = false;
        }

        IsTrainerOn = saved.Current.EffectiveTrainer;
        TrainerBars = saved.Current.EffectiveTrainerBars;
        TrainerStepBpm = saved.Current.EffectiveTrainerStepBpm;
        IsSwinging = saved.Current.EffectiveSwing;
        SwingPercent = saved.Current.EffectiveSwingPercent;
        IsSkipping = saved.Current.EffectiveSkip;
        SkipPercent = saved.Current.EffectiveSkipPercent;
        MarkChoices();
        // Die Reihenfolge Unterteilung ≤ Schlag ≤ Betonung gilt auch für von Hand geänderte Einstellungen.
        VolumeDb = saved.EffectiveVolume(ClickLevel.Beat);
        AccentVolumeDb = Math.Max(saved.EffectiveVolume(ClickLevel.Accent), VolumeDb);
        SubdivisionVolumeDb = Math.Min(saved.EffectiveVolume(ClickLevel.Subdivision), VolumeDb);
        Beats = CreateBeats(Meter);
        MarkAccent();
        _metronome.SetTempo(Bpm);
        _metronome.SetMeter(Meter);
        _metronome.SetSubdivisions(Subdivisions);
        _metronome.SetAccents(Accents);
        if (Sound == ClickSet.Custom)
        {
            SoundReady = ApplyCustomSoundAsync(preview: false);
        }
        else if (Sound != previousSound)
        {
            _metronome.SetSound(Sound); // ab Werk klingt schon der Klick
        }

        _metronome.SetSwing(EffectiveSwing);
        _metronome.SetSkipChance(EffectiveSkipChance);
        _metronome.SetVolume(ClickLevel.Beat, VolumeDb);
        _metronome.SetVolume(ClickLevel.Accent, AccentVolumeDb);
        _metronome.SetVolume(ClickLevel.Subdivision, SubdivisionVolumeDb);
        _ready = true;
    }

    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    /// <summary>Tempo in Schlägen pro Minute, 30 bis 250.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BpmInput), nameof(TempoName), nameof(TempoNameChoices), nameof(TempoCaption))]
    public partial int Bpm { get; set; }

    /// <summary>Die italienische Tempobezeichnung zum Tempo, z. B. „Allegro“.</summary>
    public string TempoName => Core.Metronome.TempoName.For(Bpm);

    /// <summary>Alle Bezeichnungen zur schnellen Auswahl; sie stellen ihr mittleres Tempo ein.</summary>
    public IReadOnlyList<TempoNameChoice> TempoNameChoices =>
        [.. Core.Metronome.TempoName.All.Select((name, index) => new TempoNameChoice(name, Core.Metronome.TempoName.MiddleBpm(index), name == TempoName))];

    /// <summary>Die Bezeichnung für die Werkzeugleiste: wie in Noten mit dem Zusatz „Swing“, solange er wirkt.</summary>
    public string TempoCaption => IsSwingActive ? $"{TempoName} · {_translator.Get("metronome.swing")}" : TempoName;

    /// <summary>Swing ist an und hörbar, also bei Achteln oder Sechzehnteln.</summary>
    public bool IsSwingActive => IsSwinging && CanSwing;

    /// <summary>Das Tempo für das Eingabefeld, das mit <see cref="decimal"/> arbeitet; leer bleibt das alte Tempo.</summary>
    public decimal? BpmInput
    {
        get => Bpm;
        set
        {
            if (value is { } bpm)
            {
                Bpm = (int)Math.Round(bpm);
            }
            else
            {
                OnPropertyChanged(); // Feld wieder füllen
            }
        }
    }

    /// <summary>
    /// Die Taktart; eingestellt werden nur die Schläge pro Takt (1 bis 16). Der Nenner bleibt 4 und spielt keine Rolle,
    /// ein Schlag ist ein Klick.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAccents))]
    public partial Meter Meter { get; private set; }

    public const int MaxSubdivisions = BeatClock.MaxSubdivisions;

    public const double MinSwingPercent = MetronomeSetup.MinSwingPercent;
    public const double MaxSwingPercent = MetronomeSetup.MaxSwingPercent;

    /// <summary>Die erweiterten Einstellungen (Swing, Tempotrainer, Klang) sind aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool ShowAdvanced { get; private set; }

    public const int SoundCount = 8;

    /// <summary>Das Klangset.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SoundValue), nameof(SoundName), nameof(IsCustomSound))]
    public partial ClickSet Sound { get; private set; }

    /// <summary>Eigene Klänge sind gewählt; dann stehen die drei Dateien darunter.</summary>
    public bool IsCustomSound => Sound == ClickSet.Custom;

    /// <summary>Die eigenen Klänge für Betonung, Schlag und Unterteilung.</summary>
    public IReadOnlyList<CustomClickRow> CustomRows { get; }

    /// <summary>Fertig, sobald das zuletzt gewählte Klangset im Metronom ist (eigene Dateien laden im Hintergrund).</summary>
    public Task SoundReady { get; private set; } = Task.CompletedTask;

    /// <summary>Das Klangset für den Regler, 1 bis 8; 8 sind die eigenen Klänge.</summary>
    public double SoundValue
    {
        get => (int)Sound + 1;
        set => Sound = (ClickSet)Math.Clamp((int)Math.Round(value) - 1, 0, SoundCount - 1);
    }

    /// <summary>Der Name des Klangsets neben dem Regler, z. B. „Holzblock“.</summary>
    public string SoundName => _translator.Get($"metronome.sound{Sound}");

    /// <summary>Der Tempotrainer erhöht das Tempo, während das Metronom läuft, alle <see cref="TrainerBars"/> Takte.</summary>
    [ObservableProperty]
    public partial bool IsTrainerOn { get; set; }

    /// <summary>Nach so vielen Takten steigt das Tempo, 1 bis 32; ab Werk 4.</summary>
    [ObservableProperty]
    public partial int TrainerBars { get; private set; } = TempoTrainer.DefaultBars;

    /// <summary>Um so viele BPM steigt das Tempo, 1 bis 20; ab Werk 4.</summary>
    [ObservableProperty]
    public partial int TrainerStepBpm { get; private set; } = TempoTrainer.DefaultStepBpm;

    /// <summary>Swing ist an; er wirkt nur bei Achteln und Sechzehnteln.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSwingActive), nameof(TempoCaption))]
    public partial bool IsSwinging { get; set; }

    /// <summary>Wie stark der Swing ist, 50 % (gerade) bis 75 % (punktiert); ab Werk 60 %.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SwingText), nameof(SwingChoices))]
    public partial double SwingPercent { get; set; } = MetronomeSetup.DefaultSwingPercent;

    /// <summary>Swing gibt es nur bei Achteln und Sechzehnteln; sonst ist seine Einstellung ausgeblendet.</summary>
    public bool CanSwing => Subdivisions is 2 or 4;

    /// <summary>Der eingestellte Swing, auch wenn er gerade aus ist, z. B. „60 %“.</summary>
    public string SwingText => PercentText((int)SwingPercent);

    /// <summary>Swing zur schnellen Auswahl.</summary>
    public IReadOnlyList<SwingChoice> SwingChoices =>
        [.. PresetSwings.Select(percent => new SwingChoice(percent, PercentText(percent), percent == (int)SwingPercent))];

    private static string PercentText(int percent) => $"{percent} %";

    /// <summary>Was beim Metronom ankommt: der Anteil des Offbeats, 0,5 ohne Swing.</summary>
    private double EffectiveSwing => IsSwinging ? SwingPercent / 100 : BeatClock.StraightSwing;

    /// <summary>Schläge fallen zufällig aus, samt Unterteilung; so hält man den Takt selbst.</summary>
    [ObservableProperty]
    public partial bool IsSkipping { get; set; }

    /// <summary>Wie viele Schläge im Schnitt ausfallen, 5 % bis 90 %; ab Werk 20 %.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SkipText), nameof(SkipChoices))]
    public partial int SkipPercent { get; private set; } = MetronomeSetup.DefaultSkipPercent;

    public string SkipText => PercentText(SkipPercent);

    /// <summary>Ausfallende Schläge zur schnellen Auswahl.</summary>
    public IReadOnlyList<SkipChoice> SkipChoices =>
        [.. PresetSkips.Select(percent => new SkipChoice(percent, PercentText(percent), percent == SkipPercent))];

    private double EffectiveSkipChance => IsSkipping ? SkipPercent / 100.0 : 0;

    /// <summary>Die betonten Schläge; ab Werk nur die Eins. Was über den Takt hinausgeht, bleibt für längere Takte gemerkt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccentFirst), nameof(HasAccents))]
    public partial BeatAccents Accents { get; private set; } = BeatAccents.First;

    /// <summary>Die Eins betonen, für den Schalter in den Einstellungen.</summary>
    public bool AccentFirst
    {
        get => Accents.Contains(0);
        set => Accents = Accents.With(0, value);
    }

    /// <summary>Im Takt ist ein Schlag betont; sonst ist der Lautstärkeknopf der Betonung blass.</summary>
    public bool HasAccents => Accents.AnyWithin(Meter.Beats);

    /// <summary>Klicks pro Schlag: 1 ohne Unterteilung, 2 Achtel, 3 Triolen, 4 Sechzehntel, 5 Quintolen, 6 Sextolen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SubdivisionValue), nameof(SubdivisionName), nameof(SubdivisionChoices), nameof(CanSwing), nameof(HasSubdivisions), nameof(IsSwingActive), nameof(TempoCaption))]
    public partial int Subdivisions { get; private set; }

    /// <summary>Die Unterteilung für den Regler, der mit <see cref="double"/> arbeitet.</summary>
    public double SubdivisionValue
    {
        get => Subdivisions;
        set => Subdivisions = Math.Clamp((int)Math.Round(value), 1, MaxSubdivisions);
    }

    [RelayCommand]
    private void MoreSubdivisions() => SubdivisionValue++;

    [RelayCommand]
    private void FewerSubdivisions() => SubdivisionValue--;

    /// <summary>Der Name der Unterteilung neben dem Regler, z. B. „Triolen“.</summary>
    public string SubdivisionName => NameOf(Subdivisions);

    /// <summary>Alle Unterteilungen zur schnellen Auswahl.</summary>
    public IReadOnlyList<SubdivisionChoice> SubdivisionChoices =>
        [.. Enumerable.Range(1, MaxSubdivisions).Select(value => new SubdivisionChoice(value, NameOf(value), value == Subdivisions))];

    private string NameOf(int subdivisions) => _translator.Get($"metronome.subdivision{subdivisions}");

    /// <summary>Tempo-Voreinstellungen (40 bis 200 BPM in Zwanzigern).</summary>
    public IReadOnlyList<NumberChoice> TempoPresets { get; }

    /// <summary>Schläge pro Takt zur schnellen Auswahl (2, 3, 4, 6, 8, 16).</summary>
    public IReadOnlyList<NumberChoice> BeatChoices { get; }

    /// <summary>Lautstärke der Schläge und damit des Metronoms in dB, unabhängig vom Player.</summary>
    [ObservableProperty]
    public partial double VolumeDb { get; set; }

    /// <summary>Lautstärke der betonten Schläge in dB, auf derselben Skala, nie leiser als die Schläge.</summary>
    [ObservableProperty]
    public partial double AccentVolumeDb { get; set; }

    /// <summary>Lautstärke der Unterteilung in dB, auf derselben Skala, nie lauter als die Schläge.</summary>
    [ObservableProperty]
    public partial double SubdivisionVolumeDb { get; set; }

    /// <summary>Die Unterteilung ist zu hören; sonst ist ihr Knopf blass.</summary>
    public bool HasSubdivisions => Subdivisions > 1;

    [ObservableProperty]
    public partial IReadOnlyList<BeatDot> Beats { get; private set; }

    /// <summary>Holt den aktuellen Schlag vom Audio-Thread; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        IsRunning = _metronome.IsRunning;
        if (IsRunning && IsTrainerOn && _metronome.LastBeat is { } last &&
            _trainer.Observe(last.Frame, last.IndexInBar, Bpm, TrainerBars, TrainerStepBpm) is { } faster)
        {
            Bpm = faster;
        }

        // Ein ausgefallener Schlag leuchtet auch nicht auf; sonst läse man den Takt ab, statt ihn zu halten.
        var current = IsRunning && _metronome.LastBeat is { Skipped: false } shown ? shown.IndexInBar : (int?)null;
        foreach (var beat in Beats)
        {
            beat.IsCurrent = beat.Index == current;
        }
    }

    /// <summary>Ändert das Tempo um <paramref name="bpm"/>, innerhalb von 30 bis 250 BPM.</summary>
    public void ChangeTempo(int bpm) => Bpm = Math.Clamp(Bpm + bpm, MinBpm, MaxBpm);

    [RelayCommand]
    private void Slower() => ChangeTempo(-1);

    [RelayCommand]
    private void Faster() => ChangeTempo(1);

    [RelayCommand]
    public void StartStop()
    {
        _trainer.Restart();
        _metronome.SetRunning(!_metronome.IsRunning);
        Tick();
    }

    /// <summary>Tap-Tempo: Ab dem zweiten Tipp gilt das Tempo aus den letzten Tipps, auch während das Metronom läuft.</summary>
    [RelayCommand]
    public void Tap()
    {
        var now = TimeSpan.FromSeconds((double)_time.GetTimestamp() / _time.TimestampFrequency);
        if (_tapTempo.Tap(now) is { } bpm)
        {
            Bpm = bpm;
        }
    }

    [RelayCommand]
    private void MoreBeats() => SetMeter(Meter with { Beats = Math.Min(Meter.Beats + 1, MaxBeats) });

    [RelayCommand]
    private void FewerBeats() => SetMeter(Meter with { Beats = Math.Max(Meter.Beats - 1, MinBeats) });

    [RelayCommand]
    private void UseTempoPreset(NumberChoice choice) => Bpm = choice.Value;

    [RelayCommand]
    private void UseTempoName(TempoNameChoice choice) => Bpm = choice.Bpm;

    [RelayCommand]
    private void FasterName() => StepName(1);

    [RelayCommand]
    private void SlowerName() => StepName(-1);

    /// <summary>Zur nächsten Bezeichnung; an den Enden bleibt das Tempo, wie es ist.</summary>
    private void StepName(int step)
    {
        var index = Core.Metronome.TempoName.IndexOf(Bpm) + step;
        if (index >= 0 && index < Core.Metronome.TempoName.All.Count)
        {
            Bpm = Core.Metronome.TempoName.MiddleBpm(index);
        }
    }

    [RelayCommand]
    private void UseBeats(NumberChoice choice) => SetMeter(Meter with { Beats = choice.Value });

    [RelayCommand]
    private void UseSubdivision(SubdivisionChoice choice) => Subdivisions = choice.Value;

    /// <summary>Nur die Schläge zählen; eine gespeicherte Taktart wie 7/8 wird zu 7 Schlägen (7/4), höchstens 16.</summary>
    private static Meter Normalize(Meter meter) => new(Math.Clamp(meter.Beats, MinBeats, MaxBeats), 4);

    private void MarkChoices()
    {
        foreach (var choice in TempoPresets)
        {
            choice.IsSelected = choice.Value == Bpm;
        }

        foreach (var choice in BeatChoices)
        {
            choice.IsSelected = choice.Value == Meter.Beats;
        }
    }

    [RelayCommand]
    private void ResetVolume()
    {
        // Erst die Schläge, damit die Reihenfolge auf dem Weg zum Standard nie verletzt wird.
        VolumeDb = ClickLevels.DefaultDb(ClickLevel.Beat);
        AccentVolumeDb = ClickLevels.DefaultDb(ClickLevel.Accent);
        SubdivisionVolumeDb = ClickLevels.DefaultDb(ClickLevel.Subdivision);
    }

    private void SetMeter(Meter meter)
    {
        if (meter == Meter)
        {
            return;
        }

        Meter = meter;
        MarkChoices();
        Beats = CreateBeats(meter);
        MarkAccent();
        _metronome.SetMeter(meter);
        Save(settings => settings with { Current = settings.Current.WithMeter(meter) });
        Tick();
    }

    partial void OnBpmChanged(int value)
    {
        // Werte außerhalb des Bereichs (z. B. aus dem Eingabefeld) werden begrenzt.
        var clamped = Math.Clamp(value, MinBpm, MaxBpm);
        if (clamped != value)
        {
            Bpm = clamped;
            return;
        }

        if (!_ready)
        {
            return;
        }

        MarkChoices();
        _metronome.SetTempo(value);
        Save(settings => settings with { Current = settings.Current.WithBpm(value) });
    }

    [RelayCommand]
    private void MoreTrainerBars() => TrainerBars = Math.Min(TrainerBars + 1, TempoTrainer.MaxBars);

    [RelayCommand]
    private void FewerTrainerBars() => TrainerBars = Math.Max(TrainerBars - 1, 1);

    [RelayCommand]
    private void LargerTrainerStep() => TrainerStepBpm = Math.Min(TrainerStepBpm + 1, TempoTrainer.MaxStepBpm);

    [RelayCommand]
    private void SmallerTrainerStep() => TrainerStepBpm = Math.Max(TrainerStepBpm - 1, 1);

    [RelayCommand]
    private void ToggleAdvanced()
    {
        ShowAdvanced = !ShowAdvanced;
        Save(settings => settings with { ShowAdvanced = ShowAdvanced ? true : null });
    }

    partial void OnSoundChanged(ClickSet value)
    {
        if (!_ready)
        {
            return;
        }

        Save(settings => settings.WithSound(value));
        if (value == ClickSet.Custom)
        {
            SoundReady = ApplyCustomSoundAsync(preview: true);
            return;
        }

        _metronome.SetSound(value);
        _metronome.Preview(); // zum Anhören, nur wenn das Metronom steht
    }

    /// <summary>Wählt im Dialog des Systems eine Audiodatei für diese Zeile.</summary>
    [RelayCommand]
    private async Task ChooseCustomFileAsync(CustomClickRow row)
    {
        if (await _picker.PickAsync() is not { } path)
        {
            return;
        }

        row.Path = path;
        await SaveAndApplyCustomFilesAsync();
    }

    /// <summary>Nimmt die Datei dieser Zeile heraus; dort klingt wieder der Klick.</summary>
    [RelayCommand]
    private async Task ClearCustomFileAsync(CustomClickRow row)
    {
        row.Path = null;
        await SaveAndApplyCustomFilesAsync();
    }

    private CustomClickFiles CurrentCustomFiles() =>
        CustomRows.Aggregate(CustomClickFiles.None, (files, row) => files.With(row.Level, row.Path));

    private async Task SaveAndApplyCustomFilesAsync()
    {
        var files = CurrentCustomFiles();
        Save(settings => settings.WithCustomFiles(files));
        SoundReady = ApplyCustomSoundAsync(preview: true);
        await SoundReady;
    }

    /// <summary>Lädt die eigenen Dateien ins Metronom und markiert, welche sich nicht lesen ließen.</summary>
    private async Task ApplyCustomSoundAsync(bool preview)
    {
        var failed = await _metronome.SetCustomSoundAsync(CurrentCustomFiles());
        foreach (var row in CustomRows)
        {
            row.IsUnreadable = failed.Contains(row.Level);
        }

        if (preview)
        {
            _metronome.Preview();
        }
    }

    partial void OnIsTrainerOnChanged(bool value)
    {
        _trainer.Restart(); // eingeschaltet zählt er ab jetzt
        if (_ready)
        {
            Save(settings => settings with { Current = settings.Current.WithTrainer(value) });
        }
    }

    partial void OnTrainerBarsChanged(int value)
    {
        if (_ready)
        {
            Save(settings => settings with { Current = settings.Current.WithTrainerBars(value) });
        }
    }

    partial void OnTrainerStepBpmChanged(int value)
    {
        if (_ready)
        {
            Save(settings => settings with { Current = settings.Current.WithTrainerStepBpm(value) });
        }
    }

    [RelayCommand]
    private void MoreSwing() => SwingPercent++;

    [RelayCommand]
    private void LessSwing() => SwingPercent--;

    [RelayCommand]
    private void UseSwing(SwingChoice choice) => SwingPercent = choice.Percent;

    [RelayCommand]
    private void ResetSwing() => SwingPercent = MetronomeSetup.DefaultSwingPercent;

    [RelayCommand]
    private void SkipMore() => SetSkipPercent(SkipPercent + SkipStep);

    [RelayCommand]
    private void SkipLess() => SetSkipPercent(SkipPercent - SkipStep);

    [RelayCommand]
    private void UseSkip(SkipChoice choice) => SetSkipPercent(choice.Percent);

    private void SetSkipPercent(int percent) =>
        SkipPercent = Math.Clamp(percent, MetronomeSetup.MinSkipPercent, MetronomeSetup.MaxSkipPercent);

    partial void OnIsSkippingChanged(bool value)
    {
        if (_ready)
        {
            _metronome.SetSkipChance(EffectiveSkipChance);
            Save(settings => settings with { Current = settings.Current.WithSkip(value) });
        }
    }

    partial void OnSkipPercentChanged(int value)
    {
        if (_ready)
        {
            _metronome.SetSkipChance(EffectiveSkipChance);
            Save(settings => settings with { Current = settings.Current.WithSkipPercent(value) });
        }
    }

    partial void OnIsSwingingChanged(bool value)
    {
        if (_ready)
        {
            _metronome.SetSwing(EffectiveSwing);
            Save(settings => settings with { Current = settings.Current.WithSwing(value) });
        }
    }

    partial void OnSwingPercentChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), MinSwingPercent, MaxSwingPercent);
        if (clamped != value)
        {
            SwingPercent = clamped;
            return;
        }

        if (_ready)
        {
            _metronome.SetSwing(EffectiveSwing);
            Save(settings => settings with { Current = settings.Current.WithSwingPercent((int)value) });
        }
    }

    /// <summary>Betont diesen Schlag oder nimmt die Betonung weg, auch während das Metronom läuft.</summary>
    [RelayCommand]
    private void ToggleAccent(BeatDot beat) => Accents = Accents.With(beat.Index, !beat.IsAccent);

    partial void OnAccentsChanged(BeatAccents value)
    {
        MarkAccent();
        if (!_ready)
        {
            return;
        }

        _metronome.SetAccents(value);
        Save(settings => settings with { Current = settings.Current.WithAccents(value) });
    }

    private void MarkAccent()
    {
        foreach (var beat in Beats ?? [])
        {
            beat.IsAccent = Accents.Contains(beat.Index);
        }
    }

    partial void OnSubdivisionsChanged(int value)
    {
        if (!_ready)
        {
            return;
        }

        _metronome.SetSubdivisions(value);
        Save(settings => settings with { Current = settings.Current.WithSubdivisions(value) });
    }

    partial void OnVolumeDbChanged(double value) => ApplyVolume(ClickLevel.Beat, value);

    partial void OnAccentVolumeDbChanged(double value) => ApplyVolume(ClickLevel.Accent, value);

    partial void OnSubdivisionVolumeDbChanged(double value) => ApplyVolume(ClickLevel.Subdivision, value);

    private void ApplyVolume(ClickLevel level, double value)
    {
        if (!_ready)
        {
            return;
        }

        _metronome.SetVolume(level, value);
        Save(settings => settings.WithVolume(level, value));
    }

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            OnPropertyChanged(nameof(SubdivisionName));
            OnPropertyChanged(nameof(SubdivisionChoices));
            OnPropertyChanged(nameof(SoundName));
            OnPropertyChanged(nameof(TempoCaption));
        }
    }

    private void Save(Func<MetronomeSettings, MetronomeSettings> change) =>
        _settings.Update(settings => settings.WithMetronome(_scope.Instrument, change(settings.MetronomeFor(_scope.Instrument))));

    private static BeatDot[] CreateBeats(Meter meter) => [.. Enumerable.Range(0, meter.Beats).Select(index => new BeatDot(index))];

    ToolKind ITool.Kind => ToolKind.Metronome;

    void ITool.Trigger() => StartStop();

    void ITool.SwitchOff()
    {
        if (IsRunning)
        {
            StartStop();
        }
    }
}
