using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace JustPractise.App.Tuner;

/// <summary>Der Pegel am Eingang als Balken, waagrecht oder hochkant: von Grün über Gelb nach Rot, je lauter.</summary>
/// <remarks>Der Verlauf gehört zur ganzen Länge; der Pegel deckt davon nur auf, so weit er reicht.</remarks>
public sealed class LevelMeter : Control
{
    public static readonly StyledProperty<double> LevelProperty = AvaloniaProperty.Register<LevelMeter, double>(nameof(Level));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<LevelMeter, Orientation>(nameof(Orientation));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<LevelMeter, IBrush?>(nameof(EmptyBrush));

    private const double MaxCornerRadius = 4;

    private static readonly ImmutableGradientStop[] Stops =
    [
        new(0, Color.Parse("#4DAE7C")),
        new(0.55, Color.Parse("#4DAE7C")),
        new(0.8, Color.Parse("#E2BD45")),
        new(1, Color.Parse("#CF5540")),
    ];

    private static readonly ImmutableLinearGradientBrush Rightwards = new(Stops, startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));

    private static readonly ImmutableLinearGradientBrush Upwards = new(Stops, startPoint: new RelativePoint(0, 1, RelativeUnit.Relative), endPoint: RelativePoint.TopLeft);

    static LevelMeter() => AffectsRender<LevelMeter>(LevelProperty, OrientationProperty, EmptyBrushProperty);

    /// <summary>Von 0 (still) bis 1 (voll).</summary>
    public double Level
    {
        get => GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Der Hintergrund des Balkens.</summary>
    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var bar = new Rect(Bounds.Size);
        var level = Math.Clamp(Level, 0, 1);
        var isUpright = Orientation == Orientation.Vertical;
        var filled = isUpright
            ? new Rect(0, bar.Height * (1 - level), bar.Width, bar.Height * level)
            : new Rect(0, 0, bar.Width * level, bar.Height);
        using (context.PushClip(new RoundedRect(bar, Math.Min(MaxCornerRadius, Math.Min(bar.Width, bar.Height) / 2))))
        {
            context.FillRectangle(EmptyBrush ?? Brushes.Transparent, bar);
            using (context.PushClip(filled))
            {
                context.FillRectangle(isUpright ? Upwards : Rightwards, bar);
            }
        }
    }
}
