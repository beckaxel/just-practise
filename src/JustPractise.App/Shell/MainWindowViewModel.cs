using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.FileBrowser;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shortcuts;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.App.Workspace;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Shell;

/// <summary>
/// Hält die Bereiche zusammen: oben die Pfadzeile, links die Bibliothek, rechts der Arbeitsbereich mit den Werkzeugen
/// (Player, Metronom, Stimmgerät, Übetimer), unten die Statusleiste, dazu die Einstellungen. Führt außerdem die
/// Tastenkürzel aus.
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
        StatusBarViewModel status,
        SettingsViewModel settings,
        Sidebar sidebar,
        WorkspaceViewModel workspace,
        AboutViewModel about)
    {
        About = about;
        Sidebar = sidebar;
        Browser = browser;
        Player = player;
        Metronome = metronome;
        Timer = timer;
        Tuner = tuner;
        Status = status;
        Settings = settings;
        Workspace = workspace;
        Browser.PropertyChanged += OnBrowserChanged;
        Browser.ReleaseSelection = Player.CloseAsync;
        Browser.RevealRequested += (_, _) => Sidebar.ShowLibrary();
    }

    public FileBrowserViewModel Browser { get; }

    public PlayerViewModel Player { get; }

    public MetronomeViewModel Metronome { get; }

    public TimerViewModel Timer { get; }

    public TunerViewModel Tuner { get; }

    /// <summary>Der Arbeitsbereich mit den Werkzeugen als Kacheln.</summary>
    public WorkspaceViewModel Workspace { get; }

    public StatusBarViewModel Status { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>Inhalt von „Über just practise“.</summary>
    public AboutViewModel About { get; }

    /// <summary>Breite und Einklappen der Bibliothek.</summary>
    public Sidebar Sidebar { get; }

    /// <summary>Das Fenster soll die Einstellungen öffnen.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>Das Fenster soll „Über just practise“ öffnen.</summary>
    public event EventHandler? AboutRequested;

    [RelayCommand]
    private void OpenAbout() => AboutRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Das Fenster soll ins Vollbild wechseln oder es verlassen.</summary>
    public event EventHandler? FullScreenToggleRequested;

    /// <summary>Zeigt in jeder Kachel wieder die Anzeige statt der Einstellungen; gibt zurück, ob welche offen waren.</summary>
    public bool CloseTools() => Workspace.CloseSettings();

    [RelayCommand]
    private void ToggleFullScreen() => FullScreenToggleRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Hält die Anzeigen aktuell; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        Player.Tick();
        Metronome.Tick();
        Timer.Tick();
        Tuner.Tick();
        Status.Tick();
    }

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Führt ein Tastenkürzel aus, egal welcher Bereich den Fokus hat. Die Kürzel eines ausgeschalteten Werkzeugs
    /// wirken nicht, außer 1 bis 4, die es zeigen.
    /// </summary>
    public void Execute(ShortcutAction action)
    {
        if (ToolOf(action) is { } tool && !Workspace.IsOn(tool))
        {
            return;
        }

        switch (action)
        {
            case ShortcutAction.ShowPlayer:
                Workspace.Show(ToolKind.Player);
                break;
            case ShortcutAction.ShowTimer:
                Workspace.Show(ToolKind.Timer);
                break;
            case ShortcutAction.ShowMetronome:
                Workspace.Show(ToolKind.Metronome);
                break;
            case ShortcutAction.ShowTuner:
                Workspace.Show(ToolKind.Tuner);
                break;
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
            case ShortcutAction.TimerSettings:
                Workspace.ToggleSettings(ToolKind.Timer);
                break;
            case ShortcutAction.MetronomeSettings:
                Workspace.ToggleSettings(ToolKind.Metronome);
                break;
            case ShortcutAction.TunerSettings:
                Workspace.ToggleSettings(ToolKind.Tuner);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    /// <summary>Zu welchem Werkzeug ein Kürzel gehört; <c>null</c> für den Player und alles, was immer wirkt.</summary>
    private static ToolKind? ToolOf(ShortcutAction action) => action switch
    {
        ShortcutAction.MetronomeStartStop or ShortcutAction.MetronomeFaster or ShortcutAction.MetronomeSlower
            or ShortcutAction.MetronomeMuchFaster or ShortcutAction.MetronomeMuchSlower or ShortcutAction.MetronomeTap
            or ShortcutAction.MetronomeSettings => ToolKind.Metronome,
        ShortcutAction.TimerStartPause or ShortcutAction.TimerReset or ShortcutAction.TimerLonger
            or ShortcutAction.TimerShorter or ShortcutAction.TimerSettings => ToolKind.Timer,
        ShortcutAction.TunerToggle or ShortcutAction.TunerSettings => ToolKind.Tuner,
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
