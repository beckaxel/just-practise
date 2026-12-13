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
    private readonly Dictionary<Control, Control> _placed = [];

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
                viewModel.GuideRequested += (_, _) => _ = Launcher.LaunchUriAsync(viewModel.About.Help.Guide);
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
    /// linksbündig mit ihr, sonst rechtsbündig. Sie bleiben immer ganz im Fenster; reicht der Platz unter der Karte
    /// nicht, rücken sie nach oben über die Karten. Ändert sich ihre Größe (z. B. „Erweitert“), wird neu gelegt.
    /// </summary>
    private void PlaceToolPanel(Control panel, Control card)
    {
        if (!_placed.ContainsKey(panel))
        {
            panel.SizeChanged += (_, _) =>
            {
                if (panel.IsVisible && _placed.TryGetValue(panel, out var current))
                {
                    PlaceToolPanel(panel, current);
                }
            };
        }

        _placed[panel] = card;
        if (card.TranslatePoint(default, Root) is not { } topLeft)
        {
            return;
        }

        const double gap = 8;
        // Die natürliche Größe, nicht die vom Fenster schon eingeengte; der Außenabstand zählt nicht mit.
        panel.Measure(Size.Infinity);
        var margin = panel.Margin;
        var size = new Size(
            Math.Max(0, panel.DesiredSize.Width - margin.Left - margin.Right),
            Math.Max(0, panel.DesiredSize.Height - margin.Top - margin.Bottom));
        if (size.Width <= 0)
        {
            return; // noch unsichtbar; SizeChanged legt sie, sobald sie erscheinen
        }

        var left = topLeft.X + card.Bounds.Width / 2 < Root.Bounds.Width / 2
            ? topLeft.X
            : topLeft.X + card.Bounds.Width - size.Width;
        var top = topLeft.Y + card.Bounds.Height + gap;
        panel.HorizontalAlignment = HorizontalAlignment.Left;
        panel.Margin = new Thickness(
            Math.Clamp(left, gap, Math.Max(gap, Root.Bounds.Width - size.Width - gap)),
            Math.Clamp(top, gap, Math.Max(gap, Root.Bounds.Height - size.Height - gap)),
            0,
            0);
    }

    private static bool Hits(Control control, PointerEventArgs e) =>
        new Rect(control.Bounds.Size).Contains(e.GetPosition(control));
}
