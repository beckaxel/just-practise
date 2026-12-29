using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Player;

/// <summary>
/// Der Player. Reduziert (<see cref="IsReduced"/>) steht statt der Wellenform nur ein Fortschrittsbalken; bedienen
/// lässt sich weiter alles andere. Die Wellenform nimmt sonst die Höhe, die übrig ist.
/// </summary>
public sealed partial class PlayerView : UserControl
{
    public static readonly StyledProperty<bool> IsReducedProperty = AvaloniaProperty.Register<PlayerView, bool>(nameof(IsReduced));

    /// <summary>Schmaler stehen Tempo und Lautstärke unter den Knöpfen statt daneben.</summary>
    private const double NarrowWidth = 780;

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

    public bool IsReduced
    {
        get => GetValue(IsReducedProperty);
        set => SetValue(IsReducedProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsReducedProperty)
        {
            Classes.Set("reduced", IsReduced);
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Classes.Set("narrow", Bounds.Width < NarrowWidth);
    }

    private PlayerViewModel? ViewModel => DataContext as PlayerViewModel;
}
