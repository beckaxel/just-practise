using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Akkorde einer Übung in zwei Gruppen, Dreiklänge und Vierklänge, mit Schnellwahlen. Man darf alle abwählen, um
/// neu anzufangen; ob das reicht, entscheidet die Übung.
/// </summary>
public sealed partial class ChordSelection : ObservableObject
{
    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Akkorde.</summary>
    internal const string NamePrefix = "exercises.chord.";

    /// <summary>Die Vierklänge, die man zuerst lernt.</summary>
    private static readonly ChordKind[] BasicSevenths = [ChordKind.MajorSeventh, ChordKind.DominantSeventh, ChordKind.MinorSeventh];

    private static readonly ChordKind[] MajorMinor = [ChordKind.Major, ChordKind.Minor];

    private readonly Action _changed;
    private readonly IReadOnlyList<Choice> _choices;
    private bool _applying;

    /// <param name="changed">Der Übende hat etwas geändert.</param>
    public ChordSelection(Action changed)
    {
        _changed = changed;
        _choices = [.. Chords.All.Select(kind => new Choice(kind, OnToggled))];
        Triads = [.. _choices.Where(choice => Chords.Steps((ChordKind)choice.Value).Count == 3)];
        Sevenths = [.. _choices.Where(choice => Chords.Steps((ChordKind)choice.Value).Count == 4)];
    }

    public IReadOnlyList<Choice> Triads { get; }

    public IReadOnlyList<Choice> Sevenths { get; }

    /// <summary>Die gewählten Akkorde in der Reihenfolge der Einstellungen.</summary>
    public IReadOnlyList<ChordKind> Selected =>
        [.. _choices.Where(choice => choice.IsSelected).Select(choice => (ChordKind)choice.Value)];

    [ObservableProperty]
    public partial bool IsMajorMinor { get; private set; }

    [ObservableProperty]
    public partial bool IsBasicSevenths { get; private set; }

    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    /// <summary>Zeigt diese Auswahl, ohne sie als Änderung zu melden.</summary>
    public void Show(IReadOnlyList<ChordKind> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _applying = true;
        foreach (var choice in _choices)
        {
            choice.IsSelected = selected.Contains((ChordKind)choice.Value);
        }

        _applying = false;
        ShowQuickChoices();
    }

    /// <summary>Beschriftet die Akkorde: der Grundton C, dessen Symbol die Ansicht ergänzt, und der Name in der gewählten Sprache.</summary>
    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        foreach (var choice in _choices)
        {
            var kind = (ChordKind)choice.Value;
            choice.Label = new SpelledNote(0, 0).Name(translator.NoteNaming);
            choice.Description = Name(kind, translator);
        }
    }

    internal static string Name(ChordKind kind, Translator translator) =>
        translator.Get(NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    [RelayCommand]
    private void SelectMajorMinor() => Choose(MajorMinor);

    [RelayCommand]
    private void SelectBasicSevenths() => Choose(BasicSevenths);

    [RelayCommand]
    private void SelectAll() => Choose(Chords.All);

    [RelayCommand]
    private void SelectNone() => Choose([]);

    private void Choose(IReadOnlyList<ChordKind> chords)
    {
        Show(chords);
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
        var selected = Selected;
        IsMajorMinor = selected.SequenceEqual(MajorMinor);
        IsBasicSevenths = selected.SequenceEqual(BasicSevenths);
        IsAll = selected.Count == _choices.Count;
    }
}
