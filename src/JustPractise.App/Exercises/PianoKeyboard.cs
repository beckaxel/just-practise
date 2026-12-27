using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace JustPractise.App.Exercises;

/// <summary>
/// Eine Klaviertastatur zum Antippen, ohne Tonnamen, von C bis C: zwei Oktaven, wenn die Tasten dabei breit genug für
/// den Finger bleiben, sonst eine. Ein Tipp schickt die Taste in Halbtönen über dem untersten C an
/// <see cref="Command"/>. Nach einer Antwort leuchten <see cref="CorrectKey"/> und <see cref="WrongKey"/> in jeder
/// Oktave. Die Tasten sind wie auf Papier immer hell und dunkel, auch im dunklen Modus.
/// </summary>
public sealed class PianoKeyboard : Control
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<PianoKeyboard, ICommand?>(nameof(Command));

    public static readonly StyledProperty<int> CorrectKeyProperty =
        AvaloniaProperty.Register<PianoKeyboard, int>(nameof(CorrectKey), -1);

    public static readonly StyledProperty<IReadOnlyList<int>?> CorrectKeysProperty =
        AvaloniaProperty.Register<PianoKeyboard, IReadOnlyList<int>?>(nameof(CorrectKeys));

    public static readonly StyledProperty<int> WrongKeyProperty =
        AvaloniaProperty.Register<PianoKeyboard, int>(nameof(WrongKey), -1);

    public static readonly StyledProperty<int?> AnswerKeyProperty =
        AvaloniaProperty.Register<PianoKeyboard, int?>(nameof(AnswerKey));

    public static readonly StyledProperty<IReadOnlyList<int>?> HeldKeysProperty =
        AvaloniaProperty.Register<PianoKeyboard, IReadOnlyList<int>?>(nameof(HeldKeys));

    public static readonly StyledProperty<IBrush?> CorrectBrushProperty =
        AvaloniaProperty.Register<PianoKeyboard, IBrush?>(nameof(CorrectBrush));

    public static readonly StyledProperty<IBrush?> WrongBrushProperty =
        AvaloniaProperty.Register<PianoKeyboard, IBrush?>(nameof(WrongBrush));

    /// <summary>Die weißen Tasten einer Oktave von links nach rechts als Tonklassen.</summary>
    private static readonly int[] White = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>Die schwarzen Tasten einer Oktave: Tonklasse und die weiße Taste, an deren rechtem Rand sie sitzt.</summary>
    private static readonly (int Pitch, int After)[] Black = [(1, 0), (3, 1), (6, 3), (8, 4), (10, 5)];

    private static readonly IBrush WhiteBrush = new SolidColorBrush(Color.Parse("#FDFCF8"));
    private static readonly IBrush BlackBrush = new SolidColorBrush(Color.Parse("#1A1A1A"));
    private static readonly IBrush PressedBrush = new SolidColorBrush(Color.Parse("#B8C4D6"));
    private static readonly IBrush PressedShade = new SolidColorBrush(Color.Parse("#70000000"));
    private static readonly IPen EdgePen = new Pen(new SolidColorBrush(Color.Parse("#808080")), 1.5);

    private const double BlackWidth = 0.6;
    private const double BlackHeight = 0.6;

    /// <summary>So breit ist eine weiße Taste bei zwei Oktaven mindestens, und so breit sind die Tasten höchstens.</summary>
    private const double MinWhiteWidth = 52;
    private const double MaxWhiteWidth = 100;

    private int _pressed = -1;

    static PianoKeyboard()
    {
        AffectsRender<PianoKeyboard>(CorrectKeyProperty, CorrectKeysProperty, WrongKeyProperty, AnswerKeyProperty, HeldKeysProperty, CorrectBrushProperty, WrongBrushProperty);
        FocusableProperty.OverrideDefaultValue<PianoKeyboard>(false);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Wie viele Oktaven zu sehen sind, eine oder zwei; das oberste C kommt dazu.</summary>
    public int Octaves { get; private set; } = 1;

    private int WhiteCount => WhiteKeys(Octaves);

    private static int WhiteKeys(int octaves) => (octaves * White.Length) + 1;

    /// <summary>Der Zielton als Tonklasse nach der Antwort; −1 ohne.</summary>
    public int CorrectKey
    {
        get => GetValue(CorrectKeyProperty);
        set => SetValue(CorrectKeyProperty, value);
    }

    /// <summary>Mehrere richtige Töne als Tonklassen, z. B. die eines Akkords; sonst <c>null</c>.</summary>
    public IReadOnlyList<int>? CorrectKeys
    {
        get => GetValue(CorrectKeysProperty);
        set => SetValue(CorrectKeysProperty, value);
    }

    /// <summary>Der falsch gespielte Ton als Tonklasse; −1 ohne.</summary>
    public int WrongKey
    {
        get => GetValue(WrongKeyProperty);
        set => SetValue(WrongKeyProperty, value);
    }

    /// <summary>
    /// Die Taste, mit der geantwortet wurde, in Halbtönen über dem untersten C: Dann leuchtet nur sie, nicht derselbe
    /// Ton in jeder Oktave. War sie falsch, leuchten die richtigen trotzdem in jeder. Ohne Angabe leuchtet alles überall.
    /// </summary>
    public int? AnswerKey
    {
        get => GetValue(AnswerKeyProperty);
        set => SetValue(AnswerKeyProperty, value);
    }

    /// <summary>
    /// Tasten, die auf einem angeschlossenen Keyboard gehalten werden, in Halbtönen über dem untersten C. Was außerhalb
    /// der sichtbaren Oktaven liegt, erscheint in der nächstgelegenen (<see cref="VisibleKey"/>).
    /// </summary>
    public IReadOnlyList<int>? HeldKeys
    {
        get => GetValue(HeldKeysProperty);
        set => SetValue(HeldKeysProperty, value);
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

    /// <summary>Die sichtbare Taste für einen Ton; außerhalb derselbe Ton in der nächstgelegenen sichtbaren Oktave.</summary>
    public int VisibleKey(int key)
    {
        var pitch = ((key % 12) + 12) % 12;
        return key < 0 ? pitch
            : key > Octaves * 12 ? ((Octaves - 1) * 12) + pitch
            : key;
    }

    /// <summary>Ob eine Taste gerade unten ist, angetippt oder auf dem angeschlossenen Keyboard.</summary>
    public bool IsDown(int key)
    {
        if (key == _pressed)
        {
            return true;
        }

        foreach (var held in HeldKeys ?? [])
        {
            if (VisibleKey(held) == key)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Die Taste an einem Punkt in Halbtönen über dem untersten C: oben zuerst die schwarzen, sonst die weißen; −1 außerhalb.</summary>
    public int KeyAt(Point point)
    {
        var size = Bounds.Size;
        if (point.X < 0 || point.Y < 0 || point.X >= size.Width || point.Y >= size.Height)
        {
            return -1;
        }

        for (var key = 0; key <= Octaves * 12; key++)
        {
            if (IsBlack(key) && KeyRect(key).Contains(point))
            {
                return key;
            }
        }

        var white = Math.Clamp((int)(point.X / (size.Width / WhiteCount)), 0, WhiteCount - 1);
        return (white / White.Length * 12) + White[white % White.Length];
    }

    /// <summary>Wo eine Taste liegt; unter den schwarzen liegt auch der obere Teil der weißen.</summary>
    public Rect KeyRect(int key)
    {
        var size = Bounds.Size;
        var whiteWidth = size.Width / WhiteCount;
        var first = key / 12 * White.Length;
        var pitch = key % 12;
        foreach (var (black, after) in Black)
        {
            if (black == pitch)
            {
                var width = whiteWidth * BlackWidth;
                return new Rect(((first + after + 1) * whiteWidth) - (width / 2), 0, width, size.Height * BlackHeight);
            }
        }

        return new Rect((first + Array.IndexOf(White, pitch)) * whiteWidth, 0, whiteWidth, size.Height);
    }

    private static bool IsBlack(int key) => Array.IndexOf(White, key % 12) < 0;

    protected override Size MeasureOverride(Size availableSize)
    {
        // So breit wie möglich, mit zwei Oktaven, sobald die Tasten breit genug bleiben; die Tasten höchstens 2,6-mal
        // so hoch wie breit.
        var available = double.IsInfinity(availableSize.Width) ? 560 : availableSize.Width;
        Octaves = available >= WhiteKeys(2) * MinWhiteWidth ? 2 : 1;
        var width = Math.Min(available, WhiteCount * MaxWhiteWidth);
        var height = Math.Min(width / WhiteCount * 2.6, double.IsInfinity(availableSize.Height) ? double.MaxValue : availableSize.Height);
        return new Size(width, Math.Max(height, 80));
    }

    public override void Render(DrawingContext context)
    {
        for (var key = 0; key <= Octaves * 12; key++)
        {
            if (!IsBlack(key))
            {
                Draw(context, key, WhiteBrush, EdgePen, KeyRect(key).Deflate(1), 6);
            }
        }

        for (var key = 0; key <= Octaves * 12; key++)
        {
            if (IsBlack(key))
            {
                Draw(context, key, BlackBrush, null, KeyRect(key), 4);
            }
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

    /// <summary>Eine gedrückte Taste ist getönt; leuchtet sie grün oder bernsteinfarben, wird die Farbe dunkler.</summary>
    private void Draw(DrawingContext context, int key, IBrush normal, IPen? edge, Rect rect, double radius)
    {
        var lit = Lit(key);
        var down = IsDown(key);
        context.DrawRectangle(lit ?? (down ? PressedBrush : normal), edge, rect, radius, radius);
        if (lit is not null && down)
        {
            context.DrawRectangle(PressedShade, null, rect, radius, radius);
        }
    }

    /// <summary>Die Farbe nach einer Antwort; sonst <c>null</c>.</summary>
    private IBrush? Lit(int key) =>
        IsMarkedCorrect(key) && CorrectBrush is { } correct ? correct
        : IsMarkedWrong(key) && WrongBrush is { } wrong ? wrong
        : null;

    public bool IsMarkedCorrect(int key) =>
        (key % 12 == CorrectKey || CorrectKeys?.Contains(key % 12) == true) && (WrongKey >= 0 || IsAnswer(key));

    public bool IsMarkedWrong(int key) => key % 12 == WrongKey && IsAnswer(key);

    private bool IsAnswer(int key) => AnswerKey is not { } answer || VisibleKey(answer) == key;
}
