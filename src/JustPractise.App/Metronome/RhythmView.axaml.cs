using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using JustPractise.App.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class RhythmView : UserControl
{
    public RhythmView() => InitializeComponent();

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

    private void OnSkipChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SkipChoice choice })
        {
            ViewModel?.UseSkipCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(SkipButton)?.Hide();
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
