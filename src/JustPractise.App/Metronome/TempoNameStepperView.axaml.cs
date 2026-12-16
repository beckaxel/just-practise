using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace JustPractise.App.Metronome;

public sealed partial class TempoNameStepperView : UserControl
{
    public TempoNameStepperView() => InitializeComponent();

    private void OnOpenChoices(object? sender, RoutedEventArgs e) => FlyoutBase.ShowAttachedFlyout(TempoNameButton);

    // Auswählen vor dem Schließen und ohne Command: Danach hat der Knopf seinen Wert und seine Bindung nicht mehr.
    private void OnTempoNameChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: TempoNameChoice choice })
        {
            (DataContext as MetronomeViewModel)?.UseTempoNameCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(TempoNameButton)?.Hide();
    }
}
