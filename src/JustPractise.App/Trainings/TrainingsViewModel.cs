using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Trainings;

/// <summary>Die Trainings, die es gibt.</summary>
public enum TrainingKind
{
    Scales,
}

/// <summary>Ein Eintrag in der Liste der Trainings auf der linken Seite.</summary>
public sealed partial class TrainingItem(TrainingKind kind) : ObservableObject
{
    public TrainingKind Kind { get; } = kind;

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Der Reiter „Trainings“: die Liste der Trainings und das gewählte, das im Übungsbereich statt des Players steht.
/// Das zuletzt gewählte merkt sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class TrainingsViewModel : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;

    public TrainingsViewModel(DataFileKeeper<DeviceMemory> memory, Translator translator, ScaleTrainingViewModel scales)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        _memory = memory;
        _translator = translator;
        Scales = scales;
        Items = [.. Enum.GetValues<TrainingKind>().Select(kind => new TrainingItem(kind))];
        Selected = Enum.TryParse<TrainingKind>(memory.Value.Layout.Training, ignoreCase: true, out var kind) && Enum.IsDefined(kind)
            ? kind
            : TrainingKind.Scales;
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Show();
            }
        };
        Show();
    }

    public IReadOnlyList<TrainingItem> Items { get; }

    public ScaleTrainingViewModel Scales { get; }

    [ObservableProperty]
    public partial TrainingKind Selected { get; private set; }

    /// <summary>Der Name des gewählten Trainings für die Pfadzeile, z. B. „Tonleitern“.</summary>
    [ObservableProperty]
    public partial string SelectedTitle { get; private set; } = "";

    [RelayCommand]
    private void Select(TrainingItem item)
    {
        Selected = item.Kind;
        _memory.Update(value =>
        {
            var layout = value.Layout with { Training = item.Kind == TrainingKind.Scales ? null : item.Kind.ToString().ToLowerInvariant() };
            return layout == value.Layout ? value : value with { Layout = layout };
        });
        Show();
    }

    /// <summary>Die nächste Aufgabe im gewählten Training (Taste N).</summary>
    public void Next()
    {
        switch (Selected)
        {
            case TrainingKind.Scales:
                Scales.Next();
                break;
        }
    }

    /// <summary>Klappt die Einstellungen des Trainings zu; gibt zurück, ob sie offen waren.</summary>
    public bool CloseSettings()
    {
        var open = Scales.IsSettingsOpen;
        Scales.IsSettingsOpen = false;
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

    /// <summary>Die Texte eines Trainings stehen unter <c>trainings.&lt;name&gt;</c>, z. B. <c>trainings.scales.title</c>.</summary>
    private static string Key(TrainingKind kind, string text) => $"trainings.{kind.ToString().ToLowerInvariant()}.{text}";
}
