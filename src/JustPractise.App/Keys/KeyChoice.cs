using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Keys;

namespace JustPractise.App.Keys;

/// <summary>Ein Ton zum An- und Abwählen in den Einstellungen des Grundton-Generators.</summary>
public sealed partial class KeyChoice(int key, Action<KeyChoice> changed) : ObservableObject
{
    /// <summary>Die Tonklasse, 0 = C.</summary>
    public int Key { get; } = key;

    /// <summary>Die Stelle im Quintenzirkel im Uhrzeigersinn, 0 (C) steht oben.</summary>
    public int Position { get; } = KeyDeck.Circle.ToList().IndexOf(key);

    /// <summary>Die Vorzeichen, z. B. „3♯“.</summary>
    [ObservableProperty]
    public partial string Signature { get; set; } = "";

    /// <summary>Dieser Ton liegt gerade offen.</summary>
    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Der letzte gewählte Ton lässt sich nicht abwählen: Mindestens einer bleibt im Stapel.</summary>
    [ObservableProperty]
    public partial bool CanToggle { get; set; } = true;

    [RelayCommand]
    private void Toggle()
    {
        if (CanToggle)
        {
            IsSelected = !IsSelected;
        }
    }

    partial void OnIsSelectedChanged(bool value) => changed(this);
}
