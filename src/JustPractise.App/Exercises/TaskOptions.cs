using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;

namespace JustPractise.App.Exercises;

/// <summary>
/// Die Einstellungen einer Übung mit gestellten Aufgaben, gleich für Intervalle und Akkorde: Grundton, Stufe, was
/// gefragt wird, Klaviertastatur und Grundton von selbst. Jede Änderung gilt sofort und bringt eine neue Aufgabe,
/// außer sie hält nur fest, was dasteht.
/// </summary>
public sealed partial class TaskOptions : ObservableObject
{
    private readonly ITaskStore _store;
    private readonly Translator _translator;
    private readonly string _prefix;
    private readonly Func<Enum, string> _label;
    private readonly Action _next;
    private bool _applying;

    /// <param name="prefix">wo die Texte der Übung stehen, z. B. <c>exercises.intervals</c></param>
    /// <param name="kinds">alles, was gefragt werden kann</param>
    /// <param name="label">wie es auf dem Knopf heißt</param>
    /// <param name="root">der Grundton der jetzigen Aufgabe</param>
    /// <param name="next">stellt eine neue Aufgabe</param>
    public TaskOptions(
        ITaskStore store,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        string prefix,
        IEnumerable<Enum> kinds,
        IEnumerable<int> levels,
        Func<Enum, string> label,
        Func<int> root,
        Action next)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(sound);
        _store = store;
        _translator = translator;
        _prefix = prefix;
        _label = label;
        _next = next;
        Sound = sound;
        Kinds = [.. kinds.Select(kind => new Choice(kind, OnKindsChanged))];
        Levels = [.. levels.Select(level => new LevelChoice(level))];
        Roots = new RootPicker(rootGenerator, () => store.Roots, (change, keep) => Apply(store.ChangeRoots(change), keep), root, () => translator.NoteNaming);
        Show();
    }

    /// <summary>Lautstärke, Lage und Ausgabe der Töne; gemeinsam für alle Übungen.</summary>
    public ExerciseSound Sound { get; }

    /// <summary>Woher der Grundton kommt.</summary>
    public RootPicker Roots { get; }

    /// <summary>Was gefragt wird, z. B. die Intervalle.</summary>
    public IReadOnlyList<Choice> Kinds { get; }

    public IReadOnlyList<LevelChoice> Levels { get; }

    /// <summary>Was die gewählte Stufe bringt; bei einer eigenen Auswahl ein Hinweis darauf.</summary>
    [ObservableProperty]
    public partial string LevelText { get; private set; } = "";

    [ObservableProperty]
    public partial bool ShowsKeyboard { get; private set; }

    /// <summary>Der Grundton klingt bei jeder neuen Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool PlaysRoot { get; private set; }

    /// <summary>Die Einstellungen stehen anstelle der Aufgabe.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Zeigt, was gespeichert ist, in der jetzigen Sprache.</summary>
    public void Show()
    {
        var kinds = _store.Kinds;
        var level = _store.Level;
        _applying = true;
        foreach (var choice in Kinds)
        {
            choice.Label = _label(choice.Value);
            choice.IsSelected = kinds.Contains(choice.Value);
            choice.CanToggle = !(choice.IsSelected && kinds.Count == 1);
        }

        foreach (var choice in Levels)
        {
            choice.IsSelected = choice.Level == level;
        }

        _applying = false;

        Roots.Show();
        LevelText = _translator.Get(level is { } chosen ? $"{_prefix}.level.{chosen}" : $"{_prefix}.ownChoice");
        ShowsKeyboard = _store.ShowsKeyboard;
        PlaysRoot = _store.PlaysRoot;
    }

    [RelayCommand]
    private void SelectLevel(LevelChoice? choice)
    {
        if (choice is not null)
        {
            Apply(_store.ChangeLevel(choice.Level));
        }
    }

    [RelayCommand]
    private void ShowKeyboard() => Apply(_store.ChangeKeyboard(true), keepTask: true);

    [RelayCommand]
    private void HideKeyboard() => Apply(_store.ChangeKeyboard(false), keepTask: true);

    [RelayCommand]
    private void UsePlayRoot() => Apply(_store.ChangePlayRoot(true), keepTask: true);

    [RelayCommand]
    private void UseNoPlayRoot() => Apply(_store.ChangePlayRoot(false), keepTask: true);

    partial void OnIsOpenChanged(bool value)
    {
        if (value)
        {
            Sound.ShowOutputs();
        }
    }

    private void OnKindsChanged()
    {
        if (_applying || Kinds is null || Levels is null)
        {
            return;
        }

        Apply(_store.ChangeKinds(Kinds.Where(choice => choice.IsSelected).Select(choice => choice.Value)));
        Show();
    }

    private void Apply(bool changed, bool keepTask = false)
    {
        if (!changed)
        {
            return;
        }

        Show();
        if (!keepTask)
        {
            _next();
        }
    }
}
