using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Eine Spalte der <see cref="IntervalSelection"/>, z. B. die Terzen. Es gibt entweder <paramref name="Major"/> und
/// <paramref name="Minor"/> oder <paramref name="Perfect"/>.
/// </summary>
public sealed record IntervalColumn(Choice Augmented, Choice? Major, Choice? Minor, Choice? Perfect, Choice Diminished)
{
    public IEnumerable<Choice> Choices => new[] { Augmented, Major, Minor, Perfect, Diminished }.OfType<Choice>();
}

/// <summary>
/// Die Intervalle einer Übung in einer Zeile von der Sekunde bis zur Tredezime, mit Schnellwahlen. In jeder Spalte
/// stehen die Arten übereinander: oben übermäßig, dann groß und klein (oder dazwischen rein), unten vermindert. Man
/// darf alle abwählen, um neu anzufangen; ob das reicht, entscheidet die Übung.
/// </summary>
public sealed partial class IntervalSelection : ObservableObject
{
    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Intervalle.</summary>
    internal const string NamePrefix = "exercises.interval.";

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
            Imperfect(IntervalKind.SharpSecond, IntervalKind.Second, IntervalKind.FlatSecond, IntervalKind.DoubleFlatSecond),
            Imperfect(IntervalKind.SharpThird, IntervalKind.Third, IntervalKind.FlatThird, IntervalKind.DoubleFlatThird),
            Perfect(IntervalKind.SharpFourth, IntervalKind.Fourth, IntervalKind.FlatFourth),
            Perfect(IntervalKind.SharpFifth, IntervalKind.Fifth, IntervalKind.FlatFifth),
            Imperfect(IntervalKind.SharpSixth, IntervalKind.Sixth, IntervalKind.FlatSixth, IntervalKind.DoubleFlatSixth),
            Imperfect(IntervalKind.SharpSeventh, IntervalKind.Seventh, IntervalKind.FlatSeventh, IntervalKind.DoubleFlatSeventh),
        ];
        Extensions =
        [
            Imperfect(IntervalKind.SharpNinth, IntervalKind.Ninth, IntervalKind.FlatNinth, IntervalKind.DoubleFlatNinth),
            Perfect(IntervalKind.SharpEleventh, IntervalKind.Eleventh, IntervalKind.FlatEleventh),
            Imperfect(IntervalKind.SharpThirteenth, IntervalKind.Thirteenth, IntervalKind.FlatThirteenth, IntervalKind.DoubleFlatThirteenth),
        ];
    }

    /// <summary>Die Spalten Sekunde bis Septime.</summary>
    public IReadOnlyList<IntervalColumn> Simple { get; }

    /// <summary>Die Spalten None, Undezime und Tredezime.</summary>
    public IReadOnlyList<IntervalColumn> Extensions { get; }

    /// <summary>Die gewählten Intervalle, kleinste zuerst.</summary>
    public IReadOnlyList<IntervalKind> Selected =>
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
    public void Show(IReadOnlyList<IntervalKind> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _applying = true;
        foreach (var choice in _choices)
        {
            choice.IsSelected = selected.Contains((IntervalKind)choice.Value);
        }

        _applying = false;
        ShowQuickChoices();
    }

    /// <summary>Schreibt die Namen („kleine Terz“) in der gewählten Sprache dazu.</summary>
    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        foreach (var choice in _choices)
        {
            choice.Description = Name((IntervalKind)choice.Value, translator);
        }
    }

    internal static string Name(IntervalKind kind, Translator translator) =>
        translator.Get(NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    [RelayCommand]
    private void SelectTriads() => Choose(Intervals.ForLevel(1));

    [RelayCommand]
    private void SelectSevenths() => Choose(Intervals.ForLevel(2));

    [RelayCommand]
    private void SelectOctave() => Choose(Intervals.ForLevel(3));

    [RelayCommand]
    private void SelectExtended() => Choose(Intervals.ForLevel(Intervals.MaxLevel));

    [RelayCommand]
    private void SelectAll() => Choose(Intervals.All);

    [RelayCommand]
    private void SelectNone() => Choose([]);

    private void Choose(IReadOnlyList<IntervalKind> intervals)
    {
        Show(intervals);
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
        var level = Intervals.LevelOf(Selected);
        IsTriads = level == 1;
        IsSevenths = level == 2;
        IsOctave = level == 3;
        IsExtended = level == Intervals.MaxLevel;
        IsAll = _choices.All(choice => choice.IsSelected);
    }

    private IntervalColumn Imperfect(IntervalKind augmented, IntervalKind major, IntervalKind minor, IntervalKind diminished) =>
        new(Find(augmented), Find(major), Find(minor), null, Find(diminished));

    private IntervalColumn Perfect(IntervalKind augmented, IntervalKind perfect, IntervalKind diminished) =>
        new(Find(augmented), null, null, Find(perfect), Find(diminished));

    private Choice Find(IntervalKind kind) => _choices.Single(choice => (IntervalKind)choice.Value == kind);
}
