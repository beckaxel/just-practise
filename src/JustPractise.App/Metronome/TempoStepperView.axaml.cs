using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using JustPractise.App.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class TempoStepperView : UserControl
{
    /// <summary>Unter der Zahl steht die italienische Bezeichnung.</summary>
    public static readonly StyledProperty<bool> ShowsNameProperty =
        AvaloniaProperty.Register<TempoStepperView, bool>(nameof(ShowsName), true);

    public TempoStepperView() => InitializeComponent();

    public bool ShowsName
    {
        get => GetValue(ShowsNameProperty);
        set => SetValue(ShowsNameProperty, value);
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
    private void OnTempoChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: NumberChoice choice })
        {
            ViewModel?.UseTempoPresetCommand.Execute(choice);
        }

        FlyoutBase.GetAttachedFlyout(TempoButton)?.Hide();
    }
}
