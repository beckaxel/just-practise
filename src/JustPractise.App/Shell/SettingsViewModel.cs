using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.FileBrowser;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.App.Practice;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.App.Updates;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Eine Sprache zur Auswahl; <see cref="Code"/> <c>null</c> heißt „wie das System“.</summary>
public sealed record LanguageChoice(string? Code, string Name)
{
    public bool IsSystem => Code is null;
}

/// <summary>Das Einstellungsfenster: alle Einstellungen der App, nach Zugehörigkeit gruppiert (<see cref="SettingsGroup"/>).</summary>
/// <remarks>
/// Außer der Sprache gehört jede Einstellung dem Werkzeug, das sie benutzt; dieses Fenster zeigt sie nur an und reicht
/// Änderungen weiter. Alles gilt sofort.
/// </remarks>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly Translator _translator;
    private readonly DataFileKeeper<AppSettings> _settings;

    public SettingsViewModel(
        Translator translator,
        DataFileKeeper<AppSettings> settings,
        FileBrowserViewModel browser,
        UpdatesViewModel updates,
        DeveloperMode developer,
        ThemeChoice theme,
        DisplaySize displaySize,
        TimerAlarmViewModel timerAlarm,
        MetronomeViewModel metronome,
        TunerViewModel tuner,
        ExerciseSound tones,
        RootGeneratorViewModel rootGenerator,
        ToolStrips strips,
        ClefChoice clefs,
        AnswerTimeChoice answerTime)
    {
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(settings);
        _translator = translator;
        _settings = settings;
        Browser = browser;
        Updates = updates;
        Developer = developer;
        Theme = theme;
        DisplaySize = displaySize;
        TimerAlarm = timerAlarm;
        Metronome = metronome;
        Tuner = tuner;
        Tones = tones;
        RootGenerator = rootGenerator;
        Strips = strips;
        Clefs = clefs;
        AnswerTime = answerTime;
        Languages = [new LanguageChoice(null, ""), .. translator.Languages.Select(option => new LanguageChoice(option.Code, option.Name))];
        var saved = settings.Value.Language.Ui;
        Language = Languages.FirstOrDefault(choice => choice.Code == saved) ?? Languages[0];
    }

    public IReadOnlyList<LanguageChoice> Languages { get; }

    /// <summary>Die gewählte Sprache. Ein Wechsel gilt sofort, ohne Neustart.</summary>
    [ObservableProperty]
    public partial LanguageChoice Language { get; set; }

    /// <summary>Der Browser mit den Musikordnern und den Befehlen zum Hinzufügen und Entfernen.</summary>
    public FileBrowserViewModel Browser { get; }

    public UpdatesViewModel Updates { get; }

    /// <summary>Der Entwickler-Modus zum Ein- und Ausschalten.</summary>
    public DeveloperMode Developer { get; }

    /// <summary>Hell, dunkel oder wie das System.</summary>
    public ThemeChoice Theme { get; }

    /// <summary>Wie groß die App alles zeigt; nur in der neuen Oberfläche.</summary>
    public DisplaySize DisplaySize { get; }

    /// <summary>Der Klang des Übetimers.</summary>
    public TimerAlarmViewModel TimerAlarm { get; }

    public MetronomeViewModel Metronome { get; }

    public TunerViewModel Tuner { get; }

    /// <summary>Die Töne zum Anhören in den Übungen.</summary>
    public ExerciseSound Tones { get; }

    public RootGeneratorViewModel RootGenerator { get; }

    /// <summary>Wie lange in den Übungen die Antwort stehen bleibt.</summary>
    public AnswerTimeChoice AnswerTime { get; }

    /// <summary>Der Schlüssel, in dem man Noten einträgt.</summary>
    public ClefChoice Clefs { get; }

    /// <summary>Bei dieser Gruppe öffnet sich das Fenster; <c>null</c> heißt ganz oben.</summary>
    public SettingsGroup? StartGroup { get; set; }

    /// <summary>Die Werkzeuge der neuen Oberfläche: ob und wo sie zu sehen sind.</summary>
    public ToolStrips Strips { get; }

    /// <summary>Die neue Oberfläche kennt eigene Instrumente, die Lage der Werkzeuge und die Anzeigegröße; in der alten fehlt das.</summary>
    public bool IsNewInterface { get; set; }

    /// <summary>Das Fenster „Instrumente“ soll sich über dem Einstellungsfenster öffnen.</summary>
    public event EventHandler? InstrumentsRequested;

    [RelayCommand]
    private void OpenInstruments() => InstrumentsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Vor dem Öffnen: Geräte neu auflisten, es könnte eines angesteckt worden sein.</summary>
    public void Prepare()
    {
        Tuner.RefreshDevices();
        Tones.ShowOutputs();
    }

    /// <summary>Spielt einen Ton, damit man hört, ob das gewählte Gerät klingt.</summary>
    [RelayCommand]
    private void TryTone() => Tones.Play(0, 0);

    /// <summary>Fordert das Schließen des Fensters an.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>„Über just practise“ soll sich über dem Einstellungsfenster öffnen.</summary>
    public event EventHandler? AboutRequested;

    [RelayCommand]
    private void OpenAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    partial void OnLanguageChanged(LanguageChoice value)
    {
        if (value is null)
        {
            return; // Die Auswahlliste setzt kurz null, wenn sie neu aufgebaut wird.
        }

        _translator.SetLanguage(value.Code);
        _settings.Update(settings => settings with { Language = settings.Language with { Ui = value.Code } });
    }
}
