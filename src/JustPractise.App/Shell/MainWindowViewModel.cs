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
using JustPractise.Core.Tools;

namespace JustPractise.App.Shell;

/// <summary>
/// Hält die Bereiche zusammen: oben die Werkzeugkarten, links Bibliothek oder Übungen, rechts der Übungsbereich (Player oder Übung),
/// unten die Statusleiste, dazu die Einstellungen. Führt außerdem die Tastenkürzel aus.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    /// <summary>Schrittweiten der Tastenkürzel.</summary>
    private const double TempoStepPercent = 5;
    private const double VolumeStepDb = 1;
    private const int BpmStep = 1;
    private const int BpmLargeStep = 10;

    public MainWindowViewModel(
        FileBrowserViewModel browser,
        PlayerViewModel player,
        MetronomeViewModel metronome,
        TimerViewModel timer,
        TunerViewModel tuner,
        KeyOfTheWeekViewModel keyOfTheWeek,
        StatusBarViewModel status,
        SettingsViewModel settings,
        LibraryPane libraryPane,
        ToolArea tools,
        AboutViewModel about,
        ExercisesViewModel exercises)
    {
        Exercises = exercises;
        Tools = tools;
        About = about;
        LibraryPane = libraryPane;
        Browser = browser;
        Player = player;
        Metronome = metronome;
        Timer = timer;
        Tuner = tuner;
        KeyOfTheWeek = keyOfTheWeek;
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
            if (e.PropertyName == nameof(ToolArea.Arrangement))
            {
                StopSwitchedOff();
            }
        };
    }

    public FileBrowserViewModel Browser { get; }

    /// <summary>Die Übungen hören nur auf MIDI, solange sie zu sehen sind.</summary>
    private void ShowExercise() => Exercises.SetShown(LibraryPane.IsExercises);

    public PlayerViewModel Player { get; }

    public MetronomeViewModel Metronome { get; }

    /// <summary>Die Übungen, die statt des Players im Übungsbereich stehen, wenn der Reiter „Übungen“ gewählt ist.</summary>
    public ExercisesViewModel Exercises { get; }

    /// <summary>Der Übetimer im Werkzeugbereich.</summary>
    public TimerViewModel Timer { get; }

    /// <summary>Das Stimmgerät im Werkzeugbereich.</summary>
    public TunerViewModel Tuner { get; }

    /// <summary>Die Tonart der Woche im Werkzeugbereich.</summary>
    public KeyOfTheWeekViewModel KeyOfTheWeek { get; }

    public StatusBarViewModel Status { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>Inhalt von „Über just practise“.</summary>
    public AboutViewModel About { get; }

    /// <summary>Welche Werkzeugkarten in welcher Reihenfolge über dem Übungsbereich stehen.</summary>
    public ToolArea Tools { get; }

    /// <summary>Breite, Einklappen und Reiter der linken Seite.</summary>
    public LibraryPane LibraryPane { get; }

    /// <summary>
    /// Das Metronom ist zum Einstellen aufgeklappt (Tempo, Taktart, Lautstärke). In der Werkzeugleiste steht sonst nur
    /// das Nötigste: Tempo, Schlaganzeige, Start/Stopp.
    /// </summary>
    [ObservableProperty]
    public partial bool IsMetronomeOpen { get; set; }

    /// <summary>Der Timer ist zum Einstellen aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool IsTimerOpen { get; set; }

    /// <summary>Das Stimmgerät ist zum Einstellen aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool IsTunerOpen { get; set; }

    /// <summary>Die Tonart der Woche ist zum Einstellen aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool IsKeyOfTheWeekOpen { get; set; }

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

    [RelayCommand]
    private void OpenMetronome()
    {
        CloseTools();
        IsMetronomeOpen = true;
    }

    [RelayCommand]
    private void CloseMetronome() => IsMetronomeOpen = false;

    [RelayCommand]
    private void OpenTimer()
    {
        CloseTools();
        IsTimerOpen = true;
    }

    [RelayCommand]
    private void CloseTimer() => IsTimerOpen = false;

    [RelayCommand]
    private void OpenTuner()
    {
        CloseTools();
        Tuner.RefreshDevices();
        IsTunerOpen = true;
    }

    [RelayCommand]
    private void CloseTuner() => IsTunerOpen = false;

    [RelayCommand]
    private void OpenKeyOfTheWeek()
    {
        CloseTools();
        IsKeyOfTheWeekOpen = true;
    }

    [RelayCommand]
    private void CloseKeyOfTheWeek() => IsKeyOfTheWeekOpen = false;

    /// <summary>Klappt jedes aufgeklappte Werkzeug und jede Auswahl zu; gibt zurück, ob etwas offen war.</summary>
    public bool CloseTools()
    {
        var open = IsMetronomeOpen || IsTimerOpen || IsTunerOpen || IsKeyOfTheWeekOpen;
        open |= Exercises.CloseSettings();
        open |= Player.KeyTempo.Close();
        IsKeyOfTheWeekOpen = false;
        IsMetronomeOpen = false;
        IsTimerOpen = false;
        IsTunerOpen = false;
        return open;
    }

    /// <summary>Klappt die Einstellungen eines Werkzeugs auf oder, wenn sie offen sind, zu.</summary>
    public void ToggleToolSettings(ToolKind tool)
    {
        var open = tool switch
        {
            ToolKind.Tuner => IsTunerOpen,
            ToolKind.Metronome => IsMetronomeOpen,
            ToolKind.KeyOfTheWeek => IsKeyOfTheWeekOpen,
            _ => IsTimerOpen,
        };
        if (open)
        {
            CloseTools();
            return;
        }

        switch (tool)
        {
            case ToolKind.Tuner:
                OpenTuner();
                break;
            case ToolKind.Metronome:
                OpenMetronome();
                break;
            case ToolKind.KeyOfTheWeek:
                OpenKeyOfTheWeek();
                break;
            default:
                OpenTimer();
                break;
        }
    }

    /// <summary>
    /// Ein ausgeschaltetes Werkzeug läuft nicht unsichtbar weiter: Metronom gestoppt, Timer pausiert, Mikrofon zu,
    /// seine Einstellungen zu. Der Stapel der Tonart der Woche bleibt, wie er liegt.
    /// </summary>
    private void StopSwitchedOff()
    {
        if (!Tools.IsMetronomeOn)
        {
            IsMetronomeOpen = false;
            if (Metronome.IsRunning)
            {
                Metronome.StartStop();
            }
        }

        if (!Tools.IsTimerOn)
        {
            IsTimerOpen = false;
            if (Timer.IsRunning)
            {
                Timer.StartPause();
            }
        }

        if (!Tools.IsKeyOfTheWeekOn)
        {
            IsKeyOfTheWeekOpen = false;
        }

        if (!Tools.IsTunerOn)
        {
            IsTunerOpen = false;
            if (Tuner.IsOn)
            {
                Tuner.Toggle();
            }
        }
    }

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
        Metronome.Tick();
        Timer.Tick();
        Tuner.Tick();
        Exercises.Tick();
        Status.Tick();
    }

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Führt ein Tastenkürzel aus, egal welcher Bereich den Fokus hat.</summary>
    public void Execute(ShortcutAction action)
    {
        // Kürzel eines ausgeschalteten Werkzeugs wirken nicht: Es soll nichts unsichtbar laufen.
        if (ToolOf(action) is { } tool && !Tools.IsOn(tool))
        {
            return;
        }

        if (action is >= ShortcutAction.ToolSettings1 and <= ShortcutAction.ToolSettings5)
        {
            if (Tools.ShownAt(action - ShortcutAction.ToolSettings1) is { } shown)
            {
                ToggleToolSettings(shown);
            }

            return;
        }

        switch (action)
        {
            case ShortcutAction.PlayPause:
                Player.PlayPause();
                break;
            case ShortcutAction.ToStart:
                Player.ToStart();
                break;
            case ShortcutAction.SeekBack:
                Player.SeekBy(-PlayerViewModel.SeekSeconds);
                break;
            case ShortcutAction.SeekForward:
                Player.SeekBy(PlayerViewModel.SeekSeconds);
                break;
            case ShortcutAction.AddMarker:
                Player.AddMarker();
                break;
            case ShortcutAction.DeleteMarker:
                Player.DeleteMarker();
                break;
            case ShortcutAction.PreviousSection:
                Player.PreviousSection();
                break;
            case ShortcutAction.NextSection:
                Player.NextSection();
                break;
            case ShortcutAction.ToggleLoop:
                Player.ToggleLoop();
                break;
            case ShortcutAction.TempoDown:
                Player.ChangeTempo(-TempoStepPercent);
                break;
            case ShortcutAction.TempoUp:
                Player.ChangeTempo(TempoStepPercent);
                break;
            case ShortcutAction.VolumeUp:
                Player.ChangeVolume(VolumeStepDb);
                break;
            case ShortcutAction.VolumeDown:
                Player.ChangeVolume(-VolumeStepDb);
                break;
            case ShortcutAction.MetronomeStartStop:
                Metronome.StartStop();
                break;
            case ShortcutAction.MetronomeFaster:
                Metronome.ChangeTempo(BpmStep);
                break;
            case ShortcutAction.MetronomeSlower:
                Metronome.ChangeTempo(-BpmStep);
                break;
            case ShortcutAction.MetronomeMuchFaster:
                Metronome.ChangeTempo(BpmLargeStep);
                break;
            case ShortcutAction.MetronomeMuchSlower:
                Metronome.ChangeTempo(-BpmLargeStep);
                break;
            case ShortcutAction.MetronomeTap:
                Metronome.Tap();
                break;
            case ShortcutAction.OpenSettings:
                OpenSettings();
                break;
            case ShortcutAction.OpenGuide:
                GuideRequested?.Invoke(this, EventArgs.Empty);
                break;
            case ShortcutAction.ToggleFullScreen:
                ToggleFullScreen();
                break;
            case ShortcutAction.TimerStartPause:
                Timer.StartPause();
                break;
            case ShortcutAction.TimerReset:
                Timer.Reset();
                break;
            case ShortcutAction.TimerLonger:
                Timer.ChangeMinutes(1);
                break;
            case ShortcutAction.TimerShorter:
                Timer.ChangeMinutes(-1);
                break;
            case ShortcutAction.TunerToggle:
                Tuner.Toggle();
                break;
            case ShortcutAction.KeyOfTheWeekDraw:
                KeyOfTheWeek.Draw();
                break;
            case ShortcutAction.ExerciseNext:
                // Nur, wenn eine Übung zu sehen ist: Es soll nichts unsichtbar weiterschalten.
                if (LibraryPane.IsExercises)
                {
                    Exercises.Next();
                }

                break;
            case ShortcutAction.ExercisePlayRoot:
                if (LibraryPane.IsExercises)
                {
                    Exercises.PlayRoot();
                }

                break;
            case ShortcutAction.ExercisePlayTarget:
                if (LibraryPane.IsExercises)
                {
                    Exercises.PlayTarget();
                }

                break;
            case ShortcutAction.ExerciseShowSolution:
                if (LibraryPane.IsExercises)
                {
                    Exercises.ShowSolution();
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private static ToolKind? ToolOf(ShortcutAction action) => action switch
    {
        ShortcutAction.MetronomeStartStop or ShortcutAction.MetronomeFaster or ShortcutAction.MetronomeSlower
            or ShortcutAction.MetronomeMuchFaster or ShortcutAction.MetronomeMuchSlower or ShortcutAction.MetronomeTap => ToolKind.Metronome,
        ShortcutAction.TimerStartPause or ShortcutAction.TimerReset or ShortcutAction.TimerLonger or ShortcutAction.TimerShorter => ToolKind.Timer,
        ShortcutAction.TunerToggle => ToolKind.Tuner,
        ShortcutAction.KeyOfTheWeekDraw => ToolKind.KeyOfTheWeek,
        _ => null,
    };

    /// <summary>Eine im Browser gewählte Datei lädt der Player.</summary>
    private void OnBrowserChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FileBrowserViewModel.SelectedFile) && Browser.SelectedFile is { } file)
        {
            _ = Player.OpenAsync(file);
        }
    }
}
