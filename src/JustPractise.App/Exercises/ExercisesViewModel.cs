using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>Die Übungen, die es gibt.</summary>
public enum ExerciseKind
{
    Scales,
    Intervals,
    Chords,
}

/// <summary>Ein Eintrag in der Liste der Übungen auf der linken Seite.</summary>
public sealed partial class ExerciseItem(ExerciseKind kind) : ObservableObject
{
    public ExerciseKind Kind { get; } = kind;

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Der Reiter „Übungen“: die Liste der Übungen und die gewählte, die im Übungsbereich statt des Players steht.
/// Das zuletzt gewählte merkt sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class ExercisesViewModel : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private readonly ExerciseInput _input;

    public ExercisesViewModel(
        DataFileKeeper<DeviceMemory> memory,
        Translator translator,
        ScaleExerciseViewModel scales,
        IntervalExerciseViewModel intervals,
        ChordExerciseViewModel chords,
        ExerciseInput input)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        _memory = memory;
        _translator = translator;
        Scales = scales;
        Intervals = intervals;
        Chords = chords;
        _input = input;
        Items = [.. Enum.GetValues<ExerciseKind>().Select(kind => new ExerciseItem(kind))];
        Selected = Enum.TryParse<ExerciseKind>(memory.Value.Layout.Exercise, ignoreCase: true, out var kind) && Enum.IsDefined(kind)
            ? kind
            : ExerciseKind.Scales;
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Show();
            }
        };
        Show();
    }

    public IReadOnlyList<ExerciseItem> Items { get; }

    public ScaleExerciseViewModel Scales { get; }

    public IntervalExerciseViewModel Intervals { get; }

    public ChordExerciseViewModel Chords { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsScales), nameof(IsIntervals), nameof(IsChords))]
    public partial ExerciseKind Selected { get; private set; }

    public bool IsScales => Selected == ExerciseKind.Scales;

    public bool IsIntervals => Selected == ExerciseKind.Intervals;

    public bool IsChords => Selected == ExerciseKind.Chords;

    /// <summary>Der Name der gewählten Übung für die Pfadzeile, z. B. „Tonleitern“.</summary>
    [ObservableProperty]
    public partial string SelectedTitle { get; private set; } = "";

    [RelayCommand]
    private void Select(ExerciseItem item)
    {
        if (item.Kind != Selected)
        {
            _input.StopListening();
        }

        Selected = item.Kind;
        _memory.Update(value =>
        {
            var layout = value.Layout with { Exercise = item.Kind == ExerciseKind.Scales ? null : item.Kind.ToString().ToLowerInvariant() };
            return layout == value.Layout ? value : value with { Layout = layout };
        });
        Show();
    }

    /// <summary>Die nächste Aufgabe in der gewählten Übung (Taste N).</summary>
    public void Next()
    {
        switch (Selected)
        {
            case ExerciseKind.Scales:
                Scales.Next();
                break;
            case ExerciseKind.Intervals:
                Intervals.Next();
                break;
            case ExerciseKind.Chords:
                Chords.Next();
                break;
        }
    }

    /// <summary>Spielt den Grundton der Aufgabe (Taste R); die Tonleitern haben keinen zum Anhören.</summary>
    public void PlayRoot()
    {
        if (IsIntervals)
        {
            Intervals.PlayRoot();
        }
        else if (IsChords)
        {
            Chords.PlayRoot();
        }
    }

    /// <summary>Spielt, was gesucht ist: den Zielton oder den Akkord (Umschalt+R).</summary>
    public void PlayTarget()
    {
        if (IsIntervals)
        {
            Intervals.PlayTarget();
        }
        else if (IsChords)
        {
            Chords.PlayChord();
        }
    }

    /// <summary>Zeigt die Lösung der Akkordübung (Umschalt+N).</summary>
    public void ShowSolution()
    {
        if (IsChords)
        {
            Chords.ShowSolution();
        }
    }

    /// <summary>Holt, was gespielt wurde; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (IsIntervals)
        {
            Intervals.Tick();
        }
        else if (IsChords)
        {
            Chords.Tick();
        }
    }

    /// <summary>Ob die Übungen zu sehen sind: Nur dann, und nur wenn die gewählte zuhört, zählt, was über MIDI kommt.</summary>
    public void SetShown(bool shown)
    {
        Intervals.IsShown = shown && IsIntervals;
        Chords.IsShown = shown && IsChords;
        _input.SetShown(Intervals.IsShown || Chords.IsShown);
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Die Übungen schreiben und hören darin.</summary>
    public void OnTranspositionChanged()
    {
        Scales.OnTranspositionChanged();
        Intervals.OnTranspositionChanged();
        Chords.OnTranspositionChanged();
    }

    /// <summary>Man verlässt die Übungen: Das Mikrofon schließt.</summary>
    public void Leave() => _input.StopListening();

    /// <summary>Klappt die Einstellungen der Übung zu; gibt zurück, ob sie offen waren.</summary>
    public bool CloseSettings()
    {
        var open = Scales.IsSettingsOpen || Intervals.IsSettingsOpen || Chords.IsSettingsOpen;
        Scales.IsSettingsOpen = false;
        Intervals.IsSettingsOpen = false;
        Chords.IsSettingsOpen = false;
        return open;
    }

    private void Show()
    {
        foreach (var item in Items)
        {
            item.Title = _translator.Get(Key(item.Kind, "title"));
            item.Description = _translator.Get(Key(item.Kind, "description"));
            item.IsSelected = item.Kind == Selected;
        }

        SelectedTitle = _translator.Get(Key(Selected, "title"));
    }

    /// <summary>Die Texte einer Übung stehen unter <c>exercises.&lt;name&gt;</c>, z. B. <c>exercises.scales.title</c>.</summary>
    private static string Key(ExerciseKind kind, string text) => $"exercises.{kind.ToString().ToLowerInvariant()}.{text}";
}
