using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using JustPractise.App.Instruments;
using JustPractise.App.Shortcuts;

namespace JustPractise.App.Shell;

/// <summary>
/// Das Hauptfenster der neuen Oberfläche. Bis es <see cref="MainWindow"/> ersetzt, erscheint es nur beim Start mit
/// <see cref="Argument"/>; dahinter arbeitet dieselbe App mit denselben Einstellungen.
/// </summary>
public sealed partial class NewMainWindow : Window
{
    public const string Argument = "--new-ui";

    private WindowState _beforeFullScreen = WindowState.Normal;

    public NewMainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is NewMainWindowViewModel { Shell: var shell } viewModel)
            {
                shell.SettingsRequested += (_, _) => _ = new SettingsWindow { DataContext = shell.Settings }.ShowDialog(this);
                shell.AboutRequested += (_, _) => ShowAbout(shell);
                shell.Settings.IsNewInterface = true;
                shell.IsToolShown = viewModel.Strips.IsShown;
                shell.Settings.InstrumentsRequested += (_, _) => InstrumentsWindow.Show(viewModel.Instruments, DialogOwner());
                shell.Settings.AboutRequested += (_, _) => ShowAbout(shell);
                shell.GuideRequested += (_, _) => _ = Launcher.LaunchUriAsync(shell.About.Help.Guide);
                shell.FullScreenToggleRequested += (_, _) => ToggleFullScreen();
            }
        };
    }

    /// <summary>Holt das Fenster nach vorn, z. B. wenn die App ein zweites Mal gestartet wurde.</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void ShowAbout(MainWindowViewModel shell)
    {
        _ = new AboutWindow { DataContext = shell.About }.ShowDialog(DialogOwner());
    }

    /// <summary>Das Einstellungsfenster, wenn es offen ist, sonst dieses.</summary>
    private Window DialogOwner() => OwnedWindows.OfType<SettingsWindow>().FirstOrDefault() ?? (Window)this;

    private void ToggleFullScreen()
    {
        if (WindowState == WindowState.FullScreen)
        {
            WindowState = _beforeFullScreen;
            return;
        }

        _beforeFullScreen = WindowState;
        WindowState = WindowState.FullScreen;
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not NewMainWindowViewModel viewModel)
        {
            return;
        }

        if (FocusManager?.GetFocusedElement() is TextBox)
        {
            if (e.Key == Key.Escape)
            {
                // Esc verlässt das Textfeld; danach wirken die Kürzel wieder.
                Focus();
                e.Handled = true;
                return;
            }

            if (!Shortcut.WorksInTextInput(e.KeyModifiers))
            {
                return;
            }
        }

        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        {
            // Erst eine offene Auswahl schließen (z. B. Tonart und Tempo), dann das aufgeklappte Werkzeug, dann das Vollbild verlassen.
            if (viewModel.Shell.CloseTools() || viewModel.Strips.Collapse())
            {
                e.Handled = true;
                return;
            }

            if (WindowState == WindowState.FullScreen)
            {
                ToggleFullScreen();
                e.Handled = true;
                return;
            }
        }

        // Nur Kürzel für das, was schon im Fenster steht; sonst liefe etwas, das man nicht sieht und nicht anhalten kann.
        if (Shortcut.Match(e.Key, e.KeyModifiers, e.KeySymbol) is { } action
            && IsShown(action, viewModel))
        {
            viewModel.Execute(action);
            e.Handled = true;
        }
    }

    private static bool IsShown(ShortcutAction action, NewMainWindowViewModel viewModel) => action switch
    {
        ShortcutAction.OpenSettings or ShortcutAction.OpenGuide or ShortcutAction.ToggleFullScreen => true,
        ShortcutAction.TimerStartPause or ShortcutAction.TimerReset or ShortcutAction.TimerLonger or ShortcutAction.TimerShorter => viewModel.Strips.Timer.IsShown,
        >= ShortcutAction.PlayPause and <= ShortcutAction.VolumeDown => viewModel.Shell.LibraryPane.IsPlayAlong,
        ShortcutAction.ExerciseNext or ShortcutAction.ExercisePlayRoot or ShortcutAction.ExercisePlayTarget => viewModel.Shell.LibraryPane.IsExercises,
        ShortcutAction.TunerToggle => viewModel.Strips.Tuner.IsShown,
        ShortcutAction.RootGeneratorDraw => viewModel.Shell.LibraryPane.IsTechnique,
        >= ShortcutAction.MetronomeStartStop and <= ShortcutAction.MetronomeTap => viewModel.Strips.Metronome.IsShown,
        _ => false,
    };
}
