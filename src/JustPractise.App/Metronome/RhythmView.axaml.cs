using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using JustPractise.App.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class RhythmView : UserControl
{
    /// <summary>Darunter passen Schläge, Unterteilung und Swing nicht mehr nebeneinander.</summary>
    private const double NarrowWidth = 580;

    public RhythmView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => Groups.Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
    }

    private MetronomeViewModel? ViewModel => DataContext as MetronomeViewModel;

    private void OnOpenChoices(object? sender, RoutedEventArgs e)
    {
        if (sender is Control button)
        {
            FlyoutBase.ShowAttachedFlyout(button);
        }
    }

    // Auswählen vor dem Schließen und ohne Command: Danach hat der Knopf seinen Wert und seine Bindung nicht mehr.
    private void OnBeatsChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: NumberChoice choice })
        {
            ViewModel?.UseBeatsCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(BeatsButton)?.Hide();
    }

    private void OnSubdivisionChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SubdivisionChoice choice })
        {
            ViewModel?.UseSubdivisionCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(SubdivisionButton)?.Hide();
    }

    private void OnSwingChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SwingChoice choice })
        {
            ViewModel?.UseSwingCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(SwingButton)?.Hide();
    }
}
