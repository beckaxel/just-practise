using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Tonleitern einer Übung mit Schnellwahlen. Einfach stehen nur Dur, Moll, Pentatonik und Blues da, für Experten alle
/// in Gruppen zum Auf- und Zuklappen. Man darf alle abwählen, um neu anzufangen; ob das reicht, entscheidet die Übung.
/// </summary>
public sealed partial class ScaleSelection : ObservableObject
{
    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Tonleitern.</summary>
    internal const string NamePrefix = "exercises.scale.";

    private const string ModesGroup = "modes";

    /// <summary>Wie Dur und Moll (natürlich) als Kirchentonleitern heißen.</summary>
    private static readonly Dictionary<ScaleKind, string> ModeNames = new()
    {
        [ScaleKind.Major] = "ionian",
        [ScaleKind.NaturalMinor] = "aeolian",
    };

    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Action _changed;
    private bool _applying;

    /// <param name="memory">merkt sich, welche Gruppen offen sind</param>
    /// <param name="changed">Der Übende hat etwas geändert.</param>
    public ScaleSelection(DataFileKeeper<DeviceMemory> memory, Action changed)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        _changed = changed;
        Choices = [.. ScaleKinds.All.Select(kind => new Choice(kind, OnToggled))];
        Groups =
        [
            Group("majorAndMinor", ScaleKinds.MajorAndMinor),
            Group("pentatonicAndBlues", ScaleKinds.PentatonicAndBlues),
            Group(ModesGroup, ScaleKinds.Modes),
            Group("jazzAndSymmetric", ScaleKinds.JazzAndSymmetric),
        ];
        SimpleGroups = [.. Groups.Take(2)];
    }

    /// <summary>Alle Tonleitern stehen zur Wahl, sonst nur die einfachen.</summary>
    [ObservableProperty]
    public partial bool IsExpert { get; private set; }

    /// <summary>Alle Tonleitern, jede einmal; Ionisch und Äolisch sind nur andere Namen für Dur und Moll.</summary>
    public IReadOnlyList<Choice> Choices { get; }

    /// <summary>Alle Gruppen, für Experten.</summary>
    public IReadOnlyList<ChoiceGroup> Groups { get; }

    /// <summary>Die Gruppen der einfachen Auswahl; sie stehen dort immer offen.</summary>
    public IReadOnlyList<ChoiceGroup> SimpleGroups { get; }

    /// <summary>Die gewählten Tonleitern; was in der einfachen Auswahl nicht dasteht, zählt nicht.</summary>
    public IReadOnlyList<ScaleKind> Selected =>
        [.. Choices.Where(choice => choice.IsSelected && IsShown(choice)).Select(choice => (ScaleKind)choice.Value)];

    /// <summary>Dazu die gerade nicht sichtbaren; so sind sie noch gewählt, wenn man wieder zu „Experte“ wechselt.</summary>
    public IReadOnlyList<ScaleKind> Stored =>
        [.. Choices.Where(choice => choice.IsSelected).Select(choice => (ScaleKind)choice.Value)];

    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    /// <summary>Zeigt diese Auswahl, ohne sie als Änderung zu melden.</summary>
    public void Show(IReadOnlyList<ScaleKind> selected, bool expert)
    {
        ArgumentNullException.ThrowIfNull(selected);
        _applying = true;
        foreach (var choice in Choices)
        {
            choice.IsSelected = selected.Contains((ScaleKind)choice.Value);
        }

        _applying = false;
        ShowMode(expert);
    }

    /// <summary>Beschriftet alles in der gewählten Sprache.</summary>
    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        foreach (var choice in Choices)
        {
            choice.Label = Name((ScaleKind)choice.Value, translator);
        }

        foreach (var choice in Groups.SelectMany(group => group.Choices).Except(Choices))
        {
            choice.Label = translator.Get($"practice.scales.mode.{ModeNames[(ScaleKind)choice.Value]}");
        }

        foreach (var group in Groups)
        {
            group.Header.Title = translator.Get($"practice.scales.group.{group.Name}");
        }

        ShowSelection();
    }

    internal static string Name(ScaleKind kind, Translator translator) =>
        translator.Get(NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    [RelayCommand]
    private void UseSimple() => Use(expert: false);

    [RelayCommand]
    private void UseExpert() => Use(expert: true);

    [RelayCommand]
    private void SelectAll() => Choose(ScaleKinds.All);

    [RelayCommand]
    private void SelectNone() => Choose([]);

    private void Use(bool expert)
    {
        ShowMode(expert);
        _changed();
    }

    /// <summary>Wechselt die Ansicht. Wäre in der einfachen dann nichts gewählt, sind es Dur und die drei Moll.</summary>
    private void ShowMode(bool expert)
    {
        IsExpert = expert;
        if (!expert && Selected.Count == 0)
        {
            Set(ScaleKinds.Default);
        }

        ShowSelection();
    }

    private void Choose(IReadOnlyList<ScaleKind> kinds)
    {
        Set(kinds);
        ShowSelection();
        _changed();
    }

    /// <summary>Wählt genau diese; was nicht dasteht, bleibt, wie es ist.</summary>
    private void Set(IReadOnlyList<ScaleKind> kinds)
    {
        _applying = true;
        foreach (var choice in Choices.Where(IsShown))
        {
            choice.IsSelected = kinds.Contains((ScaleKind)choice.Value);
        }

        _applying = false;
    }

    private bool IsShown(Choice choice) => IsExpert || ScaleKinds.Simple.Contains((ScaleKind)choice.Value);

    private void OnToggled()
    {
        if (!_applying)
        {
            ShowSelection();
            _changed();
        }
    }

    private void ShowSelection()
    {
        IsAll = Choices.Where(IsShown).All(choice => choice.IsSelected);
        foreach (var group in Groups)
        {
            group.ShowSelection();
        }
    }

    /// <summary>Ab Werk sind nur Dur und Moll offen.</summary>
    private ChoiceGroup Group(string name, IReadOnlyList<ScaleKind> kinds) => new(
        name,
        new Foldout(_memory, $"scales.{name}", isOpenByDefault: name == "majorAndMinor"),
        [.. kinds.Select(kind => name == ModesGroup && ModeNames.ContainsKey(kind) ? Twin(kind) : Find(kind))]);

    /// <summary>
    /// Dieselbe Tonleiter noch einmal unter ihrem Namen als Kirchentonleiter: Wählt man die eine an oder ab, folgt die andere.
    /// </summary>
    private Choice Twin(ScaleKind kind)
    {
        var scale = Find(kind);
        Choice? twin = null;
        twin = new Choice(kind, () => scale.IsSelected = twin!.IsSelected);
        scale.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Choice.IsSelected))
            {
                twin.IsSelected = scale.IsSelected;
            }
        };
        return twin;
    }

    private Choice Find(ScaleKind kind) => Choices.Single(choice => choice.Value.Equals(kind));
}
