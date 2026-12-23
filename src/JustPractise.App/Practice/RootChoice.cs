using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;

namespace JustPractise.App.Practice;

/// <summary>
/// Der Grundton einer Übung, der erste Schritt ihrer Einstellungen: voreingestellt der Ton der offenen Karte des
/// Grundton-Generators, sonst einer oder mehrere, im Quintenzirkel selbst gewählt.
/// </summary>
public sealed partial class RootChoice : ObservableObject
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Action _chosen;
    private readonly Action _shown;
    private bool _applying;
    private bool _running;
    private int? _card;

    /// <param name="rootGenerator">seine offene Karte ist voreingestellt; er sagt auch, ob es F♯ oder G♭ heißt</param>
    /// <param name="chosen">Der Übende hat etwas geändert; das ist zu speichern.</param>
    /// <param name="shown">Es liegt eine andere Karte offen, oder F♯ heißt jetzt G♭; zu speichern ist nichts.</param>
    public RootChoice(Translator translator, RootGeneratorViewModel rootGenerator, Action chosen, Action shown)
    {
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _translator = translator;
        _rootGenerator = rootGenerator;
        _chosen = chosen;
        _shown = shown;
        _card = rootGenerator.Deck.Current;
        Circle = new KeySelection(chosen);
        Sources = [new OptionChoice(0, _ => UsesRootGenerator = true), new OptionChoice(1, _ => UsesRootGenerator = false)];
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        Describe();
    }

    /// <summary>Der Grundton kommt vom Grundton-Generator; sonst gilt <see cref="Circle"/>.</summary>
    [ObservableProperty]
    public partial bool UsesRootGenerator { get; set; } = true;

    /// <summary>Die beiden Möglichkeiten dafür: Grundton-Generator oder selbst auswählen.</summary>
    public IReadOnlyList<OptionChoice> Sources { get; }

    /// <summary>Der Ton auf der offenen Karte, z. B. „E♭“; leer, wenn keine offen liegt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCard))]
    public partial string CardText { get; private set; } = "";

    public bool HasCard => CardText.Length > 0;

    /// <summary>Die selbst gewählten Grundtöne.</summary>
    public KeySelection Circle { get; }

    /// <summary>Die Grundtöne, die gelten; keiner, wenn keine Karte offen liegt oder keiner gewählt ist.</summary>
    public IReadOnlyList<int> Selected => !UsesRootGenerator ? Circle.Selected : _card is { } card ? [card] : [];

    /// <summary>Was fehlt, wenn es keinen Grundton gibt.</summary>
    public string MissingText => Selected.Count > 0 ? "" : _translator.Get(UsesRootGenerator ? "practice.roots.noCard" : "practice.roots.none");

    /// <summary>Kurz, was gilt, z. B. „C, G“ oder „5 Grundtöne“.</summary>
    public string Summary => Selected switch
    {
        { Count: var count } when count == KeyDeck.Circle.Count => _translator.Get("practice.roots.all"),
        { Count: > NamesInSummary and var count } => _translator.Format("practice.roots.count", new Dictionary<string, object?> { ["count"] = count }),
        var roots => string.Join(", ", roots.Select(Name)),
    };

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(RootSelection roots, bool own)
    {
        ArgumentNullException.ThrowIfNull(roots);
        _applying = true;
        Circle.Show(roots.EffectiveKeys);
        UsesRootGenerator = !own;
        _applying = false;
        Describe();
    }

    /// <summary>Was zu speichern ist; eine leere Auswahl im Quintenzirkel wird es nicht.</summary>
    public RootSelection Store(RootSelection roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        return Circle.Selected is { Count: > 0 } keys ? roots.WithKeys(keys) : roots;
    }

    /// <summary>Während die Übung läuft, gilt die Karte vom Anfang weiter; danach die, die dann offen liegt.</summary>
    public void SetRunning(bool running)
    {
        _running = running;
        TakeCard();
    }

    /// <summary>Beschriftet alles in der gewählten Sprache und Schreibweise.</summary>
    public void Describe()
    {
        Circle.Label(_rootGenerator.FlatSixth, _translator.NoteNaming);
        CardText = _card is { } card ? Name(card) : "";
        foreach (var source in Sources)
        {
            var name = source.Value == 0 ? "fromGenerator" : "own";
            source.Title = _translator.Get($"practice.roots.{name}");
            source.Description = _translator.Get($"practice.roots.{name}Text");
            source.IsSelected = (source.Value == 0) == UsesRootGenerator;
        }
    }

    /// <summary>Zieht eine Karte, wenn keine offen liegt.</summary>
    [RelayCommand]
    private void DrawCard()
    {
        if (!HasCard)
        {
            _rootGenerator.Draw();
        }
    }

    partial void OnUsesRootGeneratorChanged(bool value)
    {
        if (!_applying)
        {
            Describe();
            _chosen();
        }
    }

    private void TakeCard()
    {
        if (!_running && _card != _rootGenerator.Deck.Current)
        {
            _card = _rootGenerator.Deck.Current;
            Describe();
            _shown();
        }
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Describe();
            _shown();
        }
        else if (e.PropertyName is nameof(RootGeneratorViewModel.CardText) or nameof(RootGeneratorViewModel.HasCard))
        {
            TakeCard();
        }
    }

    private string Name(int root) => KeyName.Display(root, _rootGenerator.FlatSixth, _translator.NoteNaming);
}
