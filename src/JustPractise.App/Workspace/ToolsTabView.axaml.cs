using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace JustPractise.App.Workspace;

/// <summary>
/// Der Tab „Werkzeuge“. Eine Zeile lässt sich (außer am Schalter) in den Arbeitsbereich ziehen: Das Werkzeug kommt an
/// die Stelle unter dem Finger und ist damit an; der Arbeitsbereich wechselt dabei in den Bearbeitungsmodus.
/// </summary>
public sealed partial class ToolsTabView : UserControl
{
    /// <summary>Erst ab dieser Strecke gilt eine Bewegung als Ziehen, nicht als Tipp.</summary>
    private const double DragThreshold = 8;

    private (ToolSwitchViewModel Tool, Point Start)? _pressed;
    private WorkspaceView? _dragTarget;

    public ToolsTabView()
    {
        InitializeComponent();
        List.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble);
        AddHandler(PointerCaptureLostEvent, (_, _) => EndDrag(), RoutingStrategies.Bubble);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Der Schalter nimmt den Tipp selbst; alles andere in einer Zeile kann ziehen.
        if (e.Source is Control { DataContext: ToolSwitchViewModel tool } source
            && !source.GetSelfAndVisualAncestors().OfType<ToggleSwitch>().Any())
        {
            _pressed = (tool, e.GetPosition(this));
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } pressed)
        {
            return;
        }

        if (_dragTarget is null)
        {
            var offset = e.GetPosition(this) - pressed.Start;
            if (Math.Abs(offset.X) + Math.Abs(offset.Y) < DragThreshold)
            {
                return;
            }

            _dragTarget = TopLevel.GetTopLevel(this)?.GetVisualDescendants().OfType<WorkspaceView>().FirstOrDefault();
        }

        _dragTarget?.DragFromList(pressed.Tool.Kind, e);
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_pressed is not null)
        {
            e.Pointer.Capture(null);
            EndDrag();
        }
    }

    private void EndDrag()
    {
        _dragTarget?.EndListDrag();
        _dragTarget = null;
        _pressed = null;
    }
}
