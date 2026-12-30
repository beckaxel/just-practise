using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace JustPractise.App.Keys;

public sealed partial class CircleOfFifthsView : UserControl
{
    /// <summary>Aufgeklappt: der ganze Zirkel; sonst nur Tonart und Navigation.</summary>
    public static readonly StyledProperty<bool> IsExpandedProperty = AvaloniaProperty.Register<CircleOfFifthsView, bool>(nameof(IsExpanded));

    /// <summary>Die sichtbare Höhe des scrollenden Bereichs, in dem er steht.</summary>
    public static readonly StyledProperty<double> ViewportHeightProperty = AvaloniaProperty.Register<CircleOfFifthsView, double>(nameof(ViewportHeight));

    /// <summary>Ab dieser Breite stehen alle vier Akkorde nebeneinander.</summary>
    private const double FourChordsWidth = 380;

    public CircleOfFifthsView()
    {
        InitializeComponent();
        // Jedes Feld ist so groß wie der ganze Zirkel; ein Tipp darauf scrollte ihn sonst in kleinen Fenstern ganz ins Bild.
        Circle.AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
        ChordCards.SizeChanged += (_, e) =>
        {
            if (ChordCards.ItemsPanelRoot is UniformGrid grid)
            {
                grid.Columns = e.NewSize.Width >= FourChordsWidth ? 4 : 2;
            }
        };
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    private void OnScaleChosen(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: ScaleEntry scale } && DataContext is CircleOfFifthsViewModel circle)
        {
            circle.UseKindCommand.Execute(scale.Kind);
            Scales.Flyout?.Hide();
        }
    }

    private void OnPlayTogether(object? sender, RoutedEventArgs e) => Play(sender, circle => circle.PlayTogetherCommand);

    private void OnPlayBroken(object? sender, RoutedEventArgs e) => Play(sender, circle => circle.PlayBrokenCommand);

    private void Play(object? sender, Func<CircleOfFifthsViewModel, ICommand> how)
    {
        if (sender is Control { DataContext: ChordCard chord } && DataContext is CircleOfFifthsViewModel circle)
        {
            how(circle).Execute(chord);
        }
    }
}
