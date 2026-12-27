using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Eine <see cref="OptionList"/> als Dropdown.</summary>
public sealed partial class OptionDropdownView : UserControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<OptionDropdownView, string?>(nameof(Label));

    public OptionDropdownView() => InitializeComponent();

    /// <summary>Worum es geht, blass vor der jetzigen Wahl, z. B. „Eingabe:“.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    private void OnChosen(object? sender, RoutedEventArgs e)
    {
        // Erst auswerten, dann schließen: Danach hat der Knopf in der Liste keinen DataContext mehr.
        var option = (sender as Control)?.DataContext as OptionChoice;
        Opener.Flyout?.Hide();
        option?.SelectCommand.Execute(null);
    }
}
