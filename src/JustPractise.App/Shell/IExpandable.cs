using System.ComponentModel;

namespace JustPractise.App.Shell;

/// <summary>Etwas im rechten Bereich, das sich auf- und zuklappen lässt: der Player und die Streifen der Werkzeuge.</summary>
public interface IExpandable : INotifyPropertyChanged
{
    bool IsExpanded { get; }

    void Expand();

    /// <summary>Klappt es zu; <see cref="ToolStrips"/> ruft das auf, wenn etwas anderes aufgeklappt wird.</summary>
    void Collapse();
}
