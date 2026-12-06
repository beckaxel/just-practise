using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using JustPractise.App.Shortcuts;
using JustPractise.Core.Tools;

namespace JustPractise.App.Shell;

public sealed partial class MainWindow : Window
{
    private SettingsWindow? _settings;
    private WindowState _beforeMinimized = WindowState.Normal;
    private WindowState _beforeFullScreen = WindowState.Normal;

    public MainWindow()
    {
        InitializeComponent();

        // Vor den Bedienelementen abfangen: Ein Kürzel wirkt immer gleich, egal was den Fokus hat
        // (sonst würde z. B. die Leertaste den fokussierten Knopf auslösen).
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && e.OldValue is WindowState old and not WindowState.Minimized)
            {
                _beforeMinimized = old;
                if (e.NewValue is WindowState.FullScreen && old is not WindowState.FullScreen)
                {
                    _beforeFullScreen = old;
                }
            }
        };
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.SettingsRequested += (_, _) => ShowSettings(viewModel);
                viewModel.AboutRequested += (_, _) => ShowAbout(this);
                viewModel.Settings.AboutRequested += (_, _) => ShowAbout(_settings ?? (Window)this);
                viewModel.FullScreenToggleRequested += (_, _) => ToggleFullScreen();
                AttachLibraryPane(viewModel.LibraryPane);
                AttachTools(viewModel.Tools);
                viewModel.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainWindowViewModel.IsMetronomeOpen) && viewModel.IsMetronomeOpen)
                    {
                        PlaceToolPanel(MetronomePanel, MetronomeCard);
                    }
                    else if (e.PropertyName == nameof(MainWindowViewModel.IsTimerOpen) && viewModel.IsTimerOpen)
                    {
                        PlaceToolPanel(TimerPanel, TimerCard);
                    }
                    else if (e.PropertyName == nameof(MainWindowViewModel.IsTunerOpen) && viewModel.IsTunerOpen)
                    {
                        PlaceToolPanel(TunerPanel, TunerCard);
                    }
                    else if (e.PropertyName == nameof(MainWindowViewModel.IsKeyOfTheWeekOpen) && viewModel.IsKeyOfTheWeekOpen)
                    {
                        PlaceToolPanel(KeyOfTheWeekPanel, KeyOfTheWeekCard);
                    }
                };
                Dismiss.PointerPressed += (_, e) =>
                {
                    // Ein Tipp neben die Einstellungen schließt sie; trifft er Start/Stopp eines Werkzeugs, wird das
                    // zugleich ausgelöst (die Knöpfe liegen unter dieser Ebene und bekommen den Tipp sonst nicht).
                    viewModel.CloseTools();
                    if (Hits(MetronomeTool.StartStop, e))
                    {
                        viewModel.Metronome.StartStop();
                    }
                    else if (Hits(TimerTool.StartPause, e))
                    {
                        viewModel.Timer.StartPause();
                    }
                    else if (Hits(TunerTool.Toggle, e))
                    {
                        viewModel.Tuner.Toggle();
                    }
                    else if (KeyOfTheWeekTool.DrawTargets.Any(target => Hits(target, e)))
                    {
                        viewModel.KeyOfTheWeek.Draw();
                    }

                    e.Handled = true;
                };
            }
        };
    }

    /// <summary>Wechselt ins Vollbild oder zurück in den Zustand davor (normal oder maximiert).</summary>
    public void ToggleFullScreen() =>
        WindowState = WindowState == WindowState.FullScreen ? _beforeFullScreen : WindowState.FullScreen;

    /// <summary>Holt das Fenster nach vorn, z. B. wenn die App ein zweites Mal gestartet wurde.</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = _beforeMinimized;
        }

        Activate();
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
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
            if (viewModel.CloseTools())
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

        if (Shortcut.Match(e.Key, e.KeyModifiers, e.KeySymbol) is { } action)
        {
            viewModel.Execute(action);
            e.Handled = true;
        }
    }

    /// <summary>Öffnet „Über just practise“ über <paramref name="owner"/> (Hauptfenster oder Einstellungen).</summary>
    private void ShowAbout(Window owner)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            _ = new AboutWindow { DataContext = viewModel.About }.ShowDialog(owner);
        }
    }

    private void ShowSettings(MainWindowViewModel viewModel)
    {
        if (_settings is not null)
        {
            _settings.Activate();
            return;
        }

        _settings = new SettingsWindow { DataContext = viewModel.Settings };
        _settings.Closed += (_, _) => _settings = null;
        _ = _settings.ShowDialog(this);
    }

    /// <summary>
    /// Setzt die Breite der Bibliothek aus <see cref="LibraryPane"/> und merkt sich, was der Nutzer am Trenner zieht.
    /// </summary>
    private void AttachLibraryPane(LibraryPane pane)
    {
        void Apply()
        {
            var column = Body.ColumnDefinitions[0];
            column.MinWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MinWidth;
            column.MaxWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MaxWidth;
            column.Width = new GridLength(pane.IsCollapsed ? LibraryPane.CollapsedWidth : pane.Width);
        }

        Apply();
        pane.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LibraryPane.IsCollapsed))
            {
                Apply();
            }
        };
        Splitter.DragCompleted += (_, _) => pane.Resized(Body.ColumnDefinitions[0].ActualWidth);
    }

    /// <summary>Stellt die Werkzeugkarten in die Reihenfolge des Werkzeugbereichs, jetzt und nach jeder Änderung.</summary>
    private void AttachTools(ToolArea tools)
    {
        var cards = new Dictionary<ToolKind, Control>
        {
            [ToolKind.KeyOfTheWeek] = KeyOfTheWeekCard,
            [ToolKind.Tuner] = TunerCard,
            [ToolKind.Metronome] = MetronomeCard,
            [ToolKind.Timer] = TimerCard,
        };
        ToolsMenu.Arrange(Cards.Children, cards, tools.Arrangement.Order);
        tools.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolArea.Arrangement))
            {
                ToolsMenu.Arrange(Cards.Children, cards, tools.Arrangement.Order);
            }
        };
    }

    /// <summary>
    /// Legt die Einstellungen eines Werkzeugs direkt unter seine Karte: bei einer Karte in der linken Hälfte
    /// linksbündig mit ihr, sonst rechtsbündig.
    /// </summary>
    private void PlaceToolPanel(Control panel, Control card)
    {
        if (card.TranslatePoint(default, Root) is not { } topLeft)
        {
            return;
        }

        var top = topLeft.Y + card.Bounds.Height + 8;
        if (topLeft.X + card.Bounds.Width / 2 < Root.Bounds.Width / 2)
        {
            panel.HorizontalAlignment = HorizontalAlignment.Left;
            panel.Margin = new Thickness(Math.Max(8, topLeft.X), top, 0, 0);
        }
        else
        {
            panel.HorizontalAlignment = HorizontalAlignment.Right;
            panel.Margin = new Thickness(0, top, Math.Max(8, Root.Bounds.Width - topLeft.X - card.Bounds.Width), 0);
        }
    }

    private static bool Hits(Control control, PointerEventArgs e) =>
        new Rect(control.Bounds.Size).Contains(e.GetPosition(control));
}
