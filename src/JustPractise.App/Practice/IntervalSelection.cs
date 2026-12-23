using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Eine Stufe der <see cref="IntervalSelection"/>, z. B. die Terzen: für Experten eine Spalte, sonst eine Zeile. Es gibt
/// entweder <paramref name="major"/> und <paramref name="minor"/> oder <paramref name="perfect"/>; die Oktave ist nur rein.
/// </summary>
/// <param name="name">unter diesem Schlüssel steht ihr Name</param>
public sealed partial class IntervalColumn(string name, Choice? augmented, Choice? major, Choice? minor, Choice? perfect, Choice? diminished)
    : ObservableObject
{
    public string Name { get; } = name;

    /// <summary>Ihr Name in der gewählten Sprache, z. B. „Terz“.</summary>
    [ObservableProperty]
    public partial string Title { get; set; } = "";

    public Choice? Augmented { get; } = augmented;

    public Choice? Major { get; } = major;

    public Choice? Minor { get; } = minor;

    public Choice? Perfect { get; } = perfect;

    public Choice? Diminished { get; } = diminished;

    public IEnumerable<Choice> Choices => new[] { Augmented, Major, Minor, Perfect, Diminished }.OfType<Choice>();
}

/// <summary>
/// Die Intervalle einer Übung mit Schnellwahlen. Einfach stehen nur die großen, kleinen und reinen bis zur Oktave da,
/// mit ihren Namen. Für Experten sind es alle bis zur Tredezime in einem kompakten Raster: In jeder Spalte stehen die
/// Arten übereinander, oben übermäßig, dann groß und klein (oder dazwischen rein), unten vermindert. Man darf alle
/// abwählen, um neu anzufangen; ob das reicht, entscheidet die Übung.
/// </summary>
public sealed partial class IntervalSelection : ObservableObject
{
    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Intervalle.</summary>
    internal const string NamePrefix = "exercises.interval.";

    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Stufen, z. B. „Terz“.</summary>
    private const string DegreePrefix = "practice.intervals.degrees.";

    private readonly Action _changed;
    private readonly IReadOnlyList<Choice> _choices;
    private bool _applying;

    /// <param name="changed">Der Übende hat etwas geändert.</param>
    public IntervalSelection(Action changed)
    {
        _changed = changed;
        _choices = [.. Intervals.All.Select(kind => new Choice(kind, OnToggled) { Label = Intervals.Symbol(kind) })];
        Simple =
        [
            Imperfect("second", IntervalKind.SharpSecond, IntervalKind.Second, IntervalKind.FlatSecond, IntervalKind.DoubleFlatSecond),
            Imperfect("third", IntervalKind.SharpThird, IntervalKind.Third, IntervalKind.FlatThird, IntervalKind.DoubleFlatThird),
            Perfect("fourth", IntervalKind.SharpFourth, IntervalKind.Fourth, IntervalKind.FlatFourth),
            Perfect("fifth", IntervalKind.SharpFifth, IntervalKind.Fifth, IntervalKind.FlatFifth),
            Imperfect("sixth", IntervalKind.SharpSixth, IntervalKind.Sixth, IntervalKind.FlatSixth, IntervalKind.DoubleFlatSixth),
            Imperfect("seventh", IntervalKind.SharpSeventh, IntervalKind.Seventh, IntervalKind.FlatSeventh, IntervalKind.DoubleFlatSeventh),
            new IntervalColumn("octave", null, null, null, Find(IntervalKind.Octave), null),
        ];
        Extensions =
        [
            Imperfect("ninth", IntervalKind.SharpNinth, IntervalKind.Ninth, IntervalKind.FlatNinth, IntervalKind.DoubleFlatNinth),
            Imperfect("tenth", IntervalKind.SharpTenth, IntervalKind.Tenth, IntervalKind.FlatTenth, IntervalKind.DoubleFlatTenth),
            Perfect("eleventh", IntervalKind.SharpEleventh, IntervalKind.Eleventh, IntervalKind.FlatEleventh),
            Perfect("twelfth", IntervalKind.SharpTwelfth, IntervalKind.Twelfth, IntervalKind.FlatTwelfth),
            Imperfect("thirteenth", IntervalKind.SharpThirteenth, IntervalKind.Thirteenth, IntervalKind.FlatThirteenth, IntervalKind.DoubleFlatThirteenth),
        ];
    }

    /// <summary>Alle Intervalle stehen zur Wahl, sonst nur die einfachen.</summary>
    [ObservableProperty]
    public partial bool IsExpert { get; private set; }

    /// <summary>Sekunde bis Oktave.</summary>
    public IReadOnlyList<IntervalColumn> Simple { get; }

    /// <summary>None bis Tredezime, nur für Experten.</summary>
    public IReadOnlyList<IntervalColumn> Extensions { get; }

    /// <summary>Die gewählten Intervalle, kleinste zuerst; was in der einfachen Auswahl nicht dasteht, zählt nicht.</summary>
    public IReadOnlyList<IntervalKind> Selected =>
        [.. _choices.Where(choice => choice.IsSelected && IsShown(choice)).Select(choice => (IntervalKind)choice.Value)];

    /// <summary>Dazu die gerade nicht sichtbaren; so sind sie noch gewählt, wenn man wieder zu „Experte“ wechselt.</summary>
    public IReadOnlyList<IntervalKind> Stored =>
        [.. _choices.Where(choice => choice.IsSelected).Select(choice => (IntervalKind)choice.Value)];

    [ObservableProperty]
    public partial bool IsTriads { get; private set; }

    [ObservableProperty]
    public partial bool IsSevenths { get; private set; }

    [ObservableProperty]
    public partial bool IsOctave { get; private set; }

    [ObservableProperty]
    public partial bool IsExtended { get; private set; }

    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    /// <summary>Zeigt diese Auswahl, ohne sie als Änderung zu melden.</summary>
    public void Show(IReadOnlyList<IntervalKind> selected, bool expert)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _applying = true;
        foreach (var choice in _choices)
        {
            choice.IsSelected = selected.Contains((IntervalKind)choice.Value);
        }

        _applying = false;
        ShowMode(expert);
    }

    /// <summary>Schreibt die Namen („kleine Terz“) in der gewählten Sprache dazu.</summary>
    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        foreach (var choice in _choices)
        {
            choice.Description = Name((IntervalKind)choice.Value, translator);
        }

        foreach (var column in Simple.Concat(Extensions))
        {
            column.Title = translator.Get(DegreePrefix + column.Name);
        }
    }

    internal static string Name(IntervalKind kind, Translator translator) =>
        translator.Get(NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    [RelayCommand]
    private void UseSimple() => Use(expert: false);

    [RelayCommand]
    private void UseExpert() => Use(expert: true);

    private void Use(bool expert)
    {
        ShowMode(expert);
        _changed();
    }

    /// <summary>Wechselt die Ansicht. Wäre in der einfachen dann nichts gewählt, sind es die Töne der Vierklänge.</summary>
    private void ShowMode(bool expert)
    {
        IsExpert = expert;
        if (!expert && Selected.Count == 0)
        {
            Set(Intervals.ForLevel(Intervals.DefaultLevel));
        }

        ShowQuickChoices();
    }

    [RelayCommand]
    private void SelectTriads() => Choose(Intervals.ForLevel(1));

    [RelayCommand]
    private void SelectSevenths() => Choose(Intervals.ForLevel(2));

    [RelayCommand]
    private void SelectOctave() => Choose(WithOctave(3));

    [RelayCommand]
    private void SelectExtended() => Choose(WithOctave(Intervals.MaxLevel));

    [RelayCommand]
    private void SelectAll() => Choose(Intervals.All);

    [RelayCommand]
    private void SelectNone() => Choose([]);

    private void Choose(IReadOnlyList<IntervalKind> intervals)
    {
        Set(intervals);
        ShowQuickChoices();
        _changed();
    }

    /// <summary>Wählt genau diese; was nicht dasteht, bleibt, wie es ist.</summary>
    private void Set(IReadOnlyList<IntervalKind> intervals)
    {
        _applying = true;
        foreach (var choice in _choices.Where(IsShown))
        {
            choice.IsSelected = intervals.Contains((IntervalKind)choice.Value);
        }

        _applying = false;
    }

    private bool IsShown(Choice choice) => IsExpert || Intervals.Simple.Contains((IntervalKind)choice.Value);

    private static IReadOnlyList<IntervalKind> WithOctave(int level) => [.. Intervals.ForLevel(level), IntervalKind.Octave];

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
        var level = Intervals.LevelOf(selected);
        IsTriads = level == 1;
        IsSevenths = level == 2;
        IsOctave = selected.SetEquals(WithOctave(3));
        IsExtended = selected.SetEquals(WithOctave(Intervals.MaxLevel));
        IsAll = _choices.Where(IsShown).All(choice => choice.IsSelected);
    }

    private IntervalColumn Imperfect(string name, IntervalKind augmented, IntervalKind major, IntervalKind minor, IntervalKind diminished) =>
        new(name, Find(augmented), Find(major), Find(minor), null, Find(diminished));

    private IntervalColumn Perfect(string name, IntervalKind augmented, IntervalKind perfect, IntervalKind diminished) =>
        new(name, Find(augmented), null, null, Find(perfect), Find(diminished));

    private Choice Find(IntervalKind kind) => _choices.Single(choice => (IntervalKind)choice.Value == kind);
}
