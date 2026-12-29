using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Eine <see cref="OptionList"/> als Dropdown.</summary>
public sealed partial class OptionDropdownView : UserControl
{
    public OptionDropdownView() => InitializeComponent();

    private void OnChosen(object? sender, RoutedEventArgs e)
    {
        // Erst auswerten, dann schließen: Danach hat der Knopf in der Liste keinen DataContext mehr.
        var option = (sender as Control)?.DataContext as OptionChoice;
        Opener.Flyout?.Hide();
        option?.SelectCommand.Execute(null);
    }
}
