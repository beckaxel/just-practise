using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace JustPractise.App.Practice;

/// <summary>
/// Der Fortschritt einer Runde: ein Feld je Aufgabe, in der Farbe, wie sie ausging. Unter dem Feld, das zu sehen ist,
/// steht ein Dreieck; das Feld, das dran ist, hat die Akzentfarbe und ragt etwas heraus. Ein Tipp zeigt eine Aufgabe, bis zu der, die dran ist.
/// </summary>
public sealed class PracticeProgressBar : Control
{
    public static readonly StyledProperty<PracticeProgress?> ProgressProperty =
        AvaloniaProperty.Register<PracticeProgressBar, PracticeProgress?>(nameof(Progress));

    /// <summary>Zeigt eine Aufgabe; bekommt ihre Stelle in der Runde, ab 0.</summary>
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<PracticeProgressBar, ICommand?>(nameof(Command));

    public static readonly StyledProperty<IBrush?> RightBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(RightBrush));

    public static readonly StyledProperty<IBrush?> WrongBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(WrongBrush));

    public static readonly StyledProperty<IBrush?> SkippedBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(SkippedBrush));

    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(EmptyBrush));

    public static readonly StyledProperty<IBrush?> ActiveBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(ActiveBrush));

    public static readonly StyledProperty<IBrush?> MarkBrushProperty = AvaloniaProperty.Register<PracticeProgressBar, IBrush?>(nameof(MarkBrush));

    private const double BarHeight = 10;
    private const double PointerHeight = 7;

    /// <summary>Schmalere Felder stehen ohne Lücke, sonst bliebe von ihnen nichts übrig.</summary>
    private const double MinGapWidth = 5;

    /// <summary>So breit ist das Feld, das dran ist, auch wenn die übrigen schmaler sind.</summary>
    private const double MinActiveWidth = 8;

    /// <summary>So weit ragt es oben und unten heraus.</summary>
    private const double Overhang = 2;

    static PracticeProgressBar() => AffectsRender<PracticeProgressBar>(
        ProgressProperty, RightBrushProperty, WrongBrushProperty, SkippedBrushProperty, EmptyBrushProperty, ActiveBrushProperty, MarkBrushProperty);

    public PracticeProgress? Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public IBrush? RightBrush
    {
        get => GetValue(RightBrushProperty);
        set => SetValue(RightBrushProperty, value);
    }

    public IBrush? WrongBrush
    {
        get => GetValue(WrongBrushProperty);
        set => SetValue(WrongBrushProperty, value);
    }

    public IBrush? SkippedBrush
    {
        get => GetValue(SkippedBrushProperty);
        set => SetValue(SkippedBrushProperty, value);
    }

    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    /// <summary>Das Feld, das dran ist, und das Dreieck darunter, solange es zu sehen ist.</summary>
    public IBrush? ActiveBrush
    {
        get => GetValue(ActiveBrushProperty);
        set => SetValue(ActiveBrushProperty, value);
    }

    /// <summary>Das Dreieck bei einer früheren Aufgabe.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    /// <summary>Welche Aufgabe an dieser Stelle liegt; hinter der, die dran ist, diese.</summary>
    public static int PositionAt(double x, double width, PracticeProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return width <= 0 ? progress.Active : Math.Clamp((int)(x / width * progress.Outcomes.Count), 0, progress.Active);
    }

    public override void Render(DrawingContext context)
    {
        // Auch zwischen und unter den Feldern lässt sich tippen.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Progress is not { Outcomes.Count: > 0 } progress)
        {
            return;
        }

        var top = Overhang + Math.Max(0, (Bounds.Height - BarHeight - (2 * Overhang) - 1 - PointerHeight) / 2);
        var step = Bounds.Width / progress.Outcomes.Count;
        var gap = step >= MinGapWidth ? 1.5 : 0;
        for (var i = 0; i < progress.Outcomes.Count; i++)
        {
            var brush = progress.Outcomes[i] switch
            {
                Core.Exercises.TaskOutcome.Right => RightBrush,
                Core.Exercises.TaskOutcome.Wrong => WrongBrush,
                Core.Exercises.TaskOutcome.Skipped => SkippedBrush,
                _ => EmptyBrush,
            };
            context.DrawRectangle(brush, null, new Rect(i * step, top, Math.Max(0.5, step - gap), BarHeight));
        }

        var active = Math.Max(MinActiveWidth, step - gap);
        var left = Math.Clamp((progress.Active * step) + ((step - gap - active) / 2), 0, Math.Max(0, Bounds.Width - active));
        context.DrawRectangle(ActiveBrush, null, new Rect(left, top - Overhang, active, BarHeight + (2 * Overhang)), 2, 2);

        var x = Math.Clamp((progress.Shown * step) + ((step - gap) / 2), PointerHeight, Math.Max(PointerHeight, Bounds.Width - PointerHeight));
        var tip = top + BarHeight + Overhang + 1;
        var pointer = new StreamGeometry();
        using (var path = pointer.Open())
        {
            path.BeginFigure(new Point(x, tip), isFilled: true);
            path.LineTo(new Point(x + PointerHeight, tip + PointerHeight));
            path.LineTo(new Point(x - PointerHeight, tip + PointerHeight));
            path.EndFigure(isClosed: true);
        }

        context.DrawGeometry(progress.Shown == progress.Active ? ActiveBrush : MarkBrush, null, pointer);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Progress is { } progress && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var position = PositionAt(e.GetPosition(this).X, Bounds.Width, progress);
            if (Command is { } command && command.CanExecute(position))
            {
                command.Execute(position);
            }

            e.Handled = true;
        }
    }
}
