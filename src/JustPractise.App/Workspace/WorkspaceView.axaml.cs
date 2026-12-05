using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

/// <summary>
/// Der Arbeitsbereich mit den Kacheln. Im Bearbeitungsmodus verschiebt Ziehen auf einer Kachel sie in der Reihenfolge
/// (die anderen rücken sofort nach), Ziehen am Griff unten rechts ändert ihre Größe im Raster. Aus dem Tab „Werkzeuge“
/// lässt sich ein Werkzeug an eine Stelle ziehen (<see cref="DragFromList"/>).
/// </summary>
public sealed partial class WorkspaceView : UserControl
{
    /// <summary>So nah am oberen oder unteren Rand scrollt der Arbeitsbereich beim Ziehen mit.</summary>
    private const double ScrollEdge = 48;
    private const double ScrollStep = 16;

    private TileDrag? _drag;
    private (ToolKind Tool, bool WasOn)? _listDrag;

    public WorkspaceView()
    {
        InitializeComponent();

        // Die Größe jeder Kachel geht an ihren Container im Raster.
        Tiles.ContainerPrepared += (_, e) =>
        {
            if (e.Container.DataContext is ToolTileViewModel tile)
            {
                e.Container.Bind(TileGridPanel.ColumnSpanProperty, new Binding(nameof(ToolTileViewModel.Columns)) { Source = tile });
                e.Container.Bind(TileGridPanel.RowSpanProperty, new Binding(nameof(ToolTileViewModel.Rows)) { Source = tile });
            }
        };
        DataContextChanged += (_, _) =>
        {
            if (DataContext is WorkspaceViewModel workspace)
            {
                workspace.ShowRequested += (_, tool) => Reveal(workspace, tool);
            }
        };
        AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble);
        AddHandler(PointerCaptureLostEvent, (_, _) => EndDrag(), RoutingStrategies.Bubble);
    }

    private WorkspaceViewModel? Workspace => DataContext as WorkspaceViewModel;

    private TileGridPanel? Grid => Tiles.ItemsPanelRoot as TileGridPanel;

    /// <summary>
    /// Ein Werkzeug wird aus der Liste gezogen: Über dem Arbeitsbereich kommt es an die Stelle unter dem Finger (und ist
    /// damit an), verlässt der Finger den Bereich wieder, geht ein eben eingefügtes Werkzeug wieder heraus.
    /// </summary>
    public void DragFromList(ToolKind tool, PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Workspace is not { } workspace || Grid is not { } grid)
        {
            return;
        }

        _listDrag ??= (tool, workspace.IsOn(tool));
        if (!new Rect(Scroller.Bounds.Size).Contains(e.GetPosition(Scroller)))
        {
            if (!_listDrag.Value.WasOn)
            {
                workspace.Switch(tool, false);
            }

            return;
        }

        workspace.IsArranging = true;
        AutoScroll(e);
        var point = e.GetPosition(grid);
        var tile = workspace[tool];
        var index = TileAt(point, tile) is { } target ? workspace.Tiles.IndexOf(target) : tile is null ? workspace.Tiles.Count : -1;
        if (index >= 0)
        {
            workspace.Insert(tool, index);
        }

        foreach (var each in workspace.Tiles)
        {
            each.IsDragged = each.Kind == tool;
        }
    }

    /// <summary>Das Ziehen aus der Liste ist zu Ende; das Werkzeug bleibt, wo es ist.</summary>
    public void EndListDrag()
    {
        _listDrag = null;
        foreach (var tile in Workspace?.Tiles ?? [])
        {
            tile.IsDragged = false;
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Workspace is not { IsArranging: true } || e.Source is not Control source
            || source.DataContext is not ToolTileViewModel tile || Grid is null)
        {
            return;
        }

        var ancestors = source.GetSelfAndVisualAncestors().OfType<Control>().ToList();
        if (!ancestors.Any(control => control.Classes.Contains("arrange")))
        {
            return;
        }

        var resize = ancestors.Any(control => control.Classes.Contains("resizeGrip"));
        _drag = new TileDrag(tile, resize, e.GetPosition(Grid), tile.Columns, tile.Rows);
        tile.IsDragged = true;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_drag is not { } drag || Workspace is not { } workspace || Grid is not { } grid)
        {
            return;
        }

        AutoScroll(e);
        var point = e.GetPosition(grid);
        if (drag.Resize)
        {
            Resize(workspace, grid, drag, point);
            return;
        }

        // Nur verschieben, wenn der Finger auf eine neue Kachel kommt; sonst schaukeln ungleich große Kacheln hin und her.
        var target = TileAt(point, drag.Tile);
        if (target is not null && target != drag.LastTarget)
        {
            workspace.Move(drag.Tile, workspace.Tiles.IndexOf(target));
        }
        else if (target is null && point.Y > grid.Bounds.Height)
        {
            workspace.Move(drag.Tile, workspace.Tiles.Count - 1);
        }

        drag.LastTarget = target;
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_drag is not null)
        {
            e.Pointer.Capture(null);
            EndDrag();
            e.Handled = true;
        }
    }

    private void EndDrag()
    {
        if (_drag is { } drag)
        {
            drag.Tile.IsDragged = false;
            _drag = null;
        }
    }

    /// <summary>
    /// Die Größe folgt dem Finger in ganzen Rasterschritten, gerechnet von der Größe beim Drücken. Nicht von der Lage
    /// der Kachel: Wird sie breiter, kann sie in die nächste Zeile rutschen, und die Größe liefe sonst davon.
    /// </summary>
    private static void Resize(WorkspaceViewModel workspace, TileGridPanel grid, TileDrag drag, Point point)
    {
        var cell = grid.CellSize;
        var spacing = grid.Spacing;
        var offset = point - drag.Start;
        var columns = (int)Math.Round(offset.X / (cell.Width + spacing));
        var rows = (int)Math.Round(offset.Y / (cell.Height + spacing));

        // In einem schmalen Bereich mit drei Spalten zählt eine Spalte doppelt.
        workspace.Resize(drag.Tile, drag.Columns + columns * WorkspaceLayout.Columns / grid.ColumnCount, drag.Rows + rows);
    }

    /// <summary>Die Kachel unter einem Punkt im Raster, außer <paramref name="except"/>.</summary>
    private ToolTileViewModel? TileAt(Point point, ToolTileViewModel? except) =>
        Grid?.Children.FirstOrDefault(child => child.Bounds.Contains(point) && child.DataContext != except)?.DataContext as ToolTileViewModel;

    private void AutoScroll(PointerEventArgs e)
    {
        var y = e.GetPosition(Scroller).Y;
        if (y < ScrollEdge)
        {
            Scroller.Offset = Scroller.Offset.WithY(Math.Max(0, Scroller.Offset.Y - ScrollStep));
        }
        else if (y > Scroller.Bounds.Height - ScrollEdge)
        {
            Scroller.Offset = Scroller.Offset.WithY(Scroller.Offset.Y + ScrollStep);
        }
    }

    /// <summary>Scrollt ein Werkzeug in den sichtbaren Teil; ein eben eingeschaltetes erst, wenn es im Raster liegt.</summary>
    private void Reveal(WorkspaceViewModel workspace, ToolKind tool) => Dispatcher.UIThread.Post(
        () =>
        {
            if (workspace[tool] is { } tile && Tiles.ContainerFromItem(tile) is { } container)
            {
                container.BringIntoView();
            }
        },
        DispatcherPriority.Loaded);

    /// <summary>Eine Kachel, die gerade gezogen wird: verschoben oder am Griff in der Größe geändert.</summary>
    private sealed class TileDrag(ToolTileViewModel tile, bool resize, Point start, int columns, int rows)
    {
        public ToolTileViewModel Tile { get; } = tile;

        public bool Resize { get; } = resize;

        /// <summary>Wo der Finger aufsetzte, im Raster; dazu die Größe der Kachel in dem Moment.</summary>
        public Point Start { get; } = start;

        public int Columns { get; } = columns;

        public int Rows { get; } = rows;

        /// <summary>Die Kachel, auf die der Finger zuletzt kam.</summary>
        public ToolTileViewModel? LastTarget { get; set; }
    }
}
