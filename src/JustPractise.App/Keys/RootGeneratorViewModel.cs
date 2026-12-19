using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;
using JustPractise.App.Shell;
using JustPractise.Core.Tools;

namespace JustPractise.App.Keys;

/// <summary>
/// Der Grundton-Generator: ein gemischter Stapel mit den gewählten Grundtönen aus dem Quintenzirkel. Man zieht die
/// oberste Karte und übt damit, so lange man will; ist der Stapel leer, wird neu gemischt. Stapel und offene Karte
/// stehen in den App-Einstellungen und überstehen so jeden Neustart.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class RootGeneratorViewModel : ObservableObject, ITool
{
    /// <summary>So viele Karten zeigt der restliche Stapel höchstens unter der offenen.</summary>
    public const int MaxLayers = 3;

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly Random _random;
    private KeyDeck _deck;
    private bool _applying;

    public RootGeneratorViewModel(DataFileKeeper<AppSettings> settings, Translator translator, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        _settings = settings;
        _translator = translator;
        _random = random ?? Random.Shared;
        _deck = settings.Value.RootGenerator.ToDeck();
        FlatSixth = settings.Value.RootGenerator.EffectiveFlatSixth;
        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, OnKeyToggled))];
        translator.PropertyChanged += OnTranslatorChanged;
        Show();
    }

    /// <summary>Die zwölf Töne im Quintenzirkel zum An- und Abwählen.</summary>
    public IReadOnlyList<KeyChoice> Keys { get; }

    /// <summary>Es liegt eine Karte offen; sonst ist der Stapel verdeckt, ganz am Anfang und nach jedem Mischen.</summary>
    [ObservableProperty]
    public partial bool HasCard { get; private set; }

    /// <summary>Der Ton auf der offenen Karte, z. B. „E♭“.</summary>
    [ObservableProperty]
    public partial string CardText { get; private set; } = "";

    /// <summary>Die wievielte Karte von allen gewählten offen liegt, z. B. „3 / 8“.</summary>
    [ObservableProperty]
    public partial string ProgressText { get; private set; } = "";

    /// <summary>Dasselbe ausgeschrieben, z. B. „Karte 3 von 8“; in der vorherigen Runde steht das dabei.</summary>
    [ObservableProperty]
    public partial string PositionText { get; private set; } = "";

    /// <summary>Der Fortschritt von 0 bis 1 für den kleinen Balken.</summary>
    [ObservableProperty]
    public partial double Progress { get; private set; }

    /// <summary>Wie viele Karten der restliche Stapel unter der offenen zeigt, 0 bis <see cref="MaxLayers"/>; er wird dünner.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsLayer1), nameof(ShowsLayer2), nameof(ShowsLayer3))]
    public partial int Layers { get; private set; }

    public bool ShowsLayer1 => Layers >= 1;

    public bool ShowsLayer2 => Layers >= 2;

    public bool ShowsLayer3 => Layers >= 3;

    /// <summary>Schnellwahl „bis 1 Vorzeichen“ ist gerade die Auswahl.</summary>
    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    /// <summary>G♭ statt F♯.</summary>
    [ObservableProperty]
    public partial bool FlatSixth { get; set; }

    /// <summary>Der Stapel, wie er gerade liegt.</summary>
    public KeyDeck Deck => _deck;

    /// <summary>Zieht die nächste Karte (Taste K, ein Tipp auf den Stapel oder „Nächste Karte“).</summary>
    [RelayCommand]
    public void Draw() => Apply(_deck.Draw(_random));

    /// <summary>Zurück zur vorigen Karte, bis an den Anfang der vorherigen Runde.</summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back() => Apply(_deck.Back());

    private bool CanGoBack => _deck.CanGoBack;

    [RelayCommand]
    private void UseSharpSixth() => FlatSixth = false;

    [RelayCommand]
    private void UseFlatSixth() => FlatSixth = true;

    [RelayCommand]
    private void SelectUpToOne() => Apply(_deck.WithSelection(KeyDeck.UpToOneAccidental, _random));

    [RelayCommand]
    private void SelectUpToThree() => Apply(_deck.WithSelection(KeyDeck.UpToThreeAccidentals, _random));

    [RelayCommand]
    private void SelectAll() => Apply(_deck.WithSelection(KeyDeck.Circle, _random));

    partial void OnFlatSixthChanged(bool value)
    {
        if (Keys is null)
        {
            return; // noch im Konstruktor
        }

        _settings.Update(settings =>
        {
            var key = settings.RootGenerator.WithFlatSixth(value);
            return key == settings.RootGenerator ? settings : settings with { RootGenerator = key };
        });
        Show();
    }

    private void OnKeyToggled(KeyChoice choice)
    {
        if (_applying)
        {
            return;
        }

        Apply(_deck.WithSelection(Keys.Where(key => key.IsSelected).Select(key => key.Key), _random));
    }

    private void Apply(KeyDeck deck)
    {
        _deck = deck;
        _settings.Update(settings =>
        {
            var key = settings.RootGenerator.WithDeck(deck);
            return key == settings.RootGenerator ? settings : settings with { RootGenerator = key };
        });
        Show();
    }

    private void Show()
    {
        var naming = _translator.NoteNaming;
        HasCard = _deck.Current is not null;
        CardText = _deck.Current is { } current ? KeyName.Display(current, FlatSixth, naming) : "";
        ProgressText = string.Create(CultureInfo.InvariantCulture, $"{_deck.Position} / {_deck.Total}");
        PositionText = _translator.Format(
            _deck.IsFreshlyShuffled ? "rootGenerator.freshPosition"
                : !HasCard ? "rootGenerator.noPosition"
                : _deck.IsInPreviousRound ? "rootGenerator.previousPosition" : "rootGenerator.position",
            new Dictionary<string, object?> { ["position"] = _deck.Position, ["total"] = _deck.Total });
        BackCommand.NotifyCanExecuteChanged();
        Progress = (double)_deck.Position / _deck.Total;
        Layers = Math.Clamp((int)Math.Ceiling((double)_deck.Deck.Count * MaxLayers / Math.Max(1, _deck.Total - 1)), 0, MaxLayers);

        var selected = _deck.Selected;
        IsUpToOne = Matches(KeyDeck.UpToOneAccidental);
        IsUpToThree = Matches(KeyDeck.UpToThreeAccidentals);
        IsAll = selected.Count == KeyDeck.Circle.Count;

        _applying = true;
        foreach (var choice in Keys)
        {
            choice.Label = KeyName.Display(choice.Key, FlatSixth, naming);
            choice.Signature = Signature(choice.Position);
            choice.IsSelected = selected.Contains(choice.Key);
            choice.IsCurrent = choice.Key == _deck.Current;
            choice.CanToggle = !(choice.IsSelected && selected.Count == 1);
        }

        _applying = false;
    }

    /// <summary>Die Vorzeichen der Dur-Tonart, z. B. „3♯“.</summary>
    private string Signature(int position) => position switch
    {
        0 => "",
        < 6 => $"{position}♯",
        6 => FlatSixth ? "6♭" : "6♯",
        _ => $"{KeyDeck.Circle.Count - position}♭",
    };

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Show();
        }
    }

    private bool Matches(IReadOnlyList<int> keys) => _deck.Selected.Count == keys.Count && keys.All(_deck.Selected.Contains);

    ToolKind ITool.Kind => ToolKind.RootGenerator;

    void ITool.Trigger() => Draw();
}
