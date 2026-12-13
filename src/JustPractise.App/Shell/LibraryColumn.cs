using Avalonia.Controls;

namespace JustPractise.App.Shell;

/// <summary>Verbindet die Spalte der Bibliothek im Fenster mit <see cref="LibraryPane"/>.</summary>
internal static class LibraryColumn
{
    /// <summary>Setzt die Breite, jetzt und beim Einklappen, und merkt sich, was der Nutzer am Trenner zieht.</summary>
    /// <param name="onlyLibrary">Die Spalte gehört nur der Bibliothek und verschwindet, solange die Übungen gewählt sind.</param>
    public static void Attach(LibraryPane pane, ColumnDefinition column, GridSplitter splitter, bool onlyLibrary = false)
    {
        void Apply()
        {
            if (onlyLibrary && pane.IsExercises)
            {
                column.MinWidth = 0;
                column.Width = new GridLength(0);
                return;
            }

            column.MinWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MinWidth;
            column.MaxWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MaxWidth;
            column.Width = new GridLength(pane.IsCollapsed ? LibraryPane.CollapsedWidth : pane.Width);
        }

        Apply();
        pane.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(LibraryPane.IsCollapsed) or nameof(LibraryPane.IsExercises))
            {
                Apply();
            }
        };
        splitter.DragCompleted += (_, _) => pane.Resized(column.ActualWidth);
    }
}
