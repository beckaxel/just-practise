using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Shell;

/// <summary>Ein Gerät der Statusleiste mit seiner Überschrift; siehe <see cref="DevicePicker"/>.</summary>
public sealed partial class DevicePickerView : UserControl
{
    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<DevicePickerView, string?>(nameof(Caption));

    public DevicePickerView() => InitializeComponent();

    public string? Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    private void OnOpening(object? sender, EventArgs e) => (DataContext as DevicePicker)?.Refresh();

    private void OnChosen(object? sender, RoutedEventArgs e)
    {
        PickerButton.Flyout?.Hide();
        if (DataContext is DevicePicker picker && sender is Button { DataContext: DeviceChoice choice })
        {
            picker.ChooseCommand.Execute(choice);
        }
    }
}
