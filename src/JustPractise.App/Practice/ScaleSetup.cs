using System.ComponentModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>Eine Gruppe von Tonleitern mit Überschrift, z. B. die Kirchentonleitern.</summary>
/// <param name="Name">der Schlüssel der Überschrift</param>
public sealed record ScaleGroup(string Name, Foldout Header, IReadOnlyList<Choice> Scales);

/// <summary>Eine Gruppe von Bewegungen mit Überschrift, z. B. die schrittweisen.</summary>
/// <param name="Name">der Schlüssel der Überschrift</param>
public sealed record MotionGroup(string Name, Foldout Header, IReadOnlyList<OptionChoice> Motions);

/// <summary>
/// Die Einstellungen der Tonleiterübung: Tonarten und Tonleitern (je eine oder mehrere, jede Kombination ist eine Aufgabe), wie es durch
/// die Tonleiter geht und wie schwierig der Rhythmus ist. Ein Notenbeispiel zeigt, was das bedeutet.
/// </summary>
public sealed partial class ScaleSetup : ObservableObject, IPracticeSetup
{
    /// <summary>So viele Takte zeigt das Beispiel.</summary>
    private const int ExampleBars = 2;

    /// <summary>Damit beginnt das Beispiel immer beim C4, egal wie hoch die Bewegung hinausgeht.</summary>
    private static readonly NoteRange ExampleRange = new(57, Instrument.MaxNote);

    /// <summary>So oft wird nach einem Beispiel gesucht, das die Stufe gut zeigt; meist reichen wenige.</summary>
    private const int ExampleAttempts = 200;

    /// <summary>So viele Namen stehen höchstens in der Zusammenfassung, sonst ihre Anzahl.</summary>
    private const int NamesInSummary = 3;

    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Tonleitern.</summary>
    internal const string ScalePrefix = "exercises.scale.";

    private const string ModesGroup = "modes";

    /// <summary>Wie Dur und Moll (natürlich) als Kirchentonleitern heißen.</summary>
    private static readonly Dictionary<ScaleKind, string> ModeNames = new()
    {
        [ScaleKind.Major] = "ionian",
        [ScaleKind.NaturalMinor] = "aeolian",
    };

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly InstrumentScope _scope;
    private bool _applying;

    /// <param name="rootGenerator">sagt nur, ob es F♯ oder G♭ heißt; sein Stapel spielt hier keine Rolle</param>
    /// <param name="memory">merkt sich, welche Gruppen offen sind</param>
    /// <param name="scope">der Tonumfang des Instruments bestimmt, ob zwei Oktaven gehen</param>
    public ScaleSetup(
        ExerciseStore store,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        DataFileKeeper<DeviceMemory> memory,
        InstrumentScope scope)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        _store = store;
        _translator = translator;
        _rootGenerator = rootGenerator;
        _memory = memory;
        _scope = scope;
        Keys = new KeySelection(OnChosen);
        Scales = [.. ScaleKinds.All.Select(kind => new Choice(kind, OnChosen))];
        ScaleGroups =
        [
            Group("majorAndMinor", ScaleKinds.MajorAndMinor),
            Group("pentatonicAndBlues", ScaleKinds.PentatonicAndBlues),
            Group(ModesGroup, ScaleKinds.Modes),
            Group("jazzAndSymmetric", ScaleKinds.JazzAndSymmetric),
        ];
        MotionGroups =
        [
            Group("stepwise", ScaleMotions.Stepwise),
            Group("intervals", ScaleMotions.Intervals),
            Group("chords", ScaleMotions.Chords),
        ];
        Motions = [.. MotionGroups.SelectMany(group => group.Motions)];
        Octaves = [.. Enumerable.Range(1, 2).Select(count => new OptionChoice(count, value => Change(scales => scales.WithOctaves(value))))];
        Levels =
        [
            .. Enumerable.Range(ScaleRhythm.MinLevel, ScaleRhythm.MaxLevel)
                .Select(level => new OptionChoice(level, value => Change(scales => scales.WithLevel(value)))),
        ];
        MelodicMinorDowns = Options<MelodicMinorDown>(value => Change(scales => scales.WithMelodicMinorDown(value)));

        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                ShowTexts();
                Show();
            }
        };
        rootGenerator.PropertyChanged += OnRootGeneratorChanged;
        scope.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(InstrumentScope.Range))
            {
                Show();
            }
        };
        ShowTexts();
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public ScaleExerciseSettings Value => _store.Value.Scales.ForPractice();

    public KeySelection Keys { get; }

    public IReadOnlyList<ScaleGroup> ScaleGroups { get; }

    /// <summary>Alle Tonleitern, jede einmal; Ionisch und Äolisch sind nur andere Namen für Dur und Moll.</summary>
    public IReadOnlyList<Choice> Scales { get; }

    public IReadOnlyList<MotionGroup> MotionGroups { get; }

    /// <summary>Alle Bewegungen, von leicht nach schwer.</summary>
    public IReadOnlyList<OptionChoice> Motions { get; }

    public IReadOnlyList<OptionChoice> Octaves { get; }

    public IReadOnlyList<OptionChoice> Levels { get; }

    public IReadOnlyList<OptionChoice> MelodicMinorDowns { get; }

    /// <summary>Der Anfang von C-Dur mit der gewählten Bewegung und dem gewählten Rhythmus.</summary>
    [ObservableProperty]
    public partial ScaleScore? Example { get; private set; }

    /// <summary>Moll melodisch ist dabei; dann steht zur Wahl, wie es abwärts geht.</summary>
    [ObservableProperty]
    public partial bool ShowsMelodicMinorDown { get; private set; }

    /// <summary>Terzen, Quarten oder Akkorde in einer Tonleiter, die nicht sieben Töne hat: Dort werden es andere Intervalle.</summary>
    [ObservableProperty]
    public partial bool ShowsIntervalHint { get; private set; }

    /// <summary>Was der Tonumfang des Instruments nicht hergibt; leer, wenn alles passt.</summary>
    [ObservableProperty]
    public partial string RangeHint { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsComplete { get; private set; }

    [ObservableProperty]
    public partial string MissingText { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    public int TaskCount => Keys.Selected.Count * SelectedScales.Count;

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        _applying = true;
        Keys.Show(settings.EffectiveKeys);
        foreach (var choice in Scales)
        {
            choice.IsSelected = settings.EffectiveScales.Contains((ScaleKind)choice.Value);
        }

        _applying = false;
        Show();
    }

    [RelayCommand]
    private void SelectAllScales() => ChooseScales(selected: true);

    [RelayCommand]
    private void SelectNoScales() => ChooseScales(selected: false);

    private void ChooseScales(bool selected)
    {
        _applying = true;
        foreach (var choice in Scales)
        {
            choice.IsSelected = selected;
        }

        _applying = false;
        OnChosen();
    }

    private List<ScaleKind> SelectedScales => [.. Scales.Where(choice => choice.IsSelected).Select(choice => (ScaleKind)choice.Value)];

    /// <summary>Tonarten oder Tonleitern wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen()
    {
        if (_applying)
        {
            return;
        }

        var keys = Keys.Selected;
        var kinds = SelectedScales;
        Change(scales =>
        {
            scales = keys.Count > 0 ? scales.WithKeys(keys) : scales;
            return kinds.Count > 0 ? scales.WithScales(kinds) : scales;
        });
    }

    private void Change(Func<ScaleExerciseSettings, ScaleExerciseSettings> change)
    {
        _store.Update(all =>
        {
            var scales = change(all.Scales.ForPractice());
            return scales == all.Scales ? all : all with { Scales = scales };
        });
        Show();
    }

    private void Show()
    {
        var settings = Value;
        var keys = Keys.Selected;
        var kinds = SelectedScales;
        Keys.Label(_rootGenerator.FlatSixth, _translator.NoteNaming);
        Mark(Motions, (int)settings.EffectiveMotion);
        ShowRange(settings, keys, kinds);
        Mark(Levels, settings.EffectiveLevel);
        Mark(MelodicMinorDowns, (int)settings.EffectiveMelodicMinorDown);
        foreach (var group in ScaleGroups)
        {
            group.Header.Selection = string.Join(", ", group.Scales.Where(choice => choice.IsSelected).Select(choice => choice.Label));
        }

        foreach (var group in MotionGroups)
        {
            group.Header.Selection = group.Motions.SingleOrDefault(motion => motion.IsSelected)?.Title ?? "";
        }

        ShowsMelodicMinorDown = kinds.Contains(ScaleKind.MelodicMinor);
        ShowsIntervalHint = settings.EffectiveMotion is ScaleMotion.Thirds or ScaleMotion.Fourths or ScaleMotion.Triads or ScaleMotion.SeventhChords
            && kinds.Any(kind => ScaleKinds.Degrees(kind, descending: false).Count != 7);
        IsComplete = keys.Count > 0 && kinds.Count > 0;
        MissingText = keys.Count == 0 ? _translator.Get("practice.scales.noKey")
            : kinds.Count == 0 ? _translator.Get("practice.scales.noScale")
            : "";
        Example = MakeExample(settings);
        Summary = MakeSummary(settings, keys, kinds);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Zwei Oktaven stehen nur zur Wahl, wenn wenigstens eine der gewählten Tonleitern so in den Tonumfang passt; die
    /// übrigen kommen dann über eine. Gemerkt bleibt der Wunsch, z. B. bis andere Tonarten gewählt sind.
    /// </summary>
    private void ShowRange(ScaleExerciseSettings settings, IReadOnlyList<int> keys, List<ScaleKind> kinds)
    {
        IReadOnlyList<int> roots = keys.Count > 0 ? keys : KeyDeck.Circle;
        IReadOnlyList<ScaleKind> scales = kinds.Count > 0 ? kinds : ScaleKinds.All;
        var fits = roots
            .SelectMany(root => scales.Select(kind => ScaleExercise.FitsTwoOctaves(new ScaleTask(root, kind), settings, _rootGenerator.FlatSixth, _scope.Range)))
            .ToList();
        var canDouble = fits.Contains(true);
        Octaves[1].IsEnabled = canDouble;
        var octaves = canDouble ? settings.EffectiveOctaves : 1;
        Mark(Octaves, octaves);
        RangeHint = !canDouble ? _translator.Get("practice.scales.rangeTooSmall")
            : octaves > 1 && fits.Contains(false) ? _translator.Get("practice.scales.rangePartly")
            : "";
    }

    /// <summary>
    /// Immer dasselbe Beispiel für dieselbe Wahl, damit man die Stufen vergleichen kann; es zeigt, was die Stufe ausmacht.
    /// </summary>
    private static ScaleScore MakeExample(ScaleExerciseSettings settings)
    {
        var example = ScaleExerciseSettings.Default
            .WithMotion(settings.EffectiveMotion)
            .WithOctaves(2)
            .WithLevel(settings.EffectiveLevel);
        ScaleScore? shown = null;
        for (var seed = 0; seed < ExampleAttempts && (shown is null || !IsTypical(shown, settings.EffectiveLevel)); seed++)
        {
            var score = ScaleExercise.ForTask(new ScaleTask(0, ScaleKind.Major), example, 0, flatSixth: false, new Random(seed), ExampleRange).Score;
            var bars = score.Bars.Take(Math.Min(ExampleBars, score.DownBar)).ToList();
            shown = new ScaleScore(score.Fifths, bars, bars.Count);
        }

        return shown!;
    }

    /// <summary>Schon im ersten Takt, denn schmale Fenster zeigen nur ihn: ab Stufe 3 eine Achtel nach einer Achtelpause, ab 4 eine Synkope, bei 5 eine nach einer Pause.</summary>
    private static bool IsTypical(ScaleScore score, int level) => level < 3 || score.Bars[0].Events.Zip(score.Bars[0].Events.Skip(1)).Any(pair =>
        pair.Second is { IsRest: false } note
        && note.Start % 2 == 1
        && (level == 4 || pair.First is { IsRest: true, Length: 1 })
        && (level == 3 || note.Length == 2));

    private string MakeSummary(ScaleExerciseSettings settings, IReadOnlyList<int> keys, List<ScaleKind> kinds)
    {
        var parts = new List<string>
        {
            keys.Count == KeyDeck.Circle.Count ? _translator.Get("practice.allKeys")
                : keys.Count > NamesInSummary ? Count("practice.keyCount", keys.Count)
                : string.Join(", ", keys.Select(key => KeyName.Display(key, _rootGenerator.FlatSixth, _translator.NoteNaming))),
            kinds.Count > NamesInSummary ? Count("practice.scales.scaleCount", kinds.Count)
                : string.Join(", ", kinds.Select(kind => _translator.Get(ScalePrefix + Name(kind)))),
            Motions.Single(motion => motion.IsSelected).Title,
            Levels.Single(level => level.IsSelected).Title,
        };
        if (Octaves[1].IsSelected)
        {
            parts.Insert(3, Octaves.Single(count => count.IsSelected).Title);
        }

        return string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    private string Count(string key, int count) =>
        _translator.Format(key, new Dictionary<string, object?> { ["count"] = count });

    private void ShowTexts()
    {
        foreach (var choice in Scales)
        {
            choice.Label = _translator.Get(ScalePrefix + Name((ScaleKind)choice.Value));
        }

        foreach (var group in ScaleGroups)
        {
            group.Header.Title = _translator.Get($"practice.scales.group.{group.Name}");
        }

        foreach (var group in MotionGroups)
        {
            group.Header.Title = _translator.Get($"practice.scales.motionGroup.{group.Name}");
        }

        foreach (var choice in ScaleGroups.SelectMany(group => group.Scales).Except(Scales))
        {
            choice.Label = _translator.Get($"practice.scales.mode.{ModeNames[(ScaleKind)choice.Value]}");
        }

        foreach (var motion in Motions)
        {
            var name = Name((ScaleMotion)motion.Value);
            motion.Title = _translator.Get($"practice.scales.motion.{name}");
            motion.Description = _translator.Get($"practice.scales.motionText.{name}");
        }

        foreach (var level in Levels)
        {
            level.Title = _translator.Get($"practice.scales.level.{level.Value}");
            level.Description = _translator.Get($"practice.scales.levelText.{level.Value}");
        }

        Octaves[0].Title = _translator.Get("exercises.oneOctave");
        Octaves[1].Title = _translator.Get("exercises.twoOctaves");
        MelodicMinorDowns[(int)MelodicMinorDown.Natural].Title = _translator.Get("exercises.melodicNatural");
        MelodicMinorDowns[(int)MelodicMinorDown.AsUp].Title = _translator.Get("exercises.melodicAsUp");
    }

    private void OnRootGeneratorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RootGeneratorViewModel.FlatSixth))
        {
            Show();
        }
    }

    /// <summary>Ab Werk ist nur die erste, einfachste Gruppe offen.</summary>
    private MotionGroup Group(string name, IReadOnlyList<ScaleMotion> motions) => new(
        name,
        new Foldout(_memory, $"scales.motion.{name}", isOpenByDefault: name == "stepwise"),
        [.. motions.Select(motion => new OptionChoice((int)motion, _ => Change(scales => scales.WithMotion(motion))))]);

    /// <summary>Ab Werk sind nur Dur und Moll offen.</summary>
    private ScaleGroup Group(string name, IReadOnlyList<ScaleKind> kinds) =>
        new(name, new Foldout(_memory, $"scales.{name}", isOpenByDefault: name == "majorAndMinor"), [.. kinds.Select(kind => name == ModesGroup && ModeNames.ContainsKey(kind) ? Twin(kind) : Scales.Single(choice => choice.Value.Equals(kind)))]);

    /// <summary>
    /// Dieselbe Tonleiter noch einmal unter ihrem Namen als Kirchentonleiter: Wählt man die eine an oder ab, folgt die andere.
    /// </summary>
    private Choice Twin(ScaleKind kind)
    {
        var scale = Scales.Single(choice => choice.Value.Equals(kind));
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

    private static List<OptionChoice> Options<T>(Action<T> select)
        where T : struct, Enum =>
        [.. Enum.GetValues<T>().Select(value => new OptionChoice(Convert.ToInt32(value, null), _ => select(value)))];

    private static void Mark(IReadOnlyList<OptionChoice> options, int value)
    {
        foreach (var option in options)
        {
            option.IsSelected = option.Value == value;
        }
    }

    private static string Name<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
}
