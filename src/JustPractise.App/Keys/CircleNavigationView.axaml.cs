using Avalonia.Controls;

namespace JustPractise.App.Keys;

public sealed partial class CircleNavigationView : UserControl
{
    public CircleNavigationView() => InitializeComponent();

    private void OnKeyChosen(object? sender, EventArgs e) => Key.Flyout?.Hide();
}
