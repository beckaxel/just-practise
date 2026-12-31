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

    /// <summary>Die Höhe des Bereichs, den sich Player und Werkzeuge teilen; danach richtet sich, wie sparsam der Player ist.</summary>
    public static readonly StyledProperty<double> SharedHeightProperty =
        AvaloniaProperty.Register<PlayerView, double>(nameof(SharedHeight), double.PositiveInfinity);

    /// <summary>Schmaler stehen Tempo und Lautstärke unter den Knöpfen statt daneben.</summary>
    private const double NarrowWidth = 780;

    /// <summary>Dasselbe mit den kleineren Knöpfen bei wenig Höhe.</summary>
    private const double LowNarrowWidth = 680;

    /// <summary>Niedriger passt der Player mit allen Werkzeugen nur mit niedrigeren Knöpfen.</summary>
    private const double LowHeight = 830;

    /// <summary>Noch niedriger, z. B. maximiert auf einem Laptop mit 150 % Skalierung, ist er so sparsam wie möglich.</summary>
    private const double LowestHeight = 680;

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

    public double SharedHeight
    {
        get => GetValue(SharedHeightProperty);
        set => SetValue(SharedHeightProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsReducedProperty)
        {
            Classes.Set("reduced", IsReduced);
        }
        else if (change.Property == SharedHeightProperty)
        {
            Classes.Set("low", SharedHeight < LowHeight);
            Classes.Set("lowest", SharedHeight < LowestHeight);
            ShowWidth();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ShowWidth();
    }

    private void ShowWidth() => Classes.Set("narrow", Bounds.Width < (SharedHeight < LowHeight ? LowNarrowWidth : NarrowWidth));

    private PlayerViewModel? ViewModel => DataContext as PlayerViewModel;
}
