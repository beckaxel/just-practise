using CommunityToolkit.Mvvm.ComponentModel;

namespace JustPractise.App.Keys;

/// <summary>Ein Ton zum An- und Abwählen in den Einstellungen der Tonart der Woche.</summary>
public sealed partial class KeyChoice(int key, Action<KeyChoice> changed) : ObservableObject
{
    /// <summary>Die Tonklasse, 0 = C.</summary>
    public int Key { get; } = key;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Der letzte gewählte Ton lässt sich nicht abwählen: Mindestens einer bleibt im Stapel.</summary>
    [ObservableProperty]
    public partial bool CanToggle { get; set; } = true;

    partial void OnIsSelectedChanged(bool value) => changed(this);
}
