using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Shell;

/// <summary>Alles unter der Kopfzeile der neuen Oberfläche: Bibliothek, Player und die eingeblendeten Werkzeuge.</summary>
public sealed partial class Workspace : UserControl
{
    /// <summary>Höchstens dieser Anteil der Höhe gehört den aufgeklappten Einstellungen eines Werkzeugs.</summary>
    private const double MoreShare = 0.45;

    /// <summary>Mindestens so hoch bleiben sie; darunter lässt sich nicht mehr sinnvoll scrollen.</summary>
    private const double MinMoreHeight = 100;

    /// <summary>Ränder des Streifens und etwas Platz zum Player.</summary>
    private const double StripMargin = 48;

    public Workspace()
    {
        InitializeComponent();
        Main.SizeChanged += (_, _) => LimitMetronome();
        MetronomeControls.SizeChanged += (_, _) => LimitMetronome();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is NewMainWindowViewModel { Strips: var strips } viewModel)
            {
                LibraryColumn.Attach(viewModel.Shell.LibraryPane, Body.ColumnDefinitions[0], Splitter, onlyLibrary: true);
                foreach (var strip in new[] { strips.Tuner, strips.Metronome })
                {
                    strip.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(ToolStrip.IsBelow))
                        {
                            Place(strips);
                        }
                    };
                }

                Place(strips);
            }
        };
    }

    /// <summary>Die Einstellungen unter dem Metronomstreifen scrollen, statt über den Fensterrand zu ragen.</summary>
    private void LimitMetronome()
    {
        var free = Main.Bounds.Height - MetronomeControls.Bounds.Height - StripMargin;
        MetronomeMore.MaxHeight = Math.Max(MinMoreHeight, Math.Min(Main.Bounds.Height * MoreShare, free));
    }

    /// <summary>Stellt jeden Streifen über oder unter den Player; die Reihenfolge ist dort immer dieselbe.</summary>
    private void Place(ToolStrips strips)
    {
        Above.Children.Clear();
        Below.Children.Clear();
        (strips.Tuner.IsBelow ? Below : Above).Children.Add(TunerStrip);
        (strips.Metronome.IsBelow ? Below : Above).Children.Add(MetronomeStrip);
    }

    private void OnTunerSettings(object? sender, RoutedEventArgs e) =>
        (DataContext as NewMainWindowViewModel)?.Shell.OpenSettingsAt(SettingsGroup.Tuner);
}
