using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Player;

/// <summary>
/// Der Player. Die Wellenform nimmt die Höhe, die übrig ist; wird es niedrig, rückt alles andere zusammen.
/// </summary>
public sealed partial class PlayerView : UserControl
{
    /// <summary>Die Höhe des Bereichs, in dem der Player steht; danach richtet sich, wie sparsam der Player ist.</summary>
    public static readonly StyledProperty<double> AvailableHeightProperty =
        AvaloniaProperty.Register<PlayerView, double>(nameof(AvailableHeight), double.PositiveInfinity);

    /// <summary>Schmaler stehen Tempo und Lautstärke unter den Knöpfen statt daneben.</summary>
    private const double NarrowWidth = 780;

    /// <summary>Dasselbe mit den kleineren Knöpfen bei wenig Höhe.</summary>
    private const double LowNarrowWidth = 680;

    /// <summary>Niedriger bleiben die Knöpfe flacher, damit die Wellenform genug Platz hat.</summary>
    private const double LowHeight = 580;

    /// <summary>Noch niedriger, z. B. neben einem aufgeklappten Werkzeug, ist er so sparsam wie möglich.</summary>
    private const double LowestHeight = 440;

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

    public double AvailableHeight
    {
        get => GetValue(AvailableHeightProperty);
        set => SetValue(AvailableHeightProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AvailableHeightProperty)
        {
            Classes.Set("low", AvailableHeight < LowHeight);
            Classes.Set("lowest", AvailableHeight < LowestHeight);
            ShowWidth();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ShowWidth();
    }

    private void ShowWidth() => Classes.Set("narrow", Bounds.Width < (AvailableHeight < LowHeight ? LowNarrowWidth : NarrowWidth));

    private PlayerViewModel? ViewModel => DataContext as PlayerViewModel;
}
