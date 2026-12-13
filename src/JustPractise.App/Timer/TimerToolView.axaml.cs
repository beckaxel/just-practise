using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Timer;

public sealed partial class TimerToolView : UserControl
{
    /// <summary>Öffnet die Einstellungen des Timers; kommt vom Hauptfenster.</summary>
    public static readonly StyledProperty<ICommand?> OpenCommandProperty =
        AvaloniaProperty.Register<TimerToolView, ICommand?>(nameof(OpenCommand));

    public TimerToolView() => InitializeComponent();

    /// <summary>Der Knopf Start/Pause; das Hauptfenster prüft, ob ein Tipp neben den Einstellungen ihn trifft.</summary>
    public Control StartPause => StartPauseButton;

    public ICommand? OpenCommand
    {
        get => GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }
}
