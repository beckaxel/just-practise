using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace JustPractise.App.Practice;

/// <summary>Eine von mehreren Möglichkeiten, von denen immer genau eine gewählt ist, z. B. „In Terzen“.</summary>
public sealed partial class OptionChoice(int value, Action<int> select) : ObservableObject
{
    public int Value { get; } = value;

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    /// <summary>Was die Möglichkeit bedeutet; leer, wenn der Name schon alles sagt.</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = "";

    /// <summary>Der Schlüssel des Symbols vor dem Namen (<c>Styles/Icons.axaml</c>); <c>null</c>: keines.</summary>
    public string? Icon { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Sie kommt mit der übrigen Wahl nicht in Frage, wenn <c>false</c>.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    [RelayCommand]
    private void Select() => select(Value);
}
