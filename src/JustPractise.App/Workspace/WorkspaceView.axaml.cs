using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Threading;
using JustPractise.Core.Workspace;

namespace JustPractise.App.Workspace;

public sealed partial class WorkspaceView : UserControl
{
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
}
