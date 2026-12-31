using Avalonia.Controls;

namespace JustPractise.App.Shell;

/// <summary>Verbindet die Spalte der Bibliothek im Fenster mit <see cref="LibraryPane"/>.</summary>
internal static class LibraryColumn
{
    /// <summary>Setzt die Breite, jetzt und beim Einklappen, und merkt sich, was der Nutzer am Trenner zieht.</summary>
    /// <param name="body">das Grid mit der Spalte, wenn daneben mindestens <paramref name="minBeside"/> frei bleiben soll</param>
    public static void Attach(LibraryPane pane, ColumnDefinition column, GridSplitter splitter, Grid? body = null, double minBeside = 0)
    {
        // Wird das Fenster schmaler, gibt die Bibliothek nach; ihre gemerkte Breite bleibt und gilt wieder, sobald Platz ist.
        double MaxWidth() => body is { Bounds.Width: > 0 }
            ? Math.Clamp(body.Bounds.Width - minBeside, LibraryPane.MinWidth, LibraryPane.MaxWidth)
            : LibraryPane.MaxWidth;

        void Apply()
        {
            column.MinWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : LibraryPane.MinWidth;
            column.MaxWidth = pane.IsCollapsed ? LibraryPane.CollapsedWidth : MaxWidth();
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
        if (body is not null)
        {
            body.SizeChanged += (_, _) => Apply();
        }

        splitter.DragCompleted += (_, _) => pane.Resized(column.ActualWidth);
    }
}
