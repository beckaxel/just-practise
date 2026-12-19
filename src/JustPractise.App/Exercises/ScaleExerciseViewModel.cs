using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>Eine Stufe von 1 bis 5 zur Auswahl.</summary>
public sealed partial class LevelChoice(int level) : ObservableObject
{
    public int Level { get; } = level;

    public string Label { get; } = level.ToString(System.Globalization.CultureInfo.InvariantCulture);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Die Tonleiterübung: keine Aufgabe, sondern ein Vorschlag. Sie schreibt eine Tonleiter in einem Rhythmus aus, der das
/// Üben abwechslungsreicher macht; „weiter“ erzeugt den nächsten und zieht neu, was auf „zufällig“ steht. Die
/// App prüft nichts, das Tempo kommt vom Metronom.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class ScaleExerciseViewModel : ObservableObject, IExercise
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly Random _random;
    private ScaleExercise _exercise;
    private bool _applying;

    public ScaleExerciseViewModel(
        DataFileKeeper<AppSettings> settings,
        ExerciseStore store,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _settings = settings;
        _store = store;
        _translator = translator;
        _rootGenerator = rootGenerator;
        _random = random ?? Random.Shared;

        Keys = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, _ => OnChoiceChanged()))];
        FixedRoots = [.. KeyDeck.Circle.Select(key => new KeyChoice(key, OnFixedRootChanged))];
        Scales = [.. ScaleKinds.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        FixedScales = [.. ScaleKinds.All.Select(kind => new Choice(kind, OnChoiceChanged))];
        Elements = [.. ScaleRhythm.AllElements.Select(element => new Choice(element, OnChoiceChanged))];
        Levels = [.. Enumerable.Range(ScaleRhythm.MinLevel, ScaleRhythm.MaxLevel).Select(level => new LevelChoice(level))];

        _exercise = Draw(null);
        translator.PropertyChanged += OnTranslatorChanged;
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        store.Switched += (_, _) =>
        {
            ShowChoices();
            Next();
        };
        ShowChoices();
        ShowExercise();
    }

    /// <summary>Die Grundtöne, aus denen zufällig gezogen wird.</summary>
    public IReadOnlyList<KeyChoice> Keys { get; }

    /// <summary>Die Grundtöne zur festen Wahl; genau einer ist gewählt.</summary>
    public IReadOnlyList<KeyChoice> FixedRoots { get; }

    /// <summary>Die Arten, aus denen zufällig gezogen wird.</summary>
    public IReadOnlyList<Choice> Scales { get; }

    /// <summary>Die Arten zur festen Wahl; genau eine ist gewählt.</summary>
    public IReadOnlyList<Choice> FixedScales { get; }

    public IReadOnlyList<Choice> Elements { get; }

    public IReadOnlyList<LevelChoice> Levels { get; }

    /// <summary>Grundton und Tonleiter, wie das Instrument sie liest, z. B. „D Dorisch“.</summary>
    [ObservableProperty]
    public partial string TitleText { get; private set; } = "";

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭ · klingend F Dur“; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTranspositionText))]
    public partial string TranspositionText { get; private set; } = "";

    public bool HasTranspositionText => TranspositionText.Length > 0;

    /// <summary>Die Tonleiter im Rhythmus als Noten.</summary>
    [ObservableProperty]
    public partial ScaleScore? Score { get; private set; }

    /// <summary>Die Einstellungen sind aufgeklappt.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoCardHint))]
    public partial bool IsRandomRoot { get; private set; }

    [ObservableProperty]
    public partial bool IsFixedRoot { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoCardHint))]
    public partial bool IsRootGeneratorRoot { get; private set; }

    /// <summary>Der Grundton-Generator soll gelten, es liegt aber noch keine Karte offen.</summary>
    public bool ShowsNoCardHint => IsRootGeneratorRoot && _rootGenerator.Deck.Current is null;

    [ObservableProperty]
    public partial bool IsUpToOne { get; private set; }

    [ObservableProperty]
    public partial bool IsUpToThree { get; private set; }

    [ObservableProperty]
    public partial bool IsAllKeys { get; private set; }

    [ObservableProperty]
    public partial bool IsRandomScale { get; private set; }

    [ObservableProperty]
    public partial bool IsFixedScale { get; private set; }

    [ObservableProperty]
    public partial bool IsOneOctave { get; private set; }

    [ObservableProperty]
    public partial bool IsTwoOctaves { get; private set; }

    /// <summary>Was die gewählte Stufe bringt, in einem Satz.</summary>
    [ObservableProperty]
    public partial string LevelText { get; private set; } = "";

    /// <summary>Moll melodisch kann vorkommen; dann steht die Wahl, wie es abwärts geht.</summary>
    [ObservableProperty]
    public partial bool ShowsMelodicMinorDown { get; private set; }

    [ObservableProperty]
    public partial bool IsMelodicMinorDownNatural { get; private set; }

    [ObservableProperty]
    public partial bool IsMelodicMinorDownAsUp { get; private set; }

    [ObservableProperty]
    public partial bool IsKeySignature { get; private set; }

    [ObservableProperty]
    public partial bool IsAccidentalsAtNotes { get; private set; }

    public ExerciseKind Kind => ExerciseKind.Scales;

    void IExercise.StartNext() => Next();

    private ScaleExerciseSettings Saved => _store.Value.Scales;

    private int Transposition => _settings.Value.Tuner.EffectiveTransposeSemitones;

    /// <summary>Ein neuer Rhythmus; was auf „zufällig“ steht, wird neu gezogen (Taste N).</summary>
    [RelayCommand]
    public void Next()
    {
        _exercise = Draw(_exercise);
        ShowExercise();
    }

    /// <summary>Die Stimmung des Stimmgeräts hat sich geändert: dieselben Noten, nur der Hinweis, wie sie klingen, ist neu.</summary>
    public void OnTranspositionChanged() => Rewrite();

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    [RelayCommand]
    private void UseRandomRoot() => Change(scales => scales.WithRandomRoot());

    [RelayCommand]
    private void UseFixedRoot() => Change(scales => scales.WithFixedRoot(_exercise.Root, _rootGenerator.FlatSixth), rewriteOnly: true);

    [RelayCommand]
    private void UseRootGeneratorRoot() => Change(scales => scales.WithRootGeneratorRoot());

    [RelayCommand]
    private void SelectUpToOne() => Change(scales => scales.WithKeys(KeyDeck.UpToOneAccidental));

    [RelayCommand]
    private void SelectUpToThree() => Change(scales => scales.WithKeys(KeyDeck.UpToThreeAccidentals));

    [RelayCommand]
    private void SelectAllKeys() => Change(scales => scales.WithKeys(KeyDeck.Circle));

    [RelayCommand]
    private void UseRandomScale() => Change(scales => scales.WithFixedScale(null));

    [RelayCommand]
    private void UseFixedScale() => Change(scales => scales.WithFixedScale(_exercise.Kind), rewriteOnly: true);

    [RelayCommand]
    private void UseOneOctave() => Change(scales => scales.WithOctaves(1));

    [RelayCommand]
    private void UseTwoOctaves() => Change(scales => scales.WithOctaves(2));

    [RelayCommand]
    private void SelectLevel(LevelChoice? choice)
    {
        if (choice is not null)
        {
            Change(scales => scales.WithLevel(choice.Level));
        }
    }

    [RelayCommand]
    private void UseMelodicMinorDownNatural() => Change(scales => scales.WithMelodicMinorDown(MelodicMinorDown.Natural), rewriteOnly: true);

    [RelayCommand]
    private void UseMelodicMinorDownAsUp() => Change(scales => scales.WithMelodicMinorDown(MelodicMinorDown.AsUp), rewriteOnly: true);

    [RelayCommand]
    private void UseKeySignature() => Change(scales => scales.WithAccidentalsAtNotes(false), rewriteOnly: true);

    [RelayCommand]
    private void UseAccidentalsAtNotes() => Change(scales => scales.WithAccidentalsAtNotes(true), rewriteOnly: true);

    /// <summary>
    /// Ändert die Einstellungen; jede Änderung gilt sofort. Was nur die Schreibweise betrifft oder festhält, was gerade
    /// dasteht, behält Tonleiter und Rhythmus; alles andere bringt eine neue Tonleiter.
    /// </summary>
    private void Change(Func<ScaleExerciseSettings, ScaleExerciseSettings> change, bool rewriteOnly = false)
    {
        var before = Saved;
        _store.Update(all =>
        {
            var scales = change(all.Scales);
            return scales == all.Scales ? all : all with { Scales = scales };
        });
        if (Saved == before)
        {
            return;
        }

        ShowChoices();
        if (rewriteOnly)
        {
            Rewrite();
        }
        else
        {
            Next();
        }
    }

    /// <summary>Etwas wurde an- oder abgewählt: alle Listen auf einmal übernehmen.</summary>
    private void OnChoiceChanged()
    {
        if (_applying || Keys is null || FixedRoots is null || Scales is null || FixedScales is null || Elements is null || Levels is null)
        {
            return;
        }

        var fixedScale = Saved.FixedScale is { } current
            ? FixedScales.Where(choice => choice.IsSelected).Select(choice => (ScaleKind)choice.Value).FirstOrDefault(kind => kind != current, current)
            : (ScaleKind?)null;
        Change(scales => scales
            .WithKeys(Keys.Where(key => key.IsSelected).Select(key => key.Key))
            .WithScales(Selected<ScaleKind>(Scales))
            .WithFixedScale(fixedScale)
            .WithElements(Selected<RhythmElement>(Elements)));
        ShowChoices();
    }

    /// <summary>Ein fester Grundton wurde angetippt: Er gilt, die übrigen gehen aus.</summary>
    private void OnFixedRootChanged(KeyChoice choice)
    {
        if (_applying || !choice.IsSelected)
        {
            return;
        }

        Change(scales => scales.WithFixedRoot(choice.Key, _rootGenerator.FlatSixth));
        ShowChoices();
    }

    private ScaleExercise Draw(ScaleExercise? previous) =>
        ScaleExercise.Next(Saved, _rootGenerator.Deck.Current, Transposition, _rootGenerator.FlatSixth, previous, _random);

    private void Rewrite()
    {
        _exercise = _exercise.Rewrite(Saved, Transposition, _rootGenerator.FlatSixth, _random);
        ShowExercise();
    }

    private static IEnumerable<T> Selected<T>(IEnumerable<Choice> choices)
        where T : struct, Enum => choices.Where(choice => choice.IsSelected).Select(choice => (T)choice.Value);

    private NoteNaming Naming => _translator.NoteNaming;

    private void ShowExercise()
    {
        var kind = Text(ScalePrefix, _exercise.Kind);
        TitleText = $"{_exercise.WrittenRoot.Name(Naming)} {kind}";
        if (_exercise.Transposition == 0)
        {
            TranspositionText = "";
        }
        else
        {
            var instrument = Core.Instruments.TuningName.Display(_exercise.Transposition, Naming);
            var sounding = ScaleKinds.Root(_exercise.Root - _exercise.Transposition, _exercise.Kind, _rootGenerator.FlatSixth).Name(Naming);
            TranspositionText = _translator.Format("exercises.scales.transposed", new Dictionary<string, object?>
            {
                ["key"] = instrument,
                ["scale"] = $"{sounding} {kind}",
            });
        }

        Score = _exercise.Score;
    }

    private void ShowChoices()
    {
        var settings = Saved;
        var keys = settings.EffectiveKeys;
        var fixedRoot = settings.FixedRoot;
        var fixedScale = settings.FixedScale;
        _applying = true;
        foreach (var choice in Keys)
        {
            choice.Label = KeyName.Display(choice.Key, _rootGenerator.FlatSixth, Naming);
            choice.IsSelected = keys.Contains(choice.Key);
            choice.CanToggle = !(choice.IsSelected && keys.Count == 1);
        }

        foreach (var choice in FixedRoots)
        {
            choice.Label = KeyName.Display(choice.Key, _rootGenerator.FlatSixth, Naming);
            choice.IsSelected = choice.Key == fixedRoot;
            choice.CanToggle = !choice.IsSelected;
        }

        Show(Scales, settings.EffectiveScales, ScalePrefix);
        Show<ScaleKind>(FixedScales, fixedScale is { } kind ? [kind] : [], ScalePrefix);
        Show(Elements, settings.EffectiveElements, ElementPrefix);

        // Mindestens ein Notenwert bleibt gewählt.
        var noteValues = settings.EffectiveElements.Count(ScaleExerciseSettings.IsNoteValue);
        foreach (var choice in Elements)
        {
            choice.CanToggle = !(choice.IsSelected && noteValues == 1 && ScaleExerciseSettings.IsNoteValue((RhythmElement)choice.Value));
        }

        foreach (var level in Levels)
        {
            level.IsSelected = level.Level == settings.EffectiveLevel;
        }

        _applying = false;

        IsRandomRoot = fixedRoot is null && !settings.UsesRootGenerator;
        IsFixedRoot = fixedRoot is not null;
        IsRootGeneratorRoot = settings.UsesRootGenerator;
        IsUpToOne = SameKeys(keys, KeyDeck.UpToOneAccidental);
        IsUpToThree = SameKeys(keys, KeyDeck.UpToThreeAccidentals);
        IsAllKeys = keys.Count == KeyDeck.Circle.Count;
        IsRandomScale = fixedScale is null;
        IsFixedScale = fixedScale is not null;
        IsOneOctave = settings.EffectiveOctaves == 1;
        IsTwoOctaves = settings.EffectiveOctaves == 2;
        LevelText = _translator.Get($"exercises.level.{settings.EffectiveLevel}");
        ShowsMelodicMinorDown = fixedScale is { } only ? only == ScaleKind.MelodicMinor : settings.EffectiveScales.Contains(ScaleKind.MelodicMinor);
        IsMelodicMinorDownNatural = settings.EffectiveMelodicMinorDown == MelodicMinorDown.Natural;
        IsMelodicMinorDownAsUp = settings.EffectiveMelodicMinorDown == MelodicMinorDown.AsUp;
        IsKeySignature = !settings.EffectiveAccidentalsAtNotes;
        IsAccidentalsAtNotes = settings.EffectiveAccidentalsAtNotes;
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

    /// <summary>Die Texte der Arten und Elemente stehen unter diesen Schlüsseln plus Name.</summary>
    private const string ScalePrefix = "exercises.scale.";
    private const string ElementPrefix = "exercises.element.";

    private string Text<T>(string prefix, T value)
        where T : struct, Enum => _translator.Get(prefix + Name(value));

    private static string Name<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            ShowChoices();
            ShowExercise();
        }
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            ShowChoices();
            Rewrite();
        }
        else if (e.PropertyName == nameof(RootGeneratorViewModel.CardText))
        {
            OnPropertyChanged(nameof(ShowsNoCardHint));
            if (Saved.UsesRootGenerator)
            {
                Next();
            }
        }
    }
}
