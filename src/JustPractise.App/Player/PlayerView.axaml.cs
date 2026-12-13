using Avalonia.Controls;

namespace JustPractise.App.Player;

public sealed partial class PlayerView : UserControl
{
    public PlayerView()
    {
        InitializeComponent();

        Dismiss.PointerPressed += (_, e) =>
        {
            ViewModel?.KeyTempo.Close();
            e.Handled = true;
        };

        Waveform.MarkerRequested += (_, e) => ViewModel?.AddMarkerAt(e.Seconds);

        // Die Abschnittsleiste meldet Tippen und Ziehen als Ereignisse; das ViewModel entscheidet, was daraus wird.
        Bar.SectionTapped += (_, e) => ViewModel?.TapSection(e.Index);
        Bar.MarkerTapped += (_, e) => ViewModel?.TapMarker(e.Index);
        Bar.MarkerDragStarted += (_, e) => ViewModel?.BeginMoveMarker(e.Index);
        Bar.MarkerDragged += (_, e) => ViewModel?.MoveMarker(e.Seconds);
        Bar.MarkerDragEnded += (_, _) => ViewModel?.EndMoveMarker();
    }

    private PlayerViewModel? ViewModel => DataContext as PlayerViewModel;
}
