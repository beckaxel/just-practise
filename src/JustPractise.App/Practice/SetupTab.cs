using CommunityToolkit.Mvvm.ComponentModel;

namespace JustPractise.App.Practice;

/// <summary>Eine Seite der Einstellungen einer Übung als Tab.</summary>
public sealed partial class SetupTab(string title, int index) : ObservableObject
{
    public string Title { get; } = title;

    /// <summary>Die wievielte Seite, ab 0.</summary>
    public int Index { get; } = index;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
