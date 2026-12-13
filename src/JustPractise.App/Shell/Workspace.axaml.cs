using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Shell;

/// <summary>Alles unter der Kopfzeile der neuen Oberfläche: Bibliothek, Player und die eingeblendeten Werkzeuge.</summary>
public sealed partial class Workspace : UserControl
{
    /// <summary>Höchstens dieser Anteil der Höhe gehört den aufgeklappten Einstellungen eines Werkzeugs.</summary>
    private const double MoreShare = 0.45;

    public Workspace()
    {
        InitializeComponent();
        Main.SizeChanged += (_, e) => MetronomeMore.MaxHeight = Math.Max(120, e.NewSize.Height * MoreShare);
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
