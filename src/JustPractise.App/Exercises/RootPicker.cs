using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die Wahl des Grundtons in den Einstellungen von Intervall- und Akkordübung: zufällig aus einer Auswahl, fest oder
/// von der Tonart der Woche. Sie liest und ändert die Einstellungen der Übung, zu der sie gehört.
/// </summary>
public sealed partial class RootPicker : ObservableObject
{
    private readonly KeyOfTheWeekViewModel _keyOfTheWeek;
    private readonly Func<RootSelection> _read;
    private readonly Action<Func<RootSelection, RootSelection>, bool> _change;
    private readonly Func<int> _current;
    private readonly Func<NoteNaming> _naming;
    private bool _applying;

    /// <param name="change">ändert die Einstellung; der zweite Wert sagt, ob die jetzige Aufgabe stehen bleibt</param>
    /// <param name="current">der Grundton der jetzigen Aufgabe; „fest“ hält ihn fest</param>
    public RootPicker(
        KeyOfTheWeekViewModel keyOfTheWeek,
        Func<RootSelection> read,
        Action<Func<RootSelection, RootSelection>, bool> change,
        Func<int> current,
        Func<NoteNaming> naming)
    {
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        _keyOfTheWeek = keyOfTheWeek;
        _read = read;
        _change = change;
        _current = current;
        _naming = naming;
        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, _ => OnKeysChanged()))];
        FixedRoots = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, OnFixedRootChanged))];
        keyOfTheWeek.PropertyChanged += OnKeyOfTheWeekChanged;
        Show();
    }

    /// <summary>Die Grundtöne, aus denen zufällig gezogen wird.</summary>
    public IReadOnlyList<KeyChoice> Keys { get; }

    /// <summary>Die Grundtöne zur festen Wahl; genau einer ist gewählt.</summary>
    public IReadOnlyList<KeyChoice> FixedRoots { get; }

    [ObservableProperty]
    public partial bool IsRandomRoot { get; private set; }

    [ObservableProperty]
    public partial bool IsFixedRoot { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoCardHint))]
    public partial bool IsKeyOfTheWeekRoot { get; private set; }

    public bool ShowsNoCardHint => IsKeyOfTheWeekRoot && _keyOfTheWeek.Deck.Current is null;

    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAllKeys { get; private set; }

    /// <summary>Zeigt, was gespeichert ist, mit den Tonnamen der jetzigen Sprache.</summary>
    public void Show()
    {
        var roots = _read();
        var keys = roots.EffectiveKeys;
        var fixedRoot = roots.FixedRoot;
        _applying = true;
        foreach (var choice in Keys)
        {
            choice.Label = KeyName.Display(choice.Key, _keyOfTheWeek.FlatSixth, _naming());
            choice.IsSelected = keys.Contains(choice.Key);
            choice.CanToggle = !(choice.IsSelected && keys.Count == 1);
        }

        foreach (var choice in FixedRoots)
        {
            choice.Label = KeyName.Display(choice.Key, _keyOfTheWeek.FlatSixth, _naming());
            choice.IsSelected = choice.Key == fixedRoot;
            choice.CanToggle = !choice.IsSelected;
        }

        _applying = false;

        IsRandomRoot = fixedRoot is null && !roots.UsesKeyOfTheWeek;
        IsFixedRoot = fixedRoot is not null;
        IsKeyOfTheWeekRoot = roots.UsesKeyOfTheWeek;
        IsUpToOne = SameKeys(keys, KeyDeck.UpToOneAccidental);
        IsUpToThree = SameKeys(keys, KeyDeck.UpToThreeAccidentals);
        IsAllKeys = keys.Count == KeyDeck.Circle.Count;
    }

    [RelayCommand]
    private void UseRandomRoot() => _change(roots => roots.WithRandomRoot(), false);

    [RelayCommand]
    private void UseFixedRoot() => _change(roots => roots.WithFixedRoot(_current(), _keyOfTheWeek.FlatSixth), true);

    [RelayCommand]
    private void UseKeyOfTheWeekRoot() => _change(roots => roots.WithKeyOfTheWeekRoot(), false);

    [RelayCommand]
    private void SelectUpToOne() => _change(roots => roots.WithKeys(KeyDeck.UpToOneAccidental), false);

    [RelayCommand]
    private void SelectUpToThree() => _change(roots => roots.WithKeys(KeyDeck.UpToThreeAccidentals), false);

    [RelayCommand]
    private void SelectAllKeys() => _change(roots => roots.WithKeys(KeyDeck.Circle), false);

    private void OnKeysChanged()
    {
        if (_applying || Keys is null)
        {
            return;
        }

        _change(roots => roots.WithKeys(Keys.Where(key => key.IsSelected).Select(key => key.Key)), false);
        Show();
    }

    private void OnFixedRootChanged(KeyChoice choice)
    {
        if (_applying || !choice.IsSelected)
        {
            return;
        }

        _change(roots => roots.WithFixedRoot(choice.Key, _keyOfTheWeek.FlatSixth), false);
        Show();
    }

    private void OnKeyOfTheWeekChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyOfTheWeekViewModel.CardText))
        {
            OnPropertyChanged(nameof(ShowsNoCardHint));
        }
    }

    private static bool SameKeys(IReadOnlyList<int> keys, IReadOnlyList<int> other) =>
        keys.Count == other.Count && other.All(keys.Contains);
}
