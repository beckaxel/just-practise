using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Practice;
using JustPractise.App.Tests.Exercises;
using JustPractise.App.Tests.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Keys;

public sealed class CircleOfFifthsViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly FakeTones _tones = new();
    private readonly SteppedTime _time = new();
    private readonly RootGeneratorViewModel _cards;
    private readonly ClefChoice _clef;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("en-US"));

    public CircleOfFifthsViewModelTests()
    {
        _settings = new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
        _cards = new RootGeneratorViewModel(_settings, _translator, new Random(1));
        _clef = new ClefChoice(new ExerciseStore(_settings, new InstrumentScope()), new InstrumentScope(), _translator);
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private CircleOfFifthsViewModel Create()
    {
        var store = new ExerciseStore(_settings, new InstrumentScope());
        var sound = new ExerciseSound(_settings, store, _memory, _translator, _tones, new FakeMidi(), _time);
        return new CircleOfFifthsViewModel(_settings, _translator, _cards, sound, _clef, new InstrumentScope(), new Random(3));
    }

    private static void Choose(CircleOfFifthsViewModel circle, int root, bool minor) =>
        circle.ChooseCommand.Execute(circle.Fields.Single(field => field.Root == root && field.IsMinor == minor));

    private static string Names(CircleOfFifthsViewModel circle) => string.Join(' ', circle.Staff!.Notes.Select(note => note.Name));

    [Fact]
    public void StartsWithCMajorAndItsChords()
    {
        var circle = Create();
        Assert.Equal(("C-Dur", "C D E F G A H C"), (circle.TitleText, Names(circle)));
        Assert.Equal(
            [(ChordKind.Major, "C E G C"), (ChordKind.Minor, "C E♭ G C"), (ChordKind.DominantSeventh, "C E G B"), (ChordKind.MajorSeventh, "C E G H")],
            circle.Chords.Select(chord => (chord.Kind, chord.Notes)));
        Assert.Equal("C", circle.Fields.Single(field => field.IsSelected).Label);
    }

    [Fact]
    public void ChoosingInTheCircleGivesTheKey()
    {
        var circle = Create();
        Choose(circle, 3, minor: false);
        Assert.Equal(("E♭-Dur", -3, "E♭ F G A♭ B C D E♭"), (circle.TitleText, circle.Staff!.Fifths, Names(circle)));
        Assert.All(circle.Staff!.Notes, note => Assert.Null(note.Accidental));
        Choose(circle, 0, minor: true);
        Assert.Equal(("c-Moll", "Moll (natürlich)"), (circle.TitleText, circle.ScaleText));
    }

    [Fact]
    public void ChoosingInTheCircleGivesMajorOrMinorAgain()
    {
        var circle = Create();
        circle.UseKindCommand.Execute(ScaleKind.Dorian);
        Assert.Equal(("C Dorisch", "Dorisch"), (circle.TitleText, circle.ScaleText));
        Choose(circle, 2, minor: true);
        Assert.Equal(new ScaleTask(2, ScaleKind.NaturalMinor), circle.Scale);
        circle.UseKindCommand.Execute(ScaleKind.Lydian);
        Choose(circle, 2, minor: false);
        Assert.Equal(new ScaleTask(2, ScaleKind.Major), circle.Scale);
    }

    [Fact]
    public void GoesAroundTheCircleWithTheSameScale()
    {
        var circle = Create();
        circle.BackCommand.Execute(null);
        Assert.Equal(new ScaleTask(5, ScaleKind.Major), circle.Scale);
        circle.UseKindCommand.Execute(ScaleKind.Dorian);
        circle.ForwardCommand.Execute(null);
        circle.ForwardCommand.Execute(null);
        Assert.Equal(new ScaleTask(7, ScaleKind.Dorian), circle.Scale);
    }

    [Fact]
    public void TheChurchModesComeLastAndComplete()
    {
        var circle = Create();
        Assert.Equal("Kirchentonleitern (Modi)", circle.Groups[^1].Title);
        Assert.Equal(ScaleKinds.Modes, circle.Groups[^1].Scales.Select(scale => scale.Kind));
        Assert.Equal(ScaleKinds.All.Order(), circle.Groups.SelectMany(group => group.Scales).Select(scale => scale.Kind).Distinct().Order());
        Assert.Equal(["Dur", "Ionisch (= Dur)"], circle.Groups.SelectMany(group => group.Scales).Where(scale => scale.IsSelected).Select(scale => scale.Title));
    }

    [Fact]
    public void TheChordsAreWrittenOnTheLowestNoteOfTheScale()
    {
        var circle = Create();
        Choose(circle, 3, minor: false);
        Assert.Equal([new(30, -1), new(32, 0), new(34, -1), new(36, -1)], circle.Chords[2].Written); // E♭ G B♭ D♭
    }

    [Fact]
    public void ShowsOnlyAccidentalsTheKeySignatureLacks()
    {
        var circle = Create();
        Choose(circle, 9, minor: true);
        circle.UseKindCommand.Execute(ScaleKind.HarmonicMinor);
        Assert.Equal(1, Assert.Single(circle.Staff!.Notes, note => note.Accidental is not null).Accidental);
    }

    [Fact]
    public void TheRandomKeyIsOneThatHasNotComeUpYet()
    {
        var circle = Create();
        Choose(circle, 7, minor: false);
        Assert.Equal([0, 7], Used(circle));
        var roots = new List<int>();
        for (var i = 0; i < 10; i++)
        {
            circle.Draw();
            roots.Add(circle.Scale.Root);
        }

        Assert.Equal(10, roots.Except([0, 7]).Count());
        Assert.Equal(12, Used(circle).Length);
        Assert.Equal(11, circle.Fields.Count(field => field is { IsMinor: true, IsFresh: true }) - 1); // Moll zählt für sich

        var last = circle.Scale.Root;
        circle.Draw(); // von vorn
        Assert.NotEqual(last, circle.Scale.Root);
        Assert.Equal(new[] { last, circle.Scale.Root }.Order(), Used(circle).Order());
    }

    [Fact]
    public void RemembersTheScaleAndWhatHasComeUp()
    {
        Choose(Create(), 7, minor: true);
        var again = Create();
        Assert.Equal(new ScaleTask(7, ScaleKind.NaturalMinor), again.Scale);
        Assert.Equal([0, 7], again.Fields.Where(field => field.IsUsed).Select(field => field.Root));
    }

    private static int[] Used(CircleOfFifthsViewModel circle) =>
        [.. circle.Fields.Where(field => field is { IsMinor: false, IsUsed: true }).Select(field => field.Root)];

    [Fact]
    public void ReadsLikeTheInstrumentAndSoundsTransposed()
    {
        _settings.Update(settings => settings with { Tuner = settings.Tuner with { TransposeSemitones = 9 } });
        var circle = Create();
        Assert.Equal("C-Dur", circle.TitleText);
        Assert.Equal("in E♭ · klingend E♭-Dur", circle.TranspositionText);

        circle.PlayTogetherCommand.Execute(circle.Chords[0]);
        circle.PlayTogetherCommand.Execute(circle.Chords[2]);
        Assert.Equal([51, 55, 58, 63, 51, 55, 58, 61], _tones.Played.Select(hertz => (int)Math.Round(69 + (12 * Math.Log2(hertz / 440)))));
    }

    [Fact]
    public void ABrokenChordBringsItsTonesOneAfterTheOther()
    {
        var circle = Create();
        circle.PlayBrokenCommand.Execute(circle.Chords[0]);
        Assert.Single(_tones.Played);
        for (var count = 2; count <= 4; count++)
        {
            circle.Tick();
            Assert.Equal(count - 1, _tones.Played.Count); // noch nicht dran
            _time.Advance(TimeSpan.FromSeconds(1));
            circle.Tick();
            Assert.Equal(count, _tones.Played.Count);
        }

        Assert.Equal(_tones.Played.Order(), _tones.Played);
        Assert.Equal(2 * _tones.Played[0], _tones.Played[3], 3);

        circle.PlayBrokenCommand.Execute(circle.Chords[1]);
        circle.SwitchOff();
        _time.Advance(TimeSpan.FromSeconds(1));
        circle.Tick();
        Assert.Equal(5, _tones.Played.Count);
    }

    [Fact]
    public void PlaysTheScaleUpwardsOrStopsIt()
    {
        var circle = Create();
        circle.PlayScaleCommand.Execute(null);
        for (var i = 0; i < 7; i++)
        {
            Assert.True(circle.IsScalePlaying);
            _time.Advance(TimeSpan.FromSeconds(0.5));
            circle.Tick();
        }

        Assert.False(circle.IsScalePlaying);
        Assert.Equal([60, 62, 64, 65, 67, 69, 71, 72], _tones.Played.Select(hertz => (int)Math.Round(69 + (12 * Math.Log2(hertz / 440)))));

        circle.PlayScaleCommand.Execute(null);
        circle.PlayScaleCommand.Execute(null); // hält an
        Assert.False(circle.IsScalePlaying);
        circle.PlayScaleCommand.Execute(null);
        circle.ForwardCommand.Execute(null); // jetzt steht eine andere Tonleiter da
        Assert.False(circle.IsScalePlaying);
        _time.Advance(TimeSpan.FromSeconds(1));
        circle.Tick();
        Assert.Equal(10, _tones.Played.Count);
    }

    [Fact]
    public void FollowsClefAndSpelling()
    {
        var circle = Create();
        Choose(circle, 6, minor: false);
        Assert.Equal("F♯-Dur", circle.TitleText);
        _cards.FlatSixth = true;
        Assert.Equal(("G♭-Dur", -6), (circle.TitleText, circle.Staff!.Fifths));
        _clef.Options.Choose((int)Clef.Bass);
        Assert.Equal(Clef.Bass, circle.Staff.Clef);
    }
}
