using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace JustPractise.App.Controls;

/// <summary>Vergrößert ein fertig gemessenes Element als Ganzes, wenn mehr Platz da ist, als es braucht.</summary>
public static class Growing
{
    /// <summary>Wie oft das Element in den Platz passt: mindestens 1, höchstens <paramref name="max"/>.</summary>
    public static double ScaleFor(Size needed, Size room, double max) => needed.Width <= 0 || needed.Height <= 0
        ? 1
        : Math.Clamp(Math.Min(room.Width / needed.Width, room.Height / needed.Height), 1, max);

    /// <summary>Stellt das Element in die Mitte des Platzes, im Maßstab <paramref name="scale"/>.</summary>
    public static void ArrangeCentered(Control child, Rect room, double scale)
    {
        ArgumentNullException.ThrowIfNull(child);
        child.RenderTransformOrigin = RelativePoint.Center;
        child.RenderTransform = scale > 1 ? new ScaleTransform(scale, scale) : null;
        child.Arrange(room.CenterRect(new Rect(child.DesiredSize)));
    }
}
