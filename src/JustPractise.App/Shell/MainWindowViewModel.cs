using JustPractise.Core.Tools;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.FileBrowser;
using JustPractise.App.Keys;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shortcuts;
using JustPractise.App.Timer;
using JustPractise.App.Exercises;
using JustPractise.App.Tuner;

namespace JustPractise.App.Shell;

/// <summary>
/// Hält die Bereiche zusammen: oben die Werkzeugkarten, links Bibliothek oder Übungen, rechts der Übungsbereich (Player oder Übung),
/// unten die Statusleiste, dazu die Einstellungen.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly ShortcutRunner _shortcuts;

    public MainWindowViewModel(
        FileBrowserViewModel browser,
        PlayerViewModel player,
        MetronomeViewModel metronome,
        TimerViewModel timer,
        TunerViewModel tuner,
        RootGeneratorViewModel rootGenerator,
        StatusBarViewModel status,
        SettingsViewModel settings,
        LibraryPane libraryPane,
        ToolArea tools,
        AboutViewModel about,
        ExercisesViewModel exercises,
        ShortcutRunner shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        _shortcuts = shortcuts;
        Exercises = exercises;
        Tools = tools;
        About = about;
        LibraryPane = libraryPane;
        Browser = browser;
        Player = player;
        Metronome = metronome;
        Timer = timer;
        Tuner = tuner;
        RootGenerator = rootGenerator;
        Status = status;
        Settings = settings;
        Browser.PropertyChanged += OnBrowserChanged;
        Browser.ReleaseSelection = Player.CloseAsync;
        Browser.RevealRequested += (_, _) => LibraryPane.Show();
        LibraryPane.PropertyChanged += (_, e) =>
        {
            // Wählt man die Übungen, pausiert der Player; zurück in der Bibliothek steht er an derselben Stelle.
            if (e.PropertyName == nameof(LibraryPane.IsExercises) && LibraryPane.IsExercises && Player.IsPlaying)
            {
                Player.PlayPause();
            }

            // Zurück in der Bibliothek schließt das Mikrofon der Übung.
            if (e.PropertyName == nameof(LibraryPane.IsExercises) && !LibraryPane.IsExercises)
            {
                Exercises.Leave();
            }

            ShowExercise();
        };
        Exercises.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ExercisesViewModel.Selected))
            {
                ShowExercise();
            }
        };
        ShowExercise();
        Settings.TimerAlarm.Sounding += length => Settings.Tones.KeepQuiet(length); // Das Mikrofon der Übung soll ihn nicht hören.
        Tuner.PropertyChanged += (_, e) =>
        {
            // Die Übungen schreiben und hören in der Stimmung des Stimmgeräts, der Player zeigt die Tonart auch darin.
            if (e.PropertyName == nameof(TunerViewModel.Transposition))
            {
                Exercises.OnTranspositionChanged();
                Player.KeyTempo.OnTunerChanged();
            }
            else if (e.PropertyName == nameof(TunerViewModel.ReferenceHz))
            {
                Player.KeyTempo.OnTunerChanged();
            }
        };
        Tools.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolArea.Opened) && Tools.HasOpened)
            {
                CloseChoices();
            }
        };
    }

    public FileBrowserViewModel Browser { get; }

    /// <summary>Die Übungen hören nur auf MIDI, solange sie zu sehen sind.</summary>
    private void ShowExercise() => Exercises.SetShown(LibraryPane.IsExercises && !HidesExercises);

    /// <summary>
    /// Die neue Oberfläche zeigt statt dieser Übungen ihre eigenen; diese sollen dann weder zuhören noch von selbst etwas
    /// spielen.
    /// </summary>
    public bool HidesExercises
    {
        get;
        set
        {
            field = value;
            ShowExercise();
        }
    }

    public PlayerViewModel Player { get; }

    public MetronomeViewModel Metronome { get; }

    /// <summary>Die Übungen, die statt des Players im Übungsbereich stehen, wenn der Reiter „Übungen“ gewählt ist.</summary>
    public ExercisesViewModel Exercises { get; }

    /// <summary>Der Übetimer im Werkzeugbereich.</summary>
    public TimerViewModel Timer { get; }

    /// <summary>Das Stimmgerät im Werkzeugbereich.</summary>
    public TunerViewModel Tuner { get; }

    /// <summary>Der Grundton-Generator im Werkzeugbereich.</summary>
    public RootGeneratorViewModel RootGenerator { get; }

    public StatusBarViewModel Status { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>Inhalt von „Über just practise“.</summary>
    public AboutViewModel About { get; }

    /// <summary>Welche Werkzeugkarten in welcher Reihenfolge über dem Übungsbereich stehen.</summary>
    public ToolArea Tools { get; }

    /// <summary>Breite, Einklappen und Reiter der linken Seite.</summary>
    public LibraryPane LibraryPane { get; }

    /// <summary>Das Fenster soll die Einstellungen öffnen.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>Das Fenster soll die Bedienungsanleitung im Browser öffnen.</summary>
    public event EventHandler? GuideRequested;

    /// <summary>Das Fenster soll „Über just practise“ öffnen.</summary>
    public event EventHandler? AboutRequested;

    [RelayCommand]
    private void OpenAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Das Fenster soll ins Vollbild wechseln oder es verlassen.</summary>
    public event EventHandler? FullScreenToggleRequested;

    /// <summary>Klappt jedes aufgeklappte Werkzeug und jede Auswahl zu; gibt zurück, ob etwas offen war.</summary>
    public bool CloseTools()
    {
        var open = Tools.HasOpened;
        Tools.Open(null);
        return CloseChoices() || open;
    }

    /// <summary>Klappt die Einstellungen der Übung und die Auswahl im Player zu.</summary>
    private bool CloseChoices() => Exercises.CloseSettings() | Player.KeyTempo.Close();

    /// <summary>Ein Tipp auf „Übungen“ in der Pfadzeile: zeigt die Liste der Übungen, auch bei eingeklappter Seite.</summary>
    [RelayCommand]
    private void OpenExerciseList()
    {
        LibraryPane.ShowExercises();
        LibraryPane.Show();
    }

    [RelayCommand]
    private void ToggleFullScreen() => FullScreenToggleRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Hält die Anzeigen aktuell; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        Player.Tick();
        Tools.Tick();
        if (!HidesExercises)
        {
            Exercises.Current.Tick(); // sonst nähme sie den neuen Übungen weg, was gespielt wurde
        }

        Status.Tick();
        Ticked?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Nach jedem <see cref="Tick"/>, für Anzeigen, die nur die neue Oberfläche hat.</summary>
    public event EventHandler? Ticked;

    [RelayCommand]
    private void OpenSettings() => OpenSettingsAt(null);

    /// <summary>Öffnet die Einstellungen gleich bei einer Gruppe, z. B. vom Übetimer aus; <c>null</c> heißt ganz oben.</summary>
    public void OpenSettingsAt(SettingsGroup? group)
    {
        Settings.StartGroup = group;
        SettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Welche Werkzeuge zu sehen sind, wenn nicht der Werkzeugbereich darüber entscheidet (neue Oberfläche).</summary>
    public Func<ToolKind, bool>? IsToolShown { get; set; }

    /// <summary>Führt ein Tastenkürzel aus, egal welcher Bereich den Fokus hat.</summary>
    public void Execute(ShortcutAction action)
    {
        switch (action)
        {
            case ShortcutAction.OpenSettings:
                OpenSettings();
                break;
            case ShortcutAction.OpenGuide:
                GuideRequested?.Invoke(this, EventArgs.Empty);
                break;
            case ShortcutAction.ToggleFullScreen:
                ToggleFullScreen();
                break;
            default:
                _shortcuts.Run(action, IsToolShown ?? Tools.IsOn);
                break;
        }
    }

    /// <summary>Eine im Browser gewählte Datei lädt der Player.</summary>
    private void OnBrowserChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FileBrowserViewModel.SelectedFile) && Browser.SelectedFile is { } file)
        {
            _ = Player.OpenAsync(file);
        }
    }
}
