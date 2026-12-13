using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using JustPractise.App.Instruments;
using JustPractise.App.Timer;

namespace JustPractise.App.Shell;

/// <summary>Die Kopfzeile der neuen Oberfläche: Modus, Instrument, Werkzeuge, Übetimer und Menü; nichts davon lässt sich ausblenden.</summary>
public sealed partial class HeaderBar : UserControl
{
    public HeaderBar() => InitializeComponent();

    private NewMainWindowViewModel? ViewModel => DataContext as NewMainWindowViewModel;

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    /// <summary>Solange es noch kein Instrument gibt, geht es gleich zu den Vorlagen.</summary>
    private void OnInstrument(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Instruments.HasItems == true)
        {
            FlyoutBase.ShowAttachedFlyout(InstrumentButton);
        }
        else
        {
            ShowInstruments();
        }
    }

    /// <summary>Wählt hier statt über ein Command: Das Schließen löst dessen Bindung, bevor es ausgeführt würde.</summary>
    private void OnInstrumentChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: InstrumentItem item })
        {
            ViewModel?.Instruments.SelectCommand.Execute(item);
        }

        FlyoutBase.GetAttachedFlyout(InstrumentButton)?.Hide();
    }

    private void OnEditInstruments(object? sender, RoutedEventArgs e)
    {
        FlyoutBase.GetAttachedFlyout(InstrumentButton)?.Hide();
        ShowInstruments();
    }

    private void ShowInstruments()
    {
        if (ViewModel is { } viewModel && Owner is { } owner)
        {
            InstrumentsWindow.Show(viewModel.Instruments, owner);
        }
    }

    /// <summary>Läuft der Timer, hält ihn der Knopf an; sonst fragt er nach der Zeit.</summary>
    private void OnTimer(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Shell.Timer is { IsRunning: true } timer)
        {
            timer.StartPause();
        }
        else
        {
            FlyoutBase.ShowAttachedFlyout(TimerButton);
        }
    }

    private void OnTimerResume(object? sender, RoutedEventArgs e)
    {
        FlyoutBase.GetAttachedFlyout(TimerButton)?.Hide();
        ViewModel?.Shell.Timer.StartPause();
    }

    private void OnTimerChoice(object? sender, RoutedEventArgs e)
    {
        // Vor dem Schließen: Danach hat der Knopf seine Zeit nicht mehr.
        if (sender is Control { DataContext: int minutes })
        {
            ViewModel?.Shell.Timer.StartWith(minutes);
        }

        FlyoutBase.GetAttachedFlyout(TimerButton)?.Hide();
    }

    private async void OnTimerOther(object? sender, RoutedEventArgs e)
    {
        FlyoutBase.GetAttachedFlyout(TimerButton)?.Hide();
        if (ViewModel?.Shell.Timer is { } timer && Owner is { } owner
            && await new TimerDialog { DataContext = new TimerDialogViewModel(timer.Minutes) }.ShowDialog<int?>(owner) is { } minutes)
        {
            timer.StartWith(minutes);
        }
    }

    private void OnTimerSettings(object? sender, RoutedEventArgs e)
    {
        FlyoutBase.GetAttachedFlyout(TimerButton)?.Hide();
        ViewModel?.Shell.OpenSettingsAt(SettingsGroup.Timer);
    }

    private void OnGuide(object? sender, RoutedEventArgs e) => ViewModel?.Shell.Execute(Shortcuts.ShortcutAction.OpenGuide);

    private void OnShortcuts(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } viewModel && Owner is { } owner)
        {
            _ = owner.Launcher.LaunchUriAsync(viewModel.Shell.About.Help.Shortcuts);
        }
    }
}
