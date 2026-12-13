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
    private readonly IReadOnlyList<IExercise> _exercises;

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
        _exercises = [scales, intervals, chords];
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

    /// <summary>Die gewählte Übung.</summary>
    public IExercise Current => _exercises.Single(exercise => exercise.Kind == Selected);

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

    /// <summary>Ob die Übungen zu sehen sind: Nur dann, und nur wenn die gewählte zuhört, zählt, was über MIDI kommt.</summary>
    public void SetShown(bool shown)
    {
        foreach (var exercise in _exercises)
        {
            exercise.IsShown = shown && exercise == Current;
        }

        _input.SetShown(shown && Current.Listens);
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: Die Übungen schreiben und hören darin.</summary>
    public void OnTranspositionChanged()
    {
        foreach (var exercise in _exercises)
        {
            exercise.OnTranspositionChanged();
        }
    }

    /// <summary>Man verlässt die Übungen: Das Mikrofon schließt.</summary>
    public void Leave() => _input.StopListening();

    /// <summary>Klappt die Einstellungen der Übung zu; gibt zurück, ob sie offen waren.</summary>
    public bool CloseSettings()
    {
        var open = _exercises.Any(exercise => exercise.IsSettingsOpen);
        foreach (var exercise in _exercises)
        {
            exercise.IsSettingsOpen = false;
        }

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
