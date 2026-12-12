using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace JustPractise.App.Exercises;

/// <summary>
/// Eine Oktave Klaviertastatur zum Antippen, ohne Tonnamen: Ein Tipp schickt die Tonklasse (0 = C) an
/// <see cref="Command"/>. Nach einer Antwort leuchten <see cref="CorrectKey"/> und <see cref="WrongKey"/>. Die Tasten
/// sind wie auf Papier immer hell und dunkel, auch im dunklen Modus.
/// </summary>
public sealed class PianoKeyboard : Control
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<PianoKeyboard, ICommand?>(nameof(Command));

    public static readonly StyledProperty<int> CorrectKeyProperty =
        AvaloniaProperty.Register<PianoKeyboard, int>(nameof(CorrectKey), -1);

    public static readonly StyledProperty<int> WrongKeyProperty =
        AvaloniaProperty.Register<PianoKeyboard, int>(nameof(WrongKey), -1);

    public static readonly StyledProperty<IBrush?> CorrectBrushProperty =
        AvaloniaProperty.Register<PianoKeyboard, IBrush?>(nameof(CorrectBrush));

    public static readonly StyledProperty<IBrush?> WrongBrushProperty =
        AvaloniaProperty.Register<PianoKeyboard, IBrush?>(nameof(WrongBrush));

    /// <summary>Die weißen Tasten von links nach rechts als Tonklassen.</summary>
    private static readonly int[] White = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>Die schwarzen Tasten: Tonklasse und die weiße Taste, an deren rechtem Rand sie sitzt.</summary>
    private static readonly (int Pitch, int After)[] Black = [(1, 0), (3, 1), (6, 3), (8, 4), (10, 5)];

    private static readonly IBrush WhiteBrush = new SolidColorBrush(Color.Parse("#FDFCF8"));
    private static readonly IBrush BlackBrush = new SolidColorBrush(Color.Parse("#1A1A1A"));
    private static readonly IBrush PressedBrush = new SolidColorBrush(Color.Parse("#B8C4D6"));
    private static readonly IPen EdgePen = new Pen(new SolidColorBrush(Color.Parse("#808080")), 1.5);

    private const double BlackWidth = 0.6;
    private const double BlackHeight = 0.6;

    private int _pressed = -1;

    static PianoKeyboard()
    {
        AffectsRender<PianoKeyboard>(CorrectKeyProperty, WrongKeyProperty, CorrectBrushProperty, WrongBrushProperty);
        FocusableProperty.OverrideDefaultValue<PianoKeyboard>(false);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Der Zielton nach der Antwort; −1 ohne.</summary>
    public int CorrectKey
    {
        get => GetValue(CorrectKeyProperty);
        set => SetValue(CorrectKeyProperty, value);
    }

    /// <summary>Der falsch gespielte Ton; −1 ohne.</summary>
    public int WrongKey
    {
        get => GetValue(WrongKeyProperty);
        set => SetValue(WrongKeyProperty, value);
    }

    public IBrush? CorrectBrush
    {
        get => GetValue(CorrectBrushProperty);
        set => SetValue(CorrectBrushProperty, value);
    }

    public IBrush? WrongBrush
    {
        get => GetValue(WrongBrushProperty);
        set => SetValue(WrongBrushProperty, value);
    }

    /// <summary>Die Taste an einem Punkt: oben zuerst die schwarzen, sonst die weißen; −1 außerhalb.</summary>
    public int KeyAt(Point point)
    {
        var size = Bounds.Size;
        if (point.X < 0 || point.Y < 0 || point.X >= size.Width || point.Y >= size.Height)
        {
            return -1;
        }

        var whiteWidth = size.Width / White.Length;
        foreach (var (pitch, after) in Black)
        {
            if (BlackRect(after, whiteWidth, size.Height).Contains(point))
            {
                return pitch;
            }
        }

        return White[Math.Clamp((int)(point.X / whiteWidth), 0, White.Length - 1)];
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // So breit wie möglich, höchstens 720; die Tasten etwa so hoch wie breit mal 1,5 bei kleinen Fenstern.
        var width = double.IsInfinity(availableSize.Width) ? 560 : Math.Min(availableSize.Width, 720);
        var height = Math.Min(width / White.Length * 2.6, double.IsInfinity(availableSize.Height) ? double.MaxValue : availableSize.Height);
        return new Size(width, Math.Max(height, 80));
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        var whiteWidth = size.Width / White.Length;
        for (var i = 0; i < White.Length; i++)
        {
            var rect = new Rect(i * whiteWidth, 0, whiteWidth, size.Height).Deflate(1);
            context.DrawRectangle(Fill(White[i], WhiteBrush), EdgePen, rect, 6, 6);
        }

        foreach (var (pitch, after) in Black)
        {
            context.DrawRectangle(Fill(pitch, BlackBrush), null, BlackRect(after, whiteWidth, size.Height), 4, 4);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var key = KeyAt(e.GetPosition(this));
        if (key < 0)
        {
            return;
        }

        _pressed = key;
        InvalidateVisual();
        e.Handled = true;
        if (Command is { } command && command.CanExecute(key))
        {
            command.Execute(key);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Release();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Release();
    }

    private void Release()
    {
        if (_pressed >= 0)
        {
            _pressed = -1;
            InvalidateVisual();
        }
    }

    private IBrush Fill(int pitch, IBrush normal) =>
        pitch == CorrectKey && CorrectBrush is { } correct ? correct
        : pitch == WrongKey && WrongBrush is { } wrong ? wrong
        : pitch == _pressed ? PressedBrush
        : normal;

    private static Rect BlackRect(int after, double whiteWidth, double height)
    {
        var width = whiteWidth * BlackWidth;
        return new Rect(((after + 1) * whiteWidth) - (width / 2), 0, width, height * BlackHeight);
    }
}
