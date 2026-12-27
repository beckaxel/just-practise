using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>Eine Zeile im Dropdown der <see cref="IntervalPresets"/>.</summary>
/// <param name="key">unter diesem Schlüssel steht der Name einer mitgelieferten; <c>null</c> bei einer eigenen</param>
/// <param name="kinds">ihre Intervalle; bei den mitgelieferten hängen sie davon ab, was zu sehen ist</param>
public sealed partial class IntervalPresetItem(string? key, Func<IReadOnlyList<IntervalKind>> kinds) : ObservableObject
{
    internal string? Key { get; } = key;

    /// <summary>Selbst gespeichert, lässt sich also ersetzen und löschen.</summary>
    public bool IsOwn => Key is null;

    public IReadOnlyList<IntervalKind> Kinds => kinds();

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Das Löschen ist angetippt, aber noch nicht bestätigt.</summary>
    [ObservableProperty]
    public partial bool IsRemoving { get; set; }
}

/// <summary>
/// Die Vorlagen für die <see cref="IntervalSelection"/>: vier mitgelieferte, die sich nicht ändern lassen, danach die
/// eigenen. Die eigenen gelten für alle Instrumente.
/// </summary>
public sealed partial class IntervalPresets : ObservableObject
{
    private const string Prefix = "practice.intervals.presets.";

    /// <summary>Terzen, Quinte und Septimen, dazu die Optionen ♭9, 9, 11, ♭13 und 13.</summary>
    internal static readonly IReadOnlyList<IntervalKind> ChordTones =
    [
        .. Intervals.ForLevel(2),
        IntervalKind.FlatNinth, IntervalKind.Ninth, IntervalKind.Eleventh, IntervalKind.FlatThirteenth, IntervalKind.Thirteenth,
    ];

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly IntervalSelection _selection;
    private IntervalPresetItem? _chosen;

    public IntervalPresets(DataFileKeeper<AppSettings> settings, Translator translator, IntervalSelection selection)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(selection);
        _settings = settings;
        _translator = translator;
        _selection = selection;
        Items =
        [
            new("none", () => []),
            new("triads", () => Visible(Intervals.ForLevel(1))),
            new("chordTones", () => Visible(ChordTones)),
            new("all", () => selection.Shown),
        ];
        foreach (var preset in settings.Value.IntervalPresets.Where(preset => preset.Kinds.Count > 0))
        {
            Items.Add(Own(preset));
        }

        Describe();
    }

    public ObservableCollection<IntervalPresetItem> Items { get; }

    /// <summary>Der Name der Vorlage, die gerade zu sehen ist, sonst „Eigene Auswahl“.</summary>
    [ObservableProperty]
    public partial string CurrentText { get; private set; } = "";

    /// <summary>Unter diesem Namen wird die Auswahl gespeichert.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Replaces), nameof(CanSave))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string NewName { get; set; } = "";

    /// <summary>Eine eigene Vorlage heißt schon so; Speichern ersetzt sie.</summary>
    public bool Replaces => Items.Any(item => item.IsOwn && IsNamed(item));

    /// <summary>Schreibt die Namen der mitgelieferten in der gewählten Sprache dazu.</summary>
    public void Describe()
    {
        foreach (var item in Items)
        {
            if (item.Key is { } key)
            {
                item.Label = _translator.Get(Prefix + key);
            }
        }

        Refresh();
    }

    /// <summary>Sucht die Vorlage zur jetzigen Auswahl; passen mehrere, gilt die zuletzt gewählte.</summary>
    public void Refresh()
    {
        var selected = _selection.Selected.ToHashSet();
        var current = _chosen is { } chosen && selected.SetEquals(chosen.Kinds)
            ? chosen
            : Items.FirstOrDefault(item => selected.SetEquals(item.Kinds));
        foreach (var item in Items)
        {
            item.IsSelected = item == current;
        }

        CurrentText = current?.Label ?? _translator.Get(Prefix + "own");
        OnPropertyChanged(nameof(CanSave));
        SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Das Dropdown geht auf: Name leer, kein halb bestätigtes Löschen.</summary>
    public void Open()
    {
        NewName = "";
        foreach (var item in Items)
        {
            item.IsRemoving = false;
        }
    }

    [RelayCommand]
    private void Select(IntervalPresetItem item)
    {
        _chosen = item;
        if (item.IsOwn)
        {
            _selection.Reveal(item.Kinds);
        }

        _selection.Choose(item.Kinds);
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        var preset = IntervalPreset.Create(NewName.Trim(), _selection.Selected);
        _settings.Update(all => all.WithIntervalPreset(preset));
        var item = Own(preset);
        var index = Items.ToList().FindIndex(other => other.IsOwn && IsNamed(other));
        if (index < 0)
        {
            Items.Add(item);
        }
        else
        {
            Items[index] = item;
        }

        _chosen = item;
        NewName = "";
        Refresh();
    }

    /// <summary>Ohne Namen, ohne Intervall und unter dem Namen einer mitgelieferten geht es nicht.</summary>
    public bool CanSave =>
        NewName.Trim().Length > 0 && _selection.Selected.Count > 0 && !Items.Any(item => !item.IsOwn && IsNamed(item));

    /// <summary>Der erste Tipp fragt nach, erst der zweite löscht. Die Auswahl selbst bleibt.</summary>
    [RelayCommand]
    private void Remove(IntervalPresetItem item)
    {
        if (!item.IsOwn)
        {
            return;
        }

        if (!item.IsRemoving)
        {
            item.IsRemoving = true;
            return;
        }

        _settings.Update(all => all.WithoutIntervalPreset(item.Label));
        Items.Remove(item);
        _chosen = _chosen == item ? null : _chosen;
        OnPropertyChanged(nameof(Replaces));
        Refresh();
    }

    private bool IsNamed(IntervalPresetItem item) => string.Equals(item.Label, NewName.Trim(), StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<IntervalKind> Visible(IReadOnlyList<IntervalKind> kinds) => [.. kinds.Where(_selection.Shown.Contains)];

    private static IntervalPresetItem Own(IntervalPreset preset)
    {
        var kinds = preset.Kinds;
        return new IntervalPresetItem(null, () => kinds) { Label = preset.Name };
    }
}
