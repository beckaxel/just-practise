using System.ComponentModel;
using Avalonia.Controls;

namespace JustPractise.App.Shell;

/// <summary>
/// Alles unter der Kopfzeile der neuen Oberfläche: links die Liste des Modus, rechts sein Inhalt, darunter die
/// Werkzeugleiste mit dem aufgeklappten Werkzeug.
/// </summary>
public sealed partial class Workspace : UserControl
{
    /// <summary>So breit bleiben Trenner und rechter Bereich mindestens; schmaler passen Player und Übung nicht mehr.</summary>
    private const double MinMainWidth = 556;

    public Workspace()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is NewMainWindowViewModel { Strips: var strips } viewModel)
            {
                LibraryColumn.Attach(viewModel.Shell.LibraryPane, Body.ColumnDefinitions[0], Splitter, Body, MinMainWidth);
                PropertyChangedEventHandler show = (_, _) => ShowTools(strips);
                strips.Tuner.PropertyChanged += show;
                strips.Metronome.PropertyChanged += show;
                ShowTools(strips);
            }
        };
    }

    private void ShowTools(ToolStrips strips)
    {
        Tools.IsVisible = strips.Tuner.IsShown || strips.Metronome.IsShown;
        Sheet.IsVisible = strips.Tuner.IsExpanded || strips.Metronome.IsExpanded;
    }
}
