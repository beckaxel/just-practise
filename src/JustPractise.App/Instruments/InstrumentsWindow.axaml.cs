using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Instruments;

/// <summary>Die eigenen Instrumente anlegen, anpassen und entfernen; jede Änderung gilt sofort.</summary>
public sealed partial class InstrumentsWindow : Window
{
    public InstrumentsWindow() => InitializeComponent();

    /// <summary>Öffnet das Fenster beim gewählten Instrument.</summary>
    public static void Show(InstrumentsViewModel instruments, Window owner)
    {
        ArgumentNullException.ThrowIfNull(instruments);
        instruments.Edited = instruments.Selected;
        _ = new InstrumentsWindow { DataContext = instruments }.ShowDialog(owner);
    }

    private void OnRemove(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: InstrumentItem item } && DataContext is InstrumentsViewModel viewModel)
        {
            viewModel.RemoveCommand.Execute(item);
        }
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
