using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.App.Practice;
using JustPractise.App.Shell;
using JustPractise.Core.Exercises;
using JustPractise.Core.Instruments;
using JustPractise.Core.Keys;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Core.Tuner;
using JustPractise.Storage;

namespace JustPractise.App.Keys;

/// <summary>Ein Feld im Zirkel: eine Tonart, außen Dur, innen Moll.</summary>
/// <param name="root">der notierte Grundton als Tonklasse, 0 = C</param>
/// <param name="position">die Stelle im Uhrzeigersinn, 0 steht oben</param>
public sealed partial class CircleField(int root, bool isMinor, int position) : ObservableObject
{
    public int Root { get; } = root;

    public bool IsMinor { get; } = isMinor;

    public int Position { get; } = position;

    /// <summary>Kurz, wie es im Feld steht: „E♭“ oder „c“.</summary>
    [ObservableProperty]
    public partial string Label { get; set; } = "";

    /// <summary>Ausgeschrieben, z. B. „E♭-Dur“.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = "";

    /// <summary>Die Vorzeichen, z. B. „3♯“; nur außen, denn innen sind es dieselben.</summary>
    [ObservableProperty]
    public partial string Signature { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFresh))]
    public partial bool IsSelected { get; set; }

    /// <summary>War in dieser Runde schon dran; der Zufall wählt sie nicht mehr.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFresh))]
    public partial bool IsUsed { get; set; }

    /// <summary>Farbig: Sie war noch nicht dran.</summary>
    public bool IsFresh => !IsUsed && !IsSelected;

    /// <summary>Die Tonart als Dur- oder natürliche Molltonleiter.</summary>
    public ScaleTask Key => new(Root, IsMinor ? ScaleKind.NaturalMinor : ScaleKind.Major);
}

/// <summary>Eine Tonleiter im Dropdown.</summary>
/// <param name="titleKey">unter welchem Schlüssel ihr Name steht; ohne Angabe ihr üblicher</param>
public sealed partial class ScaleEntry(ScaleKind kind, string? titleKey = null) : ObservableObject
{
    public ScaleKind Kind { get; } = kind;

    public string? TitleKey { get; } = titleKey;

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>Zusammengehörige Tonleitern im Dropdown, z. B. die Kirchentonleitern.</summary>
public sealed partial class ScaleGroup(string titleKey, IEnumerable<ScaleEntry> scales) : ObservableObject
{
    public string TitleKey { get; } = titleKey;

    public IReadOnlyList<ScaleEntry> Scales { get; } = [.. scales];

    [ObservableProperty]
    public partial string Title { get; set; } = "";
}

/// <summary>Ein Akkord: Symbol, Noten und Tonnamen.</summary>
/// <param name="Notes">die Tonnamen von unten nach oben, z. B. „C E G B“</param>
/// <param name="Tip">z. B. „C7 anhören“</param>
/// <param name="Tonic">der Grundton der Tonleiter, als MIDI-Nummer wie geschrieben</param>
/// <param name="Degree">die Stufe, z. B. „ii“; bei den Akkorden auf dem Grundton leer</param>
public sealed record ChordCard(
    ChordKind Kind, string Root, IReadOnlyList<WrittenNote> Written, Clef Clef, string Notes, string Tip, int Tonic, string Degree = "")
{
    /// <summary>Die Noten aller Akkorde auf dem Grundton; bei den Stufen ohne Bedeutung.</summary>
    public IReadOnlyList<WrittenNote> Row { get; init; } = Written;

    /// <summary>Bei den Stufen stehen die Tonnamen nicht dabei; der Hinweis nennt sie, z. B. „Fm anhören: F A♭ C“.</summary>
    public string TipWithNotes => $"{Tip}: {Notes}";

    /// <summary>Die Töne als Halbtöne über dem Grundton der Tonleiter: So klingen die Stufen von unten nach oben.</summary>
    public IReadOnlyList<int> Semitones { get; } = [.. Written.Select(note => note.Midi - Tonic)];
}

/// <summary>
/// Der Quintenzirkel: Man wählt eine Tonart, geht im Zirkel weiter oder nimmt eine zufällige und sieht in Tabs ihre Tonleiter in Noten mit den
/// Dreiklängen auf ihren Stufen und die typischen Akkorde auf ihrem Grundton; im dritten übt man sie mit dem Trainer. Alles steht so da, wie das gewählte Instrument es liest; Akkorde klingen entsprechend transponiert.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class CircleOfFifthsViewModel : ObservableObject, ITool
{
    /// <summary>Die typischen Akkorde, die wichtigsten zuerst; je vier passen auch in schmalen Fenstern in eine Reihe.</summary>
    private static readonly ChordKind[] ChordKinds =
    [
        ChordKind.Major, ChordKind.Minor, ChordKind.DominantSeventh, ChordKind.MajorSeventh,
        ChordKind.MinorSeventh, ChordKind.Sixth, ChordKind.MinorSixth, ChordKind.Sus4,
        ChordKind.Diminished, ChordKind.HalfDiminished, ChordKind.DiminishedSeventh, ChordKind.Augmented,
    ];

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly ExerciseSound _sound;
    private readonly ClefChoice _clef;
    private readonly InstrumentScope _scope;
    private readonly Random _random;
    private readonly HashSet<ScaleTask> _used;
    private ScaleTask _scale;

    /// <param name="rootGenerator">sagt hier nur, ob es F♯ oder G♭ heißt</param>
    public CircleOfFifthsViewModel(
        DataFileKeeper<AppSettings> settings,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ExerciseSound sound,
        ClefChoice clef,
        InstrumentScope scope,
        ScaleTrainer trainer,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(rootGenerator);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(clef);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(trainer);
        _settings = settings;
        _translator = translator;
        _rootGenerator = rootGenerator;
        _sound = sound;
        _clef = clef;
        _scope = scope;
        Trainer = trainer;
        _random = random ?? Random.Shared;
        _scale = settings.Value.CircleOfFifths.EffectiveScale;
        _used = [.. settings.Value.CircleOfFifths.UsedKeys];
        Tab = settings.Value.CircleOfFifths.EffectiveTab;
        Fields =
        [
            .. KeyDeck.Circle.Select((root, position) => new CircleField(root, isMinor: false, position)),
            .. KeyDeck.Circle.Select((root, position) => new CircleField((root + 9) % 12, isMinor: true, position)),
        ];
        _used.Add(Selected.Key);
        Groups =
        [
            Group("majorAndMinor", ScaleKinds.MajorAndMinor),
            Group("pentatonicAndBlues", ScaleKinds.PentatonicAndBlues),
            Group("jazzAndSymmetric", ScaleKinds.JazzAndSymmetric),

            // Vollständig, also auch noch einmal Dur und Moll unter ihren Namen als Kirchentonleitern.
            new ScaleGroup("practice.scales.group.modes", ScaleKinds.Modes.Select(kind => new ScaleEntry(kind, kind switch
            {
                ScaleKind.Major => "practice.scales.mode.ionian",
                ScaleKind.NaturalMinor => "practice.scales.mode.aeolian",
                _ => null,
            }))),
        ];
        ShowWhen(translator, nameof(Translator.Language));
        ShowWhen(rootGenerator, nameof(RootGeneratorViewModel.FlatSixth));
        ShowWhen(clef, nameof(ClefChoice.Value));
        ShowWhen(scope, nameof(InstrumentScope.Range));
        Show();
    }

    /// <summary>Erst die zwölf Dur-, dann die zwölf Molltonarten.</summary>
    public IReadOnlyList<CircleField> Fields { get; }

    /// <summary>Alle Tonleitern des Dropdowns.</summary>
    public IReadOnlyList<ScaleGroup> Groups { get; }

    /// <summary>Notierter Grundton und Tonleiter.</summary>
    public ScaleTask Scale => _scale;

    /// <summary>Der Grundton wie im Zirkel, z. B. „E♭“ oder „c“.</summary>
    [ObservableProperty]
    public partial string RootText { get; private set; } = "";

    /// <summary>Die Tonleiter, z. B. „Dur“ oder „Dorisch“.</summary>
    [ObservableProperty]
    public partial string KindText { get; private set; } = "";

    /// <summary>Beides zusammen, z. B. „E♭-Dur“ oder „D Dorisch“.</summary>
    [ObservableProperty]
    public partial string TitleText { get; private set; } = "";

    /// <summary>Dieselbe Tonleiter auf allen zwölf Grundtönen; danach richtet sich der Platz für <see cref="TitleText"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> RingTitles { get; private set; } = [];

    /// <summary>Bei transponierender Stimmung, z. B. „in E♭ · klingend F Dur“; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTranspositionText))]
    public partial string TranspositionText { get; private set; } = "";

    /// <summary>Kurz für die Ecke am Zirkel: der klingende Grundton, z. B. „F“; Dur oder Moll ist wie in der Mitte.</summary>
    [ObservableProperty]
    public partial string SoundingRoot { get; private set; } = "";

    public bool HasTranspositionText => TranspositionText.Length > 0;

    /// <summary>Die gewählte Tonleiter, wie sie im Dropdown heißt.</summary>
    [ObservableProperty]
    public partial string ScaleText { get; private set; } = "";

    /// <summary>Übt die gewählte Tonleiter, in seinem eigenen Tab.</summary>
    public ScaleTrainer Trainer { get; }

    [ObservableProperty]
    public partial StaffScale? Staff { get; private set; }

    /// <summary>Die leitereigenen Dreiklänge auf allen sieben Stufen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChordCard> DegreeChords { get; private set; } = [];

    /// <summary>Dieselben in Noten, in einem Notensystem unter der Tonleiter.</summary>
    [ObservableProperty]
    public partial StaffDegrees? DegreeStaff { get; private set; }

    /// <summary>Aus welcher Tonleiter sie kommen, wenn es nicht die gewählte ist, z. B. bei Blues; sonst leer.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDegreesText))]
    public partial string DegreesText { get; private set; } = "";

    public bool HasDegreesText => DegreesText.Length > 0;

    /// <summary>Die typischen Akkorde auf dem Grundton.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChordCard> Chords { get; private set; } = [];

    /// <summary>Die Überschrift dieser Akkorde, z. B. „Akkorde auf E♭“.</summary>
    [ObservableProperty]
    public partial string RootTabText { get; private set; } = "";

    /// <summary>Was neben dem Zirkel zu sehen ist.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsScaleTab), nameof(IsRootTab), nameof(IsTrainerTab))]
    public partial CircleTab Tab { get; private set; }

    public bool IsScaleTab => Tab == CircleTab.Scale;

    public bool IsRootTab => Tab == CircleTab.Root;

    public bool IsTrainerTab => Tab == CircleTab.Trainer;

    /// <summary>Wechselt den Tab; was noch nachklingen sollte, kommt nicht mehr, denn sein Knopf ist nicht mehr zu sehen.</summary>
    [RelayCommand]
    private void ShowTab(CircleTab tab)
    {
        if (tab != Tab)
        {
            SwitchOff();
            Tab = tab;
            _settings.Update(settings => settings with { CircleOfFifths = settings.CircleOfFifths.WithTab(tab) });
        }
    }

    /// <summary>Wählt eine Tonart im Zirkel, außen in Dur, innen in Moll (natürlich).</summary>
    [RelayCommand]
    private void Choose(CircleField? field)
    {
        if (field is not null)
        {
            Use(field.Key);
        }
    }

    /// <summary>Im Uhrzeigersinn zur nächsten Tonart; die Tonleiter bleibt.</summary>
    [RelayCommand]
    private void Forward() => Step(1);

    [RelayCommand]
    private void Back() => Step(-1);

    /// <summary>
    /// Nimmt eine zufällige Tonart, die noch nicht dran war (Taste K); Dur oder Moll und die Tonleiter bleiben. Waren
    /// alle im Ring dran, beginnt er von vorn, und nur die jetzige zählt schon als benutzt.
    /// </summary>
    [RelayCommand]
    public void Draw()
    {
        var current = Selected;
        var ring = Fields.Where(field => field.IsMinor == current.IsMinor).ToList();
        if (ring.TrueForAll(field => _used.Contains(field.Key)))
        {
            _used.ExceptWith(ring.Select(field => field.Key));
            _used.Add(current.Key);
        }

        var left = ring.Where(field => !_used.Contains(field.Key)).ToList();
        Use(_scale with { Root = left[_random.Next(left.Count)].Root });
    }

    [RelayCommand]
    private void UseKind(ScaleKind kind) => Use(_scale with { Kind = kind });

    /// <summary>Die Tonleiter klingt gerade; an der Stelle des Wiedergabeknopfs steht dann einer zum Anhalten.</summary>
    [ObservableProperty]
    public partial bool IsScalePlaying { get; private set; }

    /// <summary>Spielt die Tonleiter Ton für Ton aufwärts, wie sie dasteht.</summary>
    [RelayCommand]
    private void PlayScaleUp() => PlayScale(downwards: false);

    /// <summary>Spielt sie abwärts; Moll melodisch klingt dabei klassisch wie Moll natürlich.</summary>
    [RelayCommand]
    private void PlayScaleDown() => PlayScale(downwards: true);

    [RelayCommand]
    private void StopScale() => SwitchOff();

    /// <summary>Alle Töne des Akkords zugleich.</summary>
    [RelayCommand]
    private void PlayTogether(ChordCard? chord)
    {
        if (chord is not null)
        {
            IsScalePlaying = false;
            _sound.Play(_scale.Root, chord.Semitones);
        }
    }

    /// <summary>Die Töne des Akkords nacheinander von unten nach oben; den ersten sofort, die übrigen bringt <see cref="Tick"/>.</summary>
    [RelayCommand]
    private void PlayUp(ChordCard? chord) => PlayBroken(chord, downwards: false);

    /// <summary>Die Töne des Akkords nacheinander von oben nach unten.</summary>
    [RelayCommand]
    private void PlayDown(ChordCard? chord) => PlayBroken(chord, downwards: true);

    /// <summary>Nur aufrufen, solange der Zirkel zu sehen ist; beim Üben sind die Übungen dafür zuständig.</summary>
    public void Tick()
    {
        _sound.Tick();
        IsScalePlaying &= _sound.HasFollowing;
        if (IsTrainerTab)
        {
            Trainer.Tick();
        }
    }

    /// <summary>Verschwindet der Zirkel oder wechselt die Tonart, kommen von Tonleiter und gebrochenem Akkord keine Töne mehr nach.</summary>
    public void SwitchOff()
    {
        _sound.CancelFollowing();
        IsScalePlaying = false;
    }

    /// <summary>Die Stimmung des Instruments ist eine andere: Es klingt anders, geschrieben ist es gleich.</summary>
    public void OnTranspositionChanged() => Show();

    ToolKind ITool.Kind => ToolKind.CircleOfFifths;

    void ITool.Trigger() => Draw();

    /// <summary>Das Feld der gewählten Tonart; eine Tonleiter mit kleiner Terz steht innen.</summary>
    private CircleField Selected => Fields.Single(item => item.Root == _scale.Root && item.IsMinor == ScaleKinds.IsMinor(_scale.Kind));

    private static ScaleGroup Group(string name, IReadOnlyList<ScaleKind> kinds) =>
        new($"practice.scales.group.{name}", kinds.Select(kind => new ScaleEntry(kind)));

    private void PlayScale(bool downwards)
    {
        var semitones = ScaleKinds.Degrees(_scale.Kind, descending: downwards).Select(degree => degree.Semitones).Append(12);
        _sound.PlayScale(_scale.Root, InOrder(semitones, downwards));
        IsScalePlaying = true;
    }

    private void PlayBroken(ChordCard? chord, bool downwards)
    {
        if (chord is not null)
        {
            IsScalePlaying = false;
            _sound.PlayInSequence(_scale.Root, InOrder(chord.Semitones, downwards));
        }
    }

    private static int[] InOrder(IEnumerable<int> upwards, bool downwards) => [.. downwards ? upwards.Reverse() : upwards];

    private void Step(int by)
    {
        var current = Selected;
        var position = (current.Position + by + KeyDeck.Circle.Count) % KeyDeck.Circle.Count;
        Use(_scale with { Root = Fields.Single(field => field.Position == position && field.IsMinor == current.IsMinor).Root });
    }

    private void ShowWhen(INotifyPropertyChanged source, string property) => source.PropertyChanged += (_, e) =>
    {
        if (e.PropertyName == property)
        {
            Show();
        }
    };

    private void Use(ScaleTask scale)
    {
        if (scale == _scale)
        {
            return;
        }

        SwitchOff();
        _scale = scale;
        _used.Add(Selected.Key);
        _settings.Update(settings => settings with { CircleOfFifths = settings.CircleOfFifths.WithScale(scale).WithUsed(_used) });
        Show();
    }

    private void Show()
    {
        var naming = _translator.NoteNaming;
        var flatSixth = _rootGenerator.FlatSixth;
        var (root, kind) = _scale;
        var written = ScaleKinds.Root(root, kind, flatSixth);
        var fifths = ScaleKinds.KeySignature(root, kind, flatSixth);

        RootText = KeyRoot(root, kind);
        KindText = KindName(kind);
        TitleText = Title(root, kind);
        RingTitles = [.. Enumerable.Range(0, 12).Select(other => Title(other, kind))];
        ScaleText = ScaleSelection.Name(kind, _translator);

        var transposition = _settings.Value.Tuner.EffectiveTransposeSemitones;
        var sounding = ((root - transposition) % 12 + 12) % 12;
        SoundingRoot = KeyRoot(sounding, kind);
        TranspositionText = transposition == 0 ? "" : _translator.Format("exercises.scales.transposed", new Dictionary<string, object?>
        {
            ["key"] = TuningName.Display(transposition, naming),
            ["scale"] = Title(sounding, kind),
        });

        var notes = ScaleNotes.Up(written, kind, _clef.Value, _scope.Range);
        Staff = StaffScale.Create(notes, _clef.Value, fifths, naming);
        Chords = InRow(ChordKinds.Select(chord => RootCard(chord, notes[0])));
        RootTabText = _translator.Format("circle.tabs.root", new Dictionary<string, object?> { ["root"] = notes[0].Spelled.Name(naming) });

        var source = ScaleTriads.Source(kind);
        var tonic = source == kind ? notes[0] : ScaleNotes.Up(ScaleKinds.Root(root, source, flatSixth), source, _clef.Value, _scope.Range)[0];
        var triads = ScaleTriads.Create(tonic, source);
        DegreeChords = [.. triads.Select(triad => Card(triad.Kind, triad.Notes, tonic, triad.Degree))];
        DegreeStaff = StaffDegrees.Create(triads.Select(triad => triad.Notes), _clef.Value, ScaleKinds.KeySignature(root, source, flatSixth));
        DegreesText = source == kind ? "" : _translator.Format("circle.degreesOf", new Dictionary<string, object?> { ["scale"] = Title(root, source) });

        Trainer.Show(_scale);

        foreach (var field in Fields)
        {
            var fieldKind = field.IsMinor ? ScaleKind.NaturalMinor : ScaleKind.Major;
            field.Label = KeyRoot(field.Root, fieldKind) + (field.IsMinor && naming != NoteNaming.German ? "m" : "");
            field.Name = Title(field.Root, fieldKind);
            field.Signature = field.IsMinor ? "" : Count(ScaleKinds.KeySignature(field.Root, fieldKind, flatSixth));
            field.IsSelected = field == Selected;
            field.IsUsed = _used.Contains(field.Key);
        }

        foreach (var group in Groups)
        {
            group.Title = _translator.Get(group.TitleKey);
            foreach (var scale in group.Scales)
            {
                scale.Title = scale.TitleKey is { } key ? _translator.Get(key) : ScaleSelection.Name(scale.Kind, _translator);
                scale.IsSelected = scale.Kind == kind;
            }
        }
    }

    /// <summary>Der Akkord steht auf dem untersten Ton der Tonleiter, immer mit vier Tönen: Ein Dreiklang wiederholt oben den Grundton.</summary>
    private ChordCard RootCard(ChordKind chord, WrittenNote root)
    {
        var notes = Core.Exercises.Chords.Notes(root, chord);
        return Card(chord, notes.Count == 3 ? [.. notes, root with { Step = root.Step + 7 }] : notes, root);
    }

    private static IReadOnlyList<ChordCard> InRow(IEnumerable<ChordCard> chords)
    {
        var cards = chords.ToList();
        var row = cards.SelectMany(card => card.Written).ToList();
        return [.. cards.Select(card => card with { Row = row })];
    }

    private ChordCard Card(ChordKind chord, IReadOnlyList<WrittenNote> notes, WrittenNote tonic, string degree = "")
    {
        var naming = _translator.NoteNaming;
        var name = notes[0].Spelled.Name(naming);
        var tip = _translator.Format("circle.playChord", new Dictionary<string, object?> { ["chord"] = name + Core.Exercises.Chords.Symbol(chord) });
        return new ChordCard(chord, name, notes, _clef.Value, string.Join(' ', notes.Select(note => note.Spelled.Name(naming))), tip, tonic.Midi, degree);
    }

    /// <summary>Dur und Moll wie im Player („E♭-Dur“, „c-Moll“), alle anderen wie in der Tonleiterübung („D Dorisch“).</summary>
    private string Title(int root, ScaleKind kind) => kind is ScaleKind.Major or ScaleKind.NaturalMinor
        ? _translator.Format(kind == ScaleKind.Major ? "player.majorKey" : "player.minorKey", new Dictionary<string, object?> { ["root"] = KeyRoot(root, kind) })
        : $"{KeyRoot(root, kind)} {KindName(kind)}";

    private string KindName(ScaleKind kind) => kind switch
    {
        ScaleKind.Major => _translator.Get("circle.major"),
        ScaleKind.NaturalMinor => _translator.Get("circle.minor"),
        _ => ScaleSelection.Name(kind, _translator),
    };

    /// <summary>Der Grundton einer Tonart; Molltonarten stehen auf Deutsch klein da.</summary>
    private string KeyRoot(int root, ScaleKind kind)
    {
        var name = ScaleKinds.Root(root, kind, _rootGenerator.FlatSixth).Name(_translator.NoteNaming);
        return kind == ScaleKind.NaturalMinor && _translator.NoteNaming == NoteNaming.German ? char.ToLowerInvariant(name[0]) + name[1..] : name;
    }

    /// <summary>Z. B. „3♯“; ohne Vorzeichen leer.</summary>
    private static string Count(int fifths) => fifths == 0 ? "" : $"{Math.Abs(fifths)}{(fifths > 0 ? '♯' : '♭')}";
}
