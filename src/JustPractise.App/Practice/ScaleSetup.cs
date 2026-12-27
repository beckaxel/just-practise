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

/// <summary>Eine Gruppe von Bewegungen mit Überschrift, z. B. die schrittweisen.</summary>
/// <param name="Name">der Schlüssel der Überschrift</param>
public sealed record MotionGroup(string Name, Foldout Header, IReadOnlyList<OptionChoice> Motions);

/// <summary>
/// Die Einstellungen der Tonleiterübung in drei Schritten: erst die Grundtöne, dann die
/// Tonleitern (je eine oder mehrere, jede Kombination ist eine Aufgabe), zuletzt, wie es durch die
/// Tonleiter geht und wie schwierig der Rhythmus ist. Ein Notenbeispiel zeigt, was das bedeutet.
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

    private readonly ExerciseStore _store;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly InstrumentScope _scope;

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
        Roots = new RootChoice(translator, rootGenerator, OnChosen, Show);
        Scales = new ScaleSelection(memory, OnChosen);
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
                Roots.Describe();
                Scales.Describe(translator);
                ShowTexts();
                Show();
            }
        };
        scope.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(InstrumentScope.Range))
            {
                Show();
            }
        };
        Scales.Describe(translator);
        ShowTexts();
        Load();
    }

    /// <summary>Was gilt, in der Form der neuen Oberfläche.</summary>
    public ScaleExerciseSettings Value => _store.Value.Scales.ForPractice();

    public int StepCount => 3;

    /// <summary>0: der Grundton, 1: die Tonleitern, 2: Bewegung, Umfang und Rhythmus.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRootStep), nameof(IsScaleStep), nameof(IsMotionStep))]
    public partial int StepIndex { get; set; }

    public bool IsRootStep => StepIndex == 0;

    public bool IsScaleStep => StepIndex == 1;

    public bool IsMotionStep => StepIndex == 2;

    public bool IsStepComplete => IsRootStep ? Roots.Selected.Count > 0 : IsComplete;

    public RootChoice Roots { get; }

    public ScaleSelection Scales { get; }

    public IReadOnlyList<MotionGroup> MotionGroups { get; }

    /// <summary>Alle Bewegungen, von leicht nach schwer.</summary>
    public IReadOnlyList<OptionChoice> Motions { get; }

    public IReadOnlyList<OptionChoice> Octaves { get; }

    public IReadOnlyList<OptionChoice> Levels { get; }

    public IReadOnlyList<OptionChoice> MelodicMinorDowns { get; }

    /// <summary>Der Anfang von C-Dur mit der gewählten Bewegung und dem gewählten Rhythmus.</summary>
    [ObservableProperty]
    public partial ScaleScore? Example { get; private set; }

    /// <summary>Das Beispiel steht in Noten.</summary>
    public string ExampleText => "";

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

    /// <summary>Die Aufgaben eines Durchlaufs, jede einmal.</summary>
    public IReadOnlyList<string> Tasks => ScaleTask.All(Roots.Selected, Scales.Selected);

    public int TaskCount => Roots.Selected.Count * Scales.Selected.Count;

    public event EventHandler? Changed;

    public void Load()
    {
        var settings = Value;
        Roots.Load(settings.Roots);
        Scales.Show(settings.EffectiveScales, settings.Expert ?? false);
        Show();
    }

    /// <summary>Grundtöne oder Tonleitern wurden an- oder abgewählt; eine leere Auswahl wird nicht gespeichert.</summary>
    private void OnChosen() => Change(scales =>
    {
        scales = scales.WithRoots(Roots.Store).WithExpert(Scales.IsExpert);
        return Scales.Selected.Count > 0 ? scales.WithScales(Scales.Stored) : scales;
    });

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
        var roots = Roots.Selected;
        var kinds = Scales.Selected;
        Mark(Motions, (int)settings.EffectiveMotion);
        ShowRange(settings, roots, kinds);
        Mark(Levels, settings.EffectiveLevel);
        Mark(MelodicMinorDowns, (int)settings.EffectiveMelodicMinorDown);
        foreach (var group in MotionGroups)
        {
            group.Header.Selection = group.Motions.SingleOrDefault(motion => motion.IsSelected)?.Title ?? "";
        }

        ShowsMelodicMinorDown = kinds.Contains(ScaleKind.MelodicMinor);
        ShowsIntervalHint = settings.EffectiveMotion is ScaleMotion.Thirds or ScaleMotion.Fourths or ScaleMotion.Triads or ScaleMotion.SeventhChords
            && kinds.Any(kind => ScaleKinds.Degrees(kind, descending: false).Count != 7);
        IsComplete = roots.Count > 0 && kinds.Count > 0;
        MissingText = roots.Count == 0 ? Roots.MissingText
            : kinds.Count == 0 ? _translator.Get("practice.scales.noScale")
            : "";
        Example = MakeExample(settings);
        Summary = MakeSummary(settings, kinds);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Zwei Oktaven stehen nur zur Wahl, wenn wenigstens eine der gewählten Tonleitern so in den Tonumfang passt; die
    /// übrigen kommen dann über eine. Gemerkt bleibt der Wunsch, z. B. bis andere Grundtöne gewählt sind.
    /// </summary>
    private void ShowRange(ScaleExerciseSettings settings, IReadOnlyList<int> roots, IReadOnlyList<ScaleKind> kinds)
    {
        roots = roots.Count > 0 ? roots : KeyDeck.Circle;
        kinds = kinds.Count > 0 ? kinds : ScaleKinds.All;
        var fits = roots
            .SelectMany(root => kinds.Select(kind => ScaleExercise.FitsTwoOctaves(new ScaleTask(root, kind), settings, _rootGenerator.FlatSixth, _scope.Range)))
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

    private string MakeSummary(ScaleExerciseSettings settings, IReadOnlyList<ScaleKind> kinds)
    {
        var parts = new List<string>
        {
            Roots.Summary,
            kinds.Count > NamesInSummary ? Count("practice.scales.scaleCount", kinds.Count)
                : string.Join(", ", kinds.Select(kind => ScaleSelection.Name(kind, _translator))),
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
        foreach (var group in MotionGroups)
        {
            group.Header.Title = _translator.Get($"practice.scales.motionGroup.{group.Name}");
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

    /// <summary>Ab Werk ist nur die erste, einfachste Gruppe offen.</summary>
    private MotionGroup Group(string name, IReadOnlyList<ScaleMotion> motions) => new(
        name,
        new Foldout(_memory, $"scales.motion.{name}", isOpenByDefault: name == "stepwise"),
        [.. motions.Select(motion => new OptionChoice((int)motion, _ => Change(scales => scales.WithMotion(motion))))]);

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
