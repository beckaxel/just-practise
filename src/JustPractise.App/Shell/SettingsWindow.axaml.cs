using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace JustPractise.App.Shell;

/// <summary>Das Einstellungsfenster: springt zu Gruppen, markiert die sichtbare und filtert nach der Suche.</summary>
public sealed partial class SettingsWindow : Window
{
    /// <summary>So weit unter dem oberen Rand gilt eine Gruppe schon als die aktuelle.</summary>
    private const double CurrentMargin = 40;

    private readonly IReadOnlyList<SettingsSection> _sections;

    /// <summary>Die angesprungene Gruppe; am Ende des Fensters kommt sie nicht bis ganz nach oben.</summary>
    private SettingsSection? _chosen;
    private double _chosenOffset;

    public SettingsWindow()
    {
        InitializeComponent();
        _sections = [.. Sections.Children.OfType<SettingsSection>()];
        Links.ItemsSource = _sections.Select(section => new SettingsLink(section)).ToList();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is SettingsViewModel viewModel)
            {
                viewModel.Prepare();
                viewModel.CloseRequested += OnCloseRequested;
                Closed += (_, _) =>
                {
                    viewModel.CloseRequested -= OnCloseRequested;
                    viewModel.TimerAlarm.Silence(); // Eine Probe klingt nicht weiter, wenn man fertig ist.
                };
                Filter();
            }
        };
        Opened += (_, _) =>
        {
            Filter(); // Erst jetzt steht sicher fest, welche Gruppen es hier gibt.
            if (DataContext is SettingsViewModel { StartGroup: { } group })
            {
                GoTo(_sections.First(section => section.Group == group));
            }

            MarkCurrent();
        };
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.F && e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta)
        {
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            // Erst die Suche leeren, dann schließen.
            if (string.IsNullOrEmpty(Search.Text))
            {
                Close();
            }
            else
            {
                Search.Clear();
            }

            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private void OnCloseRequested(object? sender, EventArgs e) => Close();

    private void OnLink(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SettingsLink link })
        {
            GoTo(link.Section);
        }
    }

    private void OnSearch(object? sender, TextChangedEventArgs e) => Filter();

    private void OnClearSearch(object? sender, RoutedEventArgs e)
    {
        Search.Clear();
        Search.Focus();
    }

    private void OnScrolled(object? sender, ScrollChangedEventArgs e) => MarkCurrent();

    /// <summary>Zeigt nur, was zur Suche passt, wieder von oben.</summary>
    private void Filter()
    {
        foreach (var section in _sections)
        {
            section.Filter(Search.Text);
        }

        ClearSearch.IsVisible = !string.IsNullOrEmpty(Search.Text);
        NothingFound.IsVisible = _sections.All(section => !section.IsVisible);
        _chosen = null;
        Scroller.Offset = default;
        MarkCurrent();
    }

    private void GoTo(SettingsSection section)
    {
        UpdateLayout();
        Scroller.Offset = new Vector(0, Math.Min(Top(section), Math.Max(0, Scroller.Extent.Height - Scroller.Viewport.Height)));
        (_chosen, _chosenOffset) = (section, Scroller.Offset.Y);
        MarkCurrent();
    }

    private double Top(SettingsSection section) => section.TranslatePoint(default, Sections)?.Y ?? 0;

    private void MarkCurrent()
    {
        if (_chosen is not null && Math.Abs(Scroller.Offset.Y - _chosenOffset) > 1)
        {
            _chosen = null; // Es wurde weitergescrollt.
        }

        var shown = _sections.Where(section => section.IsVisible).ToList();
        var atEnd = Scroller.Offset.Y > 0 && Scroller.Offset.Y + Scroller.Viewport.Height >= Scroller.Extent.Height - 1;
        var current = _chosen
            ?? (atEnd ? shown.LastOrDefault() : shown.LastOrDefault(section => Top(section) <= Scroller.Offset.Y + CurrentMargin))
            ?? shown.FirstOrDefault();
        foreach (var section in _sections)
        {
            section.IsCurrent = section == current;
        }
    }
}
