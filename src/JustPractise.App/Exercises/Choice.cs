using CommunityToolkit.Mvvm.ComponentModel;

namespace JustPractise.App.Exercises;

/// <summary>Etwas zum An- und Abwählen in den Einstellungen einer Übung, z. B. eine Art von Tonleiter.</summary>
/// <remarks>Nicht generisch, weil Avalonia in <c>x:DataType</c> keine generischen Typen auflöst.</remarks>
public sealed partial class Choice(Enum value, Action changed) : ObservableObject
{
    public Enum Value { get; } = value;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    /// <summary>Ein zweiter Name darunter, z. B. „kleine Terz“ zu „♭3“; leer, wenn es keinen gibt.</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Das letzte gewählte lässt sich nicht abwählen: Mindestens eines bleibt.</summary>
    [ObservableProperty]
    public partial bool CanToggle { get; set; } = true;

    partial void OnIsSelectedChanged(bool value) => changed();
}
