using Avalonia.Controls;

namespace JustPractise.App.Shell;

/// <summary>Verbindet die Spalte der Bibliothek im Fenster mit <see cref="LibraryPane"/>.</summary>
internal static class LibraryColumn
{
    /// <summary>Setzt die Breite, jetzt und beim Einklappen, und merkt sich, was der Nutzer am Trenner zieht.</summary>
    public static void Attach(LibraryPane pane, ColumnDefinition column, GridSplitter splitter)
    {
        void Apply()
        {
            column.MinWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MinWidth;
            column.MaxWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MaxWidth;
            column.Width = new GridLength(pane.IsCollapsed ? LibraryPane.CollapsedWidth : pane.Width);
        }

        Apply();
        pane.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LibraryPane.IsCollapsed))
            {
                Apply();
            }
        };
        splitter.DragCompleted += (_, _) => pane.Resized(column.ActualWidth);
    }
}
