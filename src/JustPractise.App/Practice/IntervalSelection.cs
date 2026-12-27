using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Eine Stufe der <see cref="IntervalSelection"/>, z. B. die Terzen, eine Spalte. Es gibt entweder <paramref name="major"/>
/// und <paramref name="minor"/> oder nur <paramref name="perfect"/>; eine verminderte Prime gibt es nicht.
/// </summary>
/// <param name="name">unter diesem Schlüssel steht ihr Name</param>
public sealed partial class IntervalColumn(string name, Choice? augmented, Choice? major, Choice? minor, Choice? perfect, Choice? diminished)
    : ObservableObject
{
    public string Name { get; } = name;

    /// <summary>Ihr Name in der gewählten Sprache, z. B. „Terz“.</summary>
    [ObservableProperty]
    public partial string Title { get; set; } = "";

    public Choice? Augmented { get; } = augmented;

    public Choice? Major { get; } = major;

    public Choice? Minor { get; } = minor;

    public Choice? Perfect { get; } = perfect;

    public Choice? Diminished { get; } = diminished;

    public IEnumerable<Choice> Choices => new[] { Augmented, Major, Minor, Perfect, Diminished }.OfType<Choice>();
}

/// <summary>
/// Die Intervalle einer Übung mit Vorlagen dafür: die großen, kleinen und reinen bis zur Oktave, eine Spalte je Stufe.
/// „Mehr“ klappt die übermäßigen und verminderten und alle von der None bis zur Quartdezime dazu auf. Man darf alle
/// abwählen, um neu anzufangen; ob das reicht, entscheidet die Übung.
/// </summary>
public sealed partial class IntervalSelection : ObservableObject
{
    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Intervalle.</summary>
    internal const string NamePrefix = "exercises.interval.";

    /// <summary>Unter diesem Schlüssel plus Name stehen die Namen der Stufen, z. B. „Terz“.</summary>
    private const string DegreePrefix = "practice.intervals.degrees.";

    private readonly Action _changed;
    private readonly IReadOnlyList<Choice> _choices;
    private readonly IReadOnlyList<IntervalColumn> _simple;
    private bool _applying;

    /// <param name="settings">hier stehen die eigenen Vorlagen</param>
    /// <param name="memory">merkt sich, ob „Mehr“ aufgeklappt ist</param>
    /// <param name="changed">Der Übende hat etwas geändert.</param>
    public IntervalSelection(DataFileKeeper<AppSettings> settings, DataFileKeeper<DeviceMemory> memory, Translator translator, Action changed)
    {
        _changed = changed;
        More = new Foldout(memory, "intervals.more", isOpenByDefault: false);
        _choices = [.. Intervals.All.Select(kind => new Choice(kind, OnToggled) { Label = Intervals.Symbol(kind) })];
        _simple =
        [
            Perfect("prime", IntervalKind.SharpPrime, IntervalKind.Prime, null),
            Imperfect("second", IntervalKind.SharpSecond, IntervalKind.Second, IntervalKind.FlatSecond, IntervalKind.DoubleFlatSecond),
            Imperfect("third", IntervalKind.SharpThird, IntervalKind.Third, IntervalKind.FlatThird, IntervalKind.DoubleFlatThird),
            Perfect("fourth", IntervalKind.SharpFourth, IntervalKind.Fourth, IntervalKind.FlatFourth),
            Perfect("fifth", IntervalKind.SharpFifth, IntervalKind.Fifth, IntervalKind.FlatFifth),
            Imperfect("sixth", IntervalKind.SharpSixth, IntervalKind.Sixth, IntervalKind.FlatSixth, IntervalKind.DoubleFlatSixth),
            Imperfect("seventh", IntervalKind.SharpSeventh, IntervalKind.Seventh, IntervalKind.FlatSeventh, IntervalKind.DoubleFlatSeventh),
        ];
        Extensions =
        [
            Perfect("octave", IntervalKind.SharpOctave, IntervalKind.Octave, IntervalKind.FlatOctave),
            Imperfect("ninth", IntervalKind.SharpNinth, IntervalKind.Ninth, IntervalKind.FlatNinth, IntervalKind.DoubleFlatNinth),
            Imperfect("tenth", IntervalKind.SharpTenth, IntervalKind.Tenth, IntervalKind.FlatTenth, IntervalKind.DoubleFlatTenth),
            Perfect("eleventh", IntervalKind.SharpEleventh, IntervalKind.Eleventh, IntervalKind.FlatEleventh),
            Perfect("twelfth", IntervalKind.SharpTwelfth, IntervalKind.Twelfth, IntervalKind.FlatTwelfth),
            Imperfect("thirteenth", IntervalKind.SharpThirteenth, IntervalKind.Thirteenth, IntervalKind.FlatThirteenth, IntervalKind.DoubleFlatThirteenth),
            Imperfect("fourteenth", IntervalKind.SharpFourteenth, IntervalKind.Fourteenth, IntervalKind.FlatFourteenth, IntervalKind.DoubleFlatFourteenth),
        ];
        ShowColumns();
        Presets = new IntervalPresets(settings, translator, this);
        More.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Foldout.IsOpen))
            {
                ShowColumns();
                Presets.Refresh();
                changed(); // zugeklappt zählt nur, was zu sehen ist
            }
        };
    }

    public IntervalPresets Presets { get; }

    /// <summary>Der obere Block: Prime bis Septime, zugeklappt dazu rechts die Oktave.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<IntervalColumn> Columns { get; private set; } = [];

    /// <summary>Der untere Block: Oktave bis Quartdezime, dieselben Stufen eine Oktave höher; nur aufgeklappt zu sehen.</summary>
    public IReadOnlyList<IntervalColumn> Extensions { get; }

    /// <summary>
    /// Die übermäßigen, die verminderten und alle Intervalle über der Oktave, auf- oder zugeklappt. Zugeklappt
    /// zählen sie nicht; welche gewählt waren, bleibt still gemerkt, bis sie wieder zu sehen sind.
    /// </summary>
    public Foldout More { get; }

    /// <summary>Die gewählten Intervalle, kleinste zuerst: nur, was zu sehen ist. Nur sie kommen in der Übung dran.</summary>
    public IReadOnlyList<IntervalKind> Selected => [.. Remembered.Where(Shown.Contains)];

    /// <summary>Dazu die gewählten, die „Mehr“ gerade verbirgt; so wird die Auswahl gespeichert.</summary>
    public IReadOnlyList<IntervalKind> Remembered =>
        [.. _choices.Where(choice => choice.IsSelected).Select(choice => (IntervalKind)choice.Value)];

    /// <summary>
    /// Zeigt diese Auswahl, ohne sie als Änderung zu melden. Ist nichts davon zu sehen, sind es die Akkordtöne.
    /// </summary>
    public void Show(IReadOnlyList<IntervalKind> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        Set(selected);
        if (Selected.Count == 0)
        {
            Set([.. selected, .. IntervalPresets.ChordTones.Where(Shown.Contains)]);
        }

        Presets.Refresh();
    }

    /// <summary>Schreibt die Namen („kleine Terz“) in der gewählten Sprache dazu.</summary>
    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        foreach (var choice in _choices)
        {
            choice.Description = Name((IntervalKind)choice.Value, translator);
        }

        foreach (var column in _simple.Concat(Extensions))
        {
            column.Title = translator.Get(DegreePrefix + column.Name);
        }

        Presets.Describe();
    }

    internal static string Name(IntervalKind kind, Translator translator) =>
        translator.Get(NamePrefix + JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    /// <summary>Was gerade zu sehen ist.</summary>
    internal IReadOnlyList<IntervalKind> Shown => More.IsOpen ? Intervals.All : Intervals.Simple;

    /// <summary>Klappt „Mehr“ auf, wenn sonst nicht alle diese Intervalle zu sehen wären.</summary>
    internal void Reveal(IReadOnlyList<IntervalKind> intervals)
    {
        if (intervals.Except(Shown).Any())
        {
            More.ToggleCommand.Execute(null);
        }
    }

    /// <summary>Eine Vorlage betrifft nur, was zu sehen ist.</summary>
    internal void Choose(IReadOnlyList<IntervalKind> intervals)
    {
        Set([.. intervals.Where(Shown.Contains), .. Remembered.Except(Shown)]);
        Presets.Refresh();
        _changed();
    }

    private void Set(IReadOnlyList<IntervalKind> intervals)
    {
        _applying = true;
        foreach (var choice in _choices)
        {
            choice.IsSelected = intervals.Contains((IntervalKind)choice.Value);
        }

        _applying = false;
    }

    private void OnToggled()
    {
        if (!_applying)
        {
            Presets.Refresh();
            _changed();
        }
    }

    /// <summary>Die Oktave steht zugeklappt rechts neben der Septime, aufgeklappt vorn im zweiten Block unter der Prime.</summary>
    private void ShowColumns() => Columns = More.IsOpen ? _simple : [.. _simple, Extensions[0]];

    private IntervalColumn Imperfect(string name, IntervalKind augmented, IntervalKind major, IntervalKind minor, IntervalKind diminished) =>
        new(name, Find(augmented), Find(major), Find(minor), null, Find(diminished));

    private IntervalColumn Perfect(string name, IntervalKind augmented, IntervalKind perfect, IntervalKind? diminished) =>
        new(name, Find(augmented), null, null, Find(perfect), diminished is { } kind ? Find(kind) : null);

    private Choice Find(IntervalKind kind) => _choices.Single(choice => (IntervalKind)choice.Value == kind);
}
