using Avalonia.Controls;
using Avalonia.Data;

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
    }
}
