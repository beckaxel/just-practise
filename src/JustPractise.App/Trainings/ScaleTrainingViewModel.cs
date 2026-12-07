using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Trainings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Trainings;

/// <summary>
/// Das Tonleiter-Training: stellt eine Aufgabe nach der anderen aus Tonleiter, Rhythmus, Phrasierung und Ablauf. Die
/// App prüft nichts, sie sorgt nur für Abwechslung. Das Tempo kommt vom Metronom.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class ScaleTrainingViewModel : ObservableObject
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly KeyOfTheWeekViewModel _keyOfTheWeek;
    private readonly Random _random;
    private ScaleTask? _task;
    private bool _applying;

    public ScaleTrainingViewModel(
        DataFileKeeper<AppSettings> settings,
        Translator translator,
        KeyOfTheWeekViewModel keyOfTheWeek,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(keyOfTheWeek);
        _settings = settings;
        _translator = translator;
        _keyOfTheWeek = keyOfTheWeek;
        _random = random ?? Random.Shared;

        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, _ => OnChoiceChanged()))];
        Scales = [.. ScaleKinds.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        Rhythms = [.. Core.Trainings.Rhythms.All.Select(rhythm => new Choice(rhythm, OnChoiceChanged))];
        Phrasings = [.. Core.Trainings.Rhythms.AllPhrasings.Select(phrasing => new Choice(phrasing, OnChoiceChanged))];
        Patterns = [.. Core.Trainings.Rhythms.AllPatterns.Select(pattern => new Choice(pattern, OnChoiceChanged))];
        UseKeyOfTheWeek = settings.Value.Trainings.Scales.EffectiveUseKeyOfTheWeek;

        translator.PropertyChanged += OnTranslatorChanged;
        keyOfTheWeek.PropertyChanged += OnKeyOfTheWeekChanged;
        ShowChoices();
        ShowTask();
    }

    public IReadOnlyList<KeyChoice> Keys { get; }

    public IReadOnlyList<Choice> Scales { get; }

    public IReadOnlyList<Choice> Rhythms { get; }

    public IReadOnlyList<Choice> Phrasings { get; }

    public IReadOnlyList<Choice> Patterns { get; }

    /// <summary>Es steht eine Aufgabe da; vor dem ersten „Start“ noch nicht.</summary>
    [ObservableProperty]
    public partial bool HasTask { get; private set; }

    /// <summary>Grundton und Tonleiter, z. B. „D Dorisch“.</summary>
    [ObservableProperty]
    public partial string TitleText { get; private set; } = "";

    /// <summary>Rhythmus und Phrasierung in Worten, z. B. „Achtel · 2 gebunden + 2 gestoßen“, klein unter den Noten.</summary>
    [ObservableProperty]
    public partial string RhythmText { get; private set; } = "";

    /// <summary>Der Ablauf, z. B. „in Terzen“.</summary>
    [ObservableProperty]
    public partial string PatternText { get; private set; } = "";

    /// <summary>Rhythmus und Phrasierung in Notenschrift.</summary>
    [ObservableProperty]
    public partial RhythmLine? Line { get; private set; }

    /// <summary>Die Einstellungen sind aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    /// <summary>Immer der Ton der Tonart der Woche statt eines zufälligen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsKeys), nameof(ShowsNoCardHint))]
    public partial bool UseKeyOfTheWeek { get; set; }

    /// <summary>Die Grundtöne stehen zur Wahl, solange sie zufällig kommen.</summary>
    public bool ShowsKeys => !UseKeyOfTheWeek;

    /// <summary>Die Tonart der Woche soll gelten, es liegt aber noch keine Karte offen.</summary>
    public bool ShowsNoCardHint => UseKeyOfTheWeek && _keyOfTheWeek.Deck.Current is null;

    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAllKeys { get; private set; }

    /// <summary>Die nächste Aufgabe (Taste N, „Start“ oder „Nächste Aufgabe“).</summary>
    [RelayCommand]
    public void Next()
    {
        var settings = _settings.Value.Trainings.Scales;
        IReadOnlyList<int> roots = UseKeyOfTheWeek && _keyOfTheWeek.Deck.Current is { } key ? [key] : settings.EffectiveKeys;
        _task = ScaleTaskPicker.Next(
            roots, settings.EffectiveScales, settings.EffectiveRhythms, settings.EffectivePhrasings, settings.EffectivePatterns, _task, _random);
        ShowTask();
    }

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    [RelayCommand]
    private void UseRandomRoot() => UseKeyOfTheWeek = false;

    [RelayCommand]
    private void UseKeyOfTheWeekRoot() => UseKeyOfTheWeek = true;

    [RelayCommand]
    private void SelectUpToOne() => SelectKeys(KeyDeck.UpToOneAccidental);

    [RelayCommand]
    private void SelectUpToThree() => SelectKeys(KeyDeck.UpToThreeAccidentals);

    [RelayCommand]
    private void SelectAllKeys() => SelectKeys(KeyDeck.Circle);

    partial void OnUseKeyOfTheWeekChanged(bool value)
    {
        if (Keys is null)
        {
            return; // noch im Konstruktor
        }

        Update(scales => scales.WithUseKeyOfTheWeek(value));
    }

    private void SelectKeys(IReadOnlyList<int> keys)
    {
        Update(scales => scales.WithKeys(keys));
        ShowChoices();
    }

    /// <summary>Etwas wurde an- oder abgewählt: alle Listen auf einmal übernehmen.</summary>
    private void OnChoiceChanged()
    {
        if (_applying || Keys is null || Scales is null || Rhythms is null || Phrasings is null || Patterns is null)
        {
            return;
        }

        Update(scales => scales
            .WithKeys(Keys.Where(key => key.IsSelected).Select(key => key.Key))
            .WithScales(Selected<ScaleKind>(Scales))
            .WithRhythms(Selected<Rhythm>(Rhythms))
            .WithPhrasings(Selected<Phrasing>(Phrasings))
            .WithPatterns(Selected<ScalePattern>(Patterns)));
        ShowChoices();
    }

    private void Update(Func<ScaleTrainingSettings, ScaleTrainingSettings> change) => _settings.Update(settings =>
    {
        var scales = change(settings.Trainings.Scales);
        return scales == settings.Trainings.Scales
            ? settings
            : settings with { Trainings = settings.Trainings with { Scales = scales } };
    });

    private static IEnumerable<T> Selected<T>(IEnumerable<Choice> choices)
        where T : struct, Enum => choices.Where(choice => choice.IsSelected).Select(choice => (T)choice.Value);

    private NoteNaming Naming => _translator.Language == "de" ? NoteNaming.German : NoteNaming.English;

    private void ShowTask()
    {
        HasTask = _task is not null;
        if (_task is not { } task)
        {
            return;
        }

        var root = ScaleKinds.Root(task.Root, task.Scale, _keyOfTheWeek.FlatSixth).Name(Naming);
        TitleText = $"{root} {Text(ScalePrefix, task.Scale)}";
        RhythmText = $"{Text(RhythmPrefix, task.Rhythm)} · {Text(PhrasingPrefix, task.Phrasing)}";
        PatternText = Text(PatternPrefix, task.Pattern);
        Line = task.Line;
    }

    private void ShowChoices()
    {
        var settings = _settings.Value.Trainings.Scales;
        var keys = settings.EffectiveKeys;
        _applying = true;
        foreach (var choice in Keys)
        {
            choice.Label = KeyName.Display(choice.Key, _keyOfTheWeek.FlatSixth, Naming);
            choice.IsSelected = keys.Contains(choice.Key);
            choice.CanToggle = !(choice.IsSelected && keys.Count == 1);
        }

        Show(Scales, settings.EffectiveScales, ScalePrefix);
        Show(Rhythms, settings.EffectiveRhythms, RhythmPrefix);
        Show(Phrasings, settings.EffectivePhrasings, PhrasingPrefix);
        Show(Patterns, settings.EffectivePatterns, PatternPrefix);
        _applying = false;

        IsUpToOne = SameKeys(keys, KeyDeck.UpToOneAccidental);
        IsUpToThree = SameKeys(keys, KeyDeck.UpToThreeAccidentals);
        IsAllKeys = keys.Count == KeyDeck.Circle.Count;
    }

    private void Show<T>(IReadOnlyList<Choice> choices, IReadOnlyList<T> selected, string prefix)
        where T : struct, Enum
    {
        foreach (var choice in choices)
        {
            var value = (T)choice.Value;
            choice.Label = Text(prefix, value);
            choice.IsSelected = selected.Contains(value);
            choice.CanToggle = !(choice.IsSelected && selected.Count == 1);
        }
    }

    private static bool SameKeys(IReadOnlyList<int> keys, IReadOnlyList<int> other) =>
        keys.Count == other.Count && other.All(keys.Contains);

    /// <summary>Die Texte der Arten, Rhythmen, Phrasierungen und Abläufe stehen unter diesen Schlüsseln plus Name.</summary>
    private const string ScalePrefix = "trainings.scale.";
    private const string RhythmPrefix = "trainings.rhythm.";
    private const string PhrasingPrefix = "trainings.phrasing.";
    private const string PatternPrefix = "trainings.pattern.";

    private string Text<T>(string prefix, T value)
        where T : struct, Enum => _translator.Get(prefix + Name(value));

    private static string Name<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            ShowChoices();
            ShowTask();
        }
    }

    private void OnKeyOfTheWeekChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyOfTheWeekViewModel.FlatSixth))
        {
            ShowChoices();
            ShowTask();
        }
        else if (e.PropertyName == nameof(KeyOfTheWeekViewModel.HasCard))
        {
            OnPropertyChanged(nameof(ShowsNoCardHint));
        }
    }
}
