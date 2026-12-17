using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace JustPractise.App.Tuner;

public sealed partial class TunerStripView : UserControl
{
    /// <summary>Höher und mit großem Ton, aus Abstand gut zu lesen.</summary>
    public static readonly StyledProperty<bool> IsLargeProperty =
        AvaloniaProperty.Register<TunerStripView, bool>(nameof(IsLarge));

    /// <summary>Der Streifen steht unter dem Player.</summary>
    public static readonly StyledProperty<bool> IsBelowProperty =
        AvaloniaProperty.Register<TunerStripView, bool>(nameof(IsBelow));

    public TunerStripView() => InitializeComponent();

    public bool IsLarge
    {
        get => GetValue(IsLargeProperty);
        set => SetValue(IsLargeProperty, value);
    }

    public bool IsBelow
    {
        get => GetValue(IsBelowProperty);
        set => SetValue(IsBelowProperty, value);
    }

    /// <summary>Ohne Ton unsichtbar, aber mit Platz: Der Streifen soll beim Spielen nicht springen.</summary>
    public static IValueConverter ShownOpacity { get; } = new FuncValueConverter<bool, double>(shown => shown ? 1 : 0);
}
