using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.Core.Keys;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Tonarten einer Übung im Quintenzirkel, mit Schnellwahlen. Man darf alle abwählen, um neu anzufangen; ob das
/// reicht, entscheidet die Übung.
/// </summary>
public sealed partial class KeySelection : ObservableObject
{
    private readonly Action _changed;
    private bool _applying;

    /// <param name="changed">Der Übende hat etwas geändert.</param>
    public KeySelection(Action changed)
    {
        _changed = changed;
        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, _ => OnToggled()))];
    }

    public IReadOnlyList<KeyChoice> Keys { get; }

    /// <summary>Die gewählten Tonarten in der Reihenfolge des Quintenzirkels.</summary>
    public IReadOnlyList<int> Selected => [.. Keys.Where(key => key.IsSelected).Select(key => key.Key)];

    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    /// <summary>Zeigt diese Auswahl, ohne sie als Änderung zu melden.</summary>
    public void Show(IReadOnlyList<int> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _applying = true;
        foreach (var key in Keys)
        {
            key.IsSelected = selected.Contains(key.Key);
        }

        _applying = false;
        ShowQuickChoices();
    }

    /// <summary>Beschriftet die Felder in der gewählten Schreibweise.</summary>
    public void Label(bool flatSixth, NoteNaming naming)
    {
        foreach (var key in Keys)
        {
            key.Label = KeyName.Display(key.Key, flatSixth, naming);
        }
    }

    [RelayCommand]
    private void SelectUpToOne() => Choose(KeyDeck.UpToOneAccidental);

    [RelayCommand]
    private void SelectUpToThree() => Choose(KeyDeck.UpToThreeAccidentals);

    [RelayCommand]
    private void SelectAll() => Choose(KeyDeck.Circle);

    [RelayCommand]
    private void SelectNone() => Choose([]);

    private void Choose(IReadOnlyList<int> keys)
    {
        Show(keys);
        _changed();
    }

    private void OnToggled()
    {
        if (!_applying)
        {
            ShowQuickChoices();
            _changed();
        }
    }

    private void ShowQuickChoices()
    {
        var selected = Selected.ToHashSet();
        IsUpToOne = selected.SetEquals(KeyDeck.UpToOneAccidental);
        IsUpToThree = selected.SetEquals(KeyDeck.UpToThreeAccidentals);
        IsAll = selected.Count == KeyDeck.Circle.Count;
    }
}
