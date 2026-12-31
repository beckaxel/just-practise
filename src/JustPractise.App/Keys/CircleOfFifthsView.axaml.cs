using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;

namespace JustPractise.App.Keys;

public sealed partial class CircleOfFifthsView : UserControl
{
    /// <summary>Aufgeklappt: der ganze Zirkel; sonst nur Tonart und Navigation.</summary>
    public static readonly StyledProperty<bool> IsExpandedProperty = AvaloniaProperty.Register<CircleOfFifthsView, bool>(nameof(IsExpanded));

    /// <summary>Die sichtbare Höhe des scrollenden Bereichs, in dem er steht.</summary>
    public static readonly StyledProperty<double> ViewportHeightProperty = AvaloniaProperty.Register<CircleOfFifthsView, double>(nameof(ViewportHeight));

    /// <summary>Ab dieser Breite stehen vier Akkorde nebeneinander.</summary>
    private const double FourChordsWidth = 350;

    /// <summary>Ab dieser Breite stehen sechs der zwölf Akkorde auf dem Grundton nebeneinander.</summary>
    private const double SixChordsWidth = 560;

    /// <summary>Danach richtet sich die Größe der Noten des Trainers: neben dem Zirkel nur nach der Breite, vergrößert auch nach der Höhe.</summary>
    public static readonly IMultiValueConverter TwoLineArea = new FuncMultiValueConverter<object?, Size?>(values =>
        values.ToList() is [bool enlarged, Size area] ? enlarged ? area : area.WithHeight(double.PositiveInfinity) : null);

    public CircleOfFifthsView()
    {
        InitializeComponent();
        // Jedes Feld ist so groß wie der ganze Zirkel; ein Tipp darauf scrollte ihn sonst in kleinen Fenstern ganz ins Bild.
        Circle.AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
        // Die Zeile, die beim Trainer dran ist, scrollt nur in den Noten herein, nie die ganze Karte.
        ScoreScroll.AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
        ChordCards.SizeChanged += (_, e) => SetColumns(ChordCards, e.NewSize.Width >= SixChordsWidth ? 6 : e.NewSize.Width >= FourChordsWidth ? 4 : 3);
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

    private void OnPlayUp(object? sender, RoutedEventArgs e) => Play(sender, circle => circle.PlayUpCommand);

    private void OnPlayDown(object? sender, RoutedEventArgs e) => Play(sender, circle => circle.PlayDownCommand);

    private static void SetColumns(ItemsControl cards, int columns)
    {
        if (cards.ItemsPanelRoot is UniformGrid grid)
        {
            grid.Columns = columns;
        }
    }

    private void Play(object? sender, Func<CircleOfFifthsViewModel, ICommand> how)
    {
        if (sender is Control { DataContext: ChordCard chord } && DataContext is CircleOfFifthsViewModel circle)
        {
            how(circle).Execute(chord);
        }
    }
}
