using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace JustPractise.App.Controls;

/// <summary>
/// Der äußerste Inhalt jedes Fensters: zeigt alles in der eingestellten Anzeigegröße. Das Layout rechnet dabei mit
/// entsprechend mehr oder weniger Platz, Text und Linien bleiben scharf.
/// </summary>
/// <remarks>
/// Den Faktor liefert die Ressource <see cref="ResourceKey"/> der Anwendung; ohne sie ist er 1. Die Größen, die im
/// Fenster stehen, wachsen und schrumpfen mit, aber nie über den Bildschirm hinaus.
/// </remarks>
public sealed class DisplayScaler : LayoutTransformControl
{
    public const string ResourceKey = "DisplayScale";

    public static readonly StyledProperty<double> ScaleProperty = AvaloniaProperty.Register<DisplayScaler, double>(nameof(Scale), 1);

    /// <summary>So viel bleibt vom Bildschirm für Titelleiste und Rahmen frei, in Einheiten des Systems.</summary>
    private const double Frame = 40;

    private double _applied = 1;

    public DisplayScaler() => Bind(ScaleProperty, new DynamicResourceExtension(ResourceKey));

    public double Scale
    {
        get => GetValue(ScaleProperty);
        set => SetValue(ScaleProperty, value);
    }

    /// <summary>
    /// Menüs, Auswahllisten und Tooltips liegen in eigenen Fenstern; so übernehmen sie die Größe von dort, wo sie
    /// aufgehen. Ihren Inhalt bekommen sie immer vor dem Öffnen. Einmal beim Start aufrufen.
    /// </summary>
    public static void ScalePopups() =>
        Popup.ChildProperty.Changed.AddClassHandler<Popup>((popup, _) => popup.InheritsTransform = true);

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        ScaleWindow();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ScaleProperty)
        {
            LayoutTransform = Scale == 1 ? null : new ScaleTransform(Scale, Scale);
            ScaleWindow();
        }
    }

    private void ScaleWindow()
    {
        if (Parent is not Window window || Scale == _applied)
        {
            return;
        }

        var ratio = Scale / _applied;
        _applied = Scale;
        var room = window.Screens.Primary is { } screen
            ? new Size((screen.WorkingArea.Width / screen.Scaling) - Frame, (screen.WorkingArea.Height / screen.Scaling) - Frame)
            : Size.Infinity;
        window.MinWidth = Math.Min(window.MinWidth * ratio, room.Width);
        window.MinHeight = Math.Min(window.MinHeight * ratio, room.Height);
        if (!window.IsVisible)
        {
            // NaN (die Höhe richtet sich nach dem Inhalt) bleibt NaN. Ein offenes Fenster behält die Größe, die man ihm gegeben hat.
            window.Width = Math.Min(window.Width * ratio, room.Width);
            window.Height = Math.Min(window.Height * ratio, room.Height);
        }
    }
}
