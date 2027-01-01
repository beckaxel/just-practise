using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Keys;

public sealed partial class CirclePickerView : UserControl
{
    public CirclePickerView() => InitializeComponent();

    /// <summary>Eine Tonart ist gewählt; die Auswahl kann zugehen. Die Wahl der Tonleiter lässt sie offen.</summary>
    public event EventHandler? KeyChosen;

    private void OnKeyChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: CircleField field } && DataContext is CircleOfFifthsViewModel circle)
        {
            circle.ChooseCommand.Execute(field);
            KeyChosen?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnScaleChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: ScaleEntry scale } && DataContext is CircleOfFifthsViewModel circle)
        {
            circle.UseKindCommand.Execute(scale.Kind);
            Scales.Flyout?.Hide();
        }
    }
}
