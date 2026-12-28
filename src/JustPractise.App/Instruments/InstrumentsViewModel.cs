using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.App.Tuner;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Instruments;

/// <summary>Eine Vorlage zum Hinzufügen.</summary>
public sealed partial class TemplateItem(InstrumentTemplate template) : ObservableObject
{
    public InstrumentTemplate Template { get; } = template;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial string TuningText { get; set; } = "";
}

/// <summary>Vorlagen, die zusammenstehen: eine Familie, z. B. die Saxofone, oder was keine Familie hat.</summary>
/// <param name="Title">leer, wenn es in der Gruppe nur diesen einen Abschnitt gibt</param>
public sealed record TemplateSection(string Title, IReadOnlyList<TemplateItem> Templates)
{
    public bool HasTitle => Title.Length > 0;
}

/// <summary>Eine Instrumentengruppe, z. B. Holzblasinstrumente; aufgeklappt zeigt sie ihre Vorlagen.</summary>
public sealed partial class TemplateGroup(InstrumentGroup group, IReadOnlyList<TemplateItem> templates, Action<TemplateGroup> opened) : ObservableObject
{
    public IReadOnlyList<TemplateItem> Templates { get; } = templates;

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    /// <summary>Die Familien nach Namen sortiert, am Ende, was keine hat.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TemplateSection> Sections { get; private set; } = [];

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Schreibt alle Texte neu und sortiert danach, z. B. in einer anderen Sprache.</summary>
    public void Relabel(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        Title = translator.Get($"instruments.groups.{Key(group)}");
        foreach (var item in Templates)
        {
            item.Label = translator.Get($"instruments.names.{item.Template.Id}");
            item.TuningText = item.Template.IsPitched ? InstrumentItem.Tuning(item.Template.TransposeSemitones, translator) : "";
        }

        var byName = StringComparer.Create(translator.Culture, ignoreCase: true);
        List<TemplateSection> sections =
        [
            .. Templates
                .Where(item => item.Template.Family is not null)
                .GroupBy(item => item.Template.Family!.Value)
                .Select(family => new TemplateSection(translator.Get($"instruments.families.{Key(family.Key)}"), [.. family]))
                .OrderBy(section => section.Title, byName),
        ];
        var others = Templates.Where(item => item.Template.Family is null).OrderBy(item => item.Label, byName).ToList();
        if (others.Count > 0)
        {
            sections.Add(new TemplateSection(translator.Get("instruments.families.others"), others));
        }

        Sections = sections.Count == 1 ? [sections[0] with { Title = "" }] : sections;
    }

    private static string Key(Enum value) => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    partial void OnIsOpenChanged(bool value)
    {
        if (value)
        {
            opened(this);
        }
    }
}

/// <summary>
/// Die eigenen Instrumente und welches gerade geübt wird. Seine Stimmung gilt in der ganzen App: Sie geht an das
/// Stimmgerät, nach dem sich Übungen und Player richten. Bibliothek, Einstellungen der Stücke und Metronom wechseln
/// über <see cref="InstrumentScope"/> mit.
/// </summary>
public sealed partial class InstrumentsViewModel : ObservableObject
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly TunerViewModel _tuner;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly InstrumentScope _scope;
    private string? _main;

    public InstrumentsViewModel(DataFileKeeper<AppSettings> settings, Translator translator, TunerViewModel tuner, DataFileKeeper<DeviceMemory> memory, InstrumentScope scope)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(tuner);
        _settings = settings;
        _translator = translator;
        _tuner = tuner;
        _memory = memory;
        _scope = scope;
        var saved = settings.Value.Instruments;
        _main = saved.Main;
        Items = [.. saved.Own.Select(CreateItem)];
        Groups = [.. InstrumentTemplate.All
            .GroupBy(template => template.Group)
            .Select(group => new TemplateGroup(group.Key, [.. group.Select(template => new TemplateItem(template))], OnGroupOpened))];
        Relabel();
        Selected = Items.FirstOrDefault(item => item.Value.Id == saved.Selected);
        Edited = Selected ?? Items.FirstOrDefault();
        translator.PropertyChanged += OnTranslatorChanged;
        tuner.PropertyChanged += OnTunerChanged;
    }

    /// <summary>Die eigenen Instrumente in der Reihenfolge, in der sie hinzukamen.</summary>
    public ObservableCollection<InstrumentItem> Items { get; }

    public bool HasItems => Items.Count > 0;

    public IReadOnlyList<TemplateGroup> Groups { get; }

    /// <summary>Das Instrument, das gerade geübt wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelected))]
    public partial InstrumentItem? Selected { get; private set; }

    public bool HasSelected => Selected is not null;

    /// <summary>Das Instrument, das man im Fenster „Instrumente“ gerade anpasst.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEdited))]
    public partial InstrumentItem? Edited { get; set; }

    public bool HasEdited => Edited is not null;

    [RelayCommand]
    private void Select(InstrumentItem item)
    {
        Selected = item;
        Save();
    }

    /// <summary>Legt ein Instrument aus einer Vorlage an; dieselbe Vorlage geht mehrmals, z. B. für zwei Altsaxofone.</summary>
    [RelayCommand]
    private void Add(TemplateItem template) => Add(template.Template);

    /// <summary>Legt ein Instrument ohne Vorlage an.</summary>
    [RelayCommand]
    private void AddOwn() => Add(template: (InstrumentTemplate?)null);

    private void Add(InstrumentTemplate? template)
    {
        if (Items.Count == 0)
        {
            _main = null; // Das erste Instrument übernimmt, was es an Ordnern und Einstellungen schon gibt.
        }

        var item = CreateItem(Instrument.Create(Guid.NewGuid().ToString("N"), template));
        Items.Add(item);
        OnPropertyChanged(nameof(HasItems));
        Edited = item;
        Selected ??= item; // Das erste ist gleich gewählt, dann kann es losgehen.
        Save();
    }

    /// <summary>
    /// Entfernt ein Instrument samt seinen Musikordnern in der App und den Einstellungen von Metronom, Übungen und Übetimer; war es gewählt, gilt das erste
    /// der übrigen. Musik- und Sidecar-Dateien bleiben unberührt.
    /// </summary>
    [RelayCommand]
    private void Remove(InstrumentItem item)
    {
        var index = Items.IndexOf(item);
        if (index < 0)
        {
            return;
        }

        Items.RemoveAt(index);
        OnPropertyChanged(nameof(HasItems));
        Edited = Items.Count > 0 ? Items[Math.Min(index, Items.Count - 1)] : null;
        if (Selected == item)
        {
            Selected = Items.FirstOrDefault();
        }

        Save();
        var id = item.Value.Id;
        if (id != _main)
        {
            // Erst jetzt: Bibliothek und Metronom arbeiten schon für das nächste Instrument.
            _settings.Update(settings => settings.WithMetronome(id, MetronomeSettings.Default).WithExercises(id, ExerciseSettings.Default) with
            {
                Timer = settings.Timer.WithoutInstrument(id),
            });
            _memory.Update(memory => memory.WithLibrary(id, InstrumentLibrary.Default));
        }
    }

    partial void OnSelectedChanged(InstrumentItem? value)
    {
        foreach (var item in Items)
        {
            item.IsSelected = item == value;
        }

        _main ??= value?.Value.Id;
        Apply();
        _scope.Instrument = value is null || value.Value.Id == _main ? null : value.Value.Id;
    }

    private InstrumentItem CreateItem(Instrument instrument) => new(instrument, _translator, OnItemChanged);

    private void OnItemChanged(InstrumentItem item)
    {
        if (item == Selected)
        {
            Apply();
        }

        Save();
    }

    /// <summary>Nur eine Gruppe ist offen, damit die Auswahl überschaubar bleibt.</summary>
    private void OnGroupOpened(TemplateGroup opened)
    {
        foreach (var group in Groups)
        {
            group.IsOpen = group == opened;
        }
    }

    /// <summary>Stimmung und Tonumfang des gewählten Instruments gelten in der ganzen App.</summary>
    private void Apply()
    {
        _scope.Range = Selected?.Value.Range;
        _scope.Template = Selected?.Value.Template;
        if (Selected is { } selected)
        {
            _tuner.Transposition = selected.Value.EffectiveTransposeSemitones;
            _tuner.ShowsSounding = selected.Value.TunerShowsSounding == true;
        }
    }

    private void Save() => _settings.Update(settings => settings with
    {
        Instruments = settings.Instruments with { Own = [.. Items.Select(item => item.Value)], Selected = Selected?.Value.Id, Main = _main },
    });

    /// <summary>Notierter oder klingender Ton wird am Stimmgerät umgestellt, gehört aber zum Instrument.</summary>
    private void OnTunerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TunerViewModel.ShowsSounding))
        {
            Selected?.RememberTunerShowsSounding(_tuner.ShowsSounding);
        }
    }

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Relabel();
        }
    }

    private void Relabel()
    {
        foreach (var group in Groups)
        {
            group.Relabel(_translator);
        }

        foreach (var item in Items)
        {
            item.Relabel();
        }
    }
}
