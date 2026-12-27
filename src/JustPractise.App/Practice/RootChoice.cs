using System.ComponentModel;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;

namespace JustPractise.App.Practice;

/// <summary>Der Grundton einer Übung, der erste Schritt ihrer Einstellungen: einer oder mehrere, im Quintenzirkel gewählt.</summary>
public sealed class RootChoice
{
    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Action _shown;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    /// <param name="chosen">Der Übende hat etwas geändert; das ist zu speichern.</param>
    /// <param name="shown">F♯ heißt jetzt G♭ oder umgekehrt; zu speichern ist nichts.</param>
    public RootChoice(Translator translator, RootGeneratorViewModel rootGenerator, Action chosen, Action shown)
    {
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _translator = translator;
        _rootGenerator = rootGenerator;
        _shown = shown;
        Circle = new KeySelection(chosen);
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        Describe();
    }

    public KeySelection Circle { get; }

    /// <summary>Die gewählten Grundtöne in der Reihenfolge des Quintenzirkels.</summary>
    public IReadOnlyList<int> Selected => Circle.Selected;

    /// <summary>Was fehlt, wenn keiner gewählt ist.</summary>
    public string MissingText => Selected.Count > 0 ? "" : _translator.Get("practice.roots.none");

    /// <summary>Kurz, was gilt, z. B. „C, G“ oder „5 Grundtöne“.</summary>
    public string Summary => Selected switch
    {
        { Count: var count } when count == KeyDeck.Circle.Count => _translator.Get("practice.roots.all"),
        { Count: > NamesInSummary and var count } => _translator.Format("practice.roots.count", new Dictionary<string, object?> { ["count"] = count }),
        var roots => string.Join(", ", roots.Select(root => KeyName.Display(root, _rootGenerator.FlatSixth, _translator.NoteNaming))),
    };

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(RootSelection roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        Circle.Show(roots.EffectiveKeys);
    }

    /// <summary>Was zu speichern ist; eine leere Auswahl wird es nicht.</summary>
    public RootSelection Store(RootSelection roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        return Selected is { Count: > 0 } keys ? roots.WithKeys(keys) : roots;
    }

    /// <summary>Beschriftet den Quintenzirkel in der gewählten Schreibweise.</summary>
    public void Describe() => Circle.Label(_rootGenerator.FlatSixth, _translator.NoteNaming);

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Describe();
            _shown();
        }
    }
}
