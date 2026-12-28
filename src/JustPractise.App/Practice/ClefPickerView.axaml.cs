using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Der Schlüssel im Notensystem als Knopf mit einer Liste der Schlüssel.</summary>
public sealed partial class ClefPickerView : UserControl
{
    public ClefPickerView() => InitializeComponent();

    private void OnChosen(object? sender, RoutedEventArgs e)
    {
        // Erst auswerten, dann schließen: Danach hat der Knopf in der Liste keinen DataContext mehr.
        var option = (sender as Control)?.DataContext as OptionChoice;
        Opener.Flyout?.Hide();
        option?.SelectCommand.Execute(null);
    }
}
