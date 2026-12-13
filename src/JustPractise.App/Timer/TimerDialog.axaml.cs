using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Timer;

/// <summary>Fragt nach einer eigenen Zeit; liefert die Minuten oder <c>null</c> beim Abbrechen.</summary>
public sealed partial class TimerDialog : Window
{
    public TimerDialog()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            Input.Focus();
            Input.SelectAll();
        };
    }

    private void OnStart(object? sender, RoutedEventArgs e) => Close((DataContext as TimerDialogViewModel)?.Minutes);

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
