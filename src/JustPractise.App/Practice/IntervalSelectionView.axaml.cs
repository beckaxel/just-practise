using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

public sealed partial class IntervalSelectionView : UserControl
{
    public IntervalSelectionView() => InitializeComponent();

    private IntervalPresets? Presets => (DataContext as IntervalSelection)?.Presets;

    private void OnPresetsOpening(object? sender, EventArgs e) => Presets?.Open();

    private void OnPresetChosen(object? sender, RoutedEventArgs e)
    {
        // Erst auswerten, dann schließen: Danach hat der Knopf in der Liste keinen DataContext mehr.
        var item = (sender as Control)?.DataContext as IntervalPresetItem;
        PresetButton.Flyout?.Hide();
        if (item is not null)
        {
            Presets?.SelectCommand.Execute(item);
        }
    }

    private void OnPresetRemoved(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: IntervalPresetItem item })
        {
            Presets?.RemoveCommand.Execute(item);
        }
    }

    private void OnPresetSaved(object? sender, RoutedEventArgs e) => SavePreset();

    private void OnPresetNameKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            SavePreset();
        }
    }

    private void SavePreset()
    {
        if (Presets is { CanSave: true } presets)
        {
            presets.SaveCommand.Execute(null);
            PresetButton.Flyout?.Hide();
        }
    }
}
