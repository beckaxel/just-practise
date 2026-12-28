using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using JustPractise.App.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Knöpfe für eine mit dem Finger gesetzte Note, direkt an ihr: „höher“ darüber, „tiefer“ darunter und darunter
/// „OK“. Reicht der sichtbare Platz dafür nicht (niedriges Fenster), stehen alle drei untereinander neben der Note.
/// </summary>
public sealed partial class DraftButtonsView : UserControl
{
    public const double ButtonWidth = 64;
    public const double ButtonHeight = 44;

    /// <summary>Abstand zum Notenkopf und zwischen den Knöpfen.</summary>
    private const double Gap = 6;

    private StaffInput? _staff;
    private Rect? _viewport;

    public DraftButtonsView() => InitializeComponent();

    /// <summary>Das Notensystem, über dem die Knöpfe liegen, mit derselben linken oberen Ecke.</summary>
    public void Attach(StaffInput staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        _staff = staff;
        staff.PropertyChanged += (_, e) =>
        {
            if (e.Property == StaffInput.DraftProperty || e.Property == StaffInput.NotesProperty
                || e.Property == StaffInput.ClefProperty || e.Property == BoundsProperty)
            {
                Place();
            }
        };
        staff.EffectiveViewportChanged += (_, e) =>
        {
            _viewport = e.EffectiveViewport;
            Place();
        };
    }

    private void Place()
    {
        if (_staff?.DraftHead is not { } head)
        {
            return;
        }

        var x = head.Center.X - (ButtonWidth / 2);
        var up = head.Top - Gap - ButtonHeight;
        var down = head.Bottom + Gap;
        var ok = down + ButtonHeight + Gap;
        if (_viewport is { Height: > 0 } visible && (up < visible.Top || ok + ButtonHeight > visible.Bottom))
        {
            var height = (3 * ButtonHeight) + (2 * Gap);
            x = Math.Min(head.Right + (2 * Gap), _staff.Bounds.Width - ButtonWidth);
            up = Math.Max(visible.Top, Math.Min(head.Center.Y - (height / 2), visible.Bottom - height));
            down = up + ButtonHeight + Gap;
            ok = down + ButtonHeight + Gap;
        }

        Move(Up, x, up);
        Move(Down, x, down);
        Move(Ok, x, ok);
    }

    private static void Move(Control button, double x, double y)
    {
        Canvas.SetLeft(button, x);
        Canvas.SetTop(button, y);
    }
}
