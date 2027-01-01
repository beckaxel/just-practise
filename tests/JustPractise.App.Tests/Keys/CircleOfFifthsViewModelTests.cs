using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Practice;
using JustPractise.App.Tests.Exercises;
using JustPractise.App.Tests.Metronome;
using JustPractise.App.Tests.Tuner;
using JustPractise.Audio.Graph;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Keys;
using JustPractise.Core.Metronome;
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
    private readonly FakeMetronome _metronome = new();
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
        var trainer = new ScaleTrainer(_settings, _translator, _cards, _clef, new InstrumentScope(), _metronome, _time, new Random(3));
        return new CircleOfFifthsViewModel(_settings, _translator, _cards, sound, _clef, new InstrumentScope(), trainer, new Random(3));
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
            circle.Chords.Take(4).Select(chord => (chord.Kind, chord.Notes)));
        Assert.Equal(12, circle.Chords.Count);
        Assert.All(circle.Chords, chord => Assert.Equal(4, chord.Written.Count));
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
        Assert.Equal("E♭", circle.SoundingRoot);

        circle.PlayTogetherCommand.Execute(circle.Chords[0]);
        circle.PlayTogetherCommand.Execute(circle.Chords[2]);
        Assert.Equal([51, 55, 58, 63, 51, 55, 58, 61], _tones.Played.Select(hertz => (int)Math.Round(69 + (12 * Math.Log2(hertz / 440)))));
    }

    [Fact]
    public void ABrokenChordBringsItsTonesOneAfterTheOther()
    {
        var circle = Create();
        circle.PlayUpCommand.Execute(circle.Chords[0]);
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

        circle.PlayUpCommand.Execute(circle.Chords[1]);
        circle.SwitchOff();
        _time.Advance(TimeSpan.FromSeconds(1));
        circle.Tick();
        Assert.Equal(5, _tones.Played.Count);
    }

    [Fact]
    public void PlaysTheScaleUpwardsOrStopsIt()
    {
        var circle = Create();
        circle.PlayScaleUpCommand.Execute(null);
        for (var i = 0; i < 7; i++)
        {
            Assert.True(circle.IsScalePlaying);
            _time.Advance(TimeSpan.FromSeconds(0.5));
            circle.Tick();
        }

        Assert.False(circle.IsScalePlaying);
        Assert.Equal([60, 62, 64, 65, 67, 69, 71, 72], _tones.Played.Select(hertz => (int)Math.Round(69 + (12 * Math.Log2(hertz / 440)))));

        circle.PlayScaleUpCommand.Execute(null);
        circle.StopScaleCommand.Execute(null);
        Assert.False(circle.IsScalePlaying);
        circle.PlayScaleUpCommand.Execute(null);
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

    private int[] PlayedNotes() => [.. _tones.Played.Select(hertz => (int)Math.Round(69 + (12 * Math.Log2(hertz / 440))))];

    private void PlayToTheEnd(CircleOfFifthsViewModel circle)
    {
        for (var i = 0; i < 10; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            circle.Tick();
        }
    }

    [Fact]
    public void PlaysScaleAndChordsDownwards()
    {
        var circle = Create();
        circle.PlayScaleDownCommand.Execute(null);
        Assert.True(circle.IsScalePlaying);
        PlayToTheEnd(circle);
        Assert.False(circle.IsScalePlaying);
        Assert.Equal([72, 71, 69, 67, 65, 64, 62, 60], PlayedNotes());
        Assert.Equal(_tones.Played, _tones.Alone); // die Töne klingen nicht ineinander

        circle.PlayDownCommand.Execute(circle.Chords[2]);
        PlayToTheEnd(circle);
        Assert.Equal([70, 67, 64, 60], PlayedNotes()[8..]);
        Assert.Equal(8, _tones.Alone.Count); // die des Akkords schon
    }

    [Fact]
    public void PlaysMelodicMinorDownwardsLikeNaturalMinor()
    {
        var circle = Create();
        circle.UseKindCommand.Execute(ScaleKind.MelodicMinor);
        circle.PlayScaleUpCommand.Execute(null);
        PlayToTheEnd(circle);
        Assert.Equal([60, 62, 63, 65, 67, 69, 71, 72], PlayedNotes());

        circle.PlayScaleDownCommand.Execute(null);
        PlayToTheEnd(circle);
        Assert.Equal([72, 70, 68, 67, 65, 63, 62, 60], PlayedNotes()[8..]);
    }

    [Fact]
    public void ShowsAndPlaysTheTriadsOfAllDegrees()
    {
        var circle = Create();
        Assert.Equal(["I", "ii", "iii", "IV", "V", "vi", "vii°"], circle.DegreeChords.Select(chord => chord.Degree));
        Assert.Equal(["C E G", "D F A", "E G H", "F A C", "G H D", "A C E", "H D F"], circle.DegreeChords.Select(chord => chord.Notes));
        Assert.False(circle.HasDegreesText);

        circle.PlayTogetherCommand.Execute(circle.DegreeChords[4]);
        circle.PlayUpCommand.Execute(circle.DegreeChords[6]); // höher als die fünfte Stufe
        PlayToTheEnd(circle);
        Assert.Equal([67, 71, 74, 71, 74, 77], PlayedNotes());
    }

    [Fact]
    public void SaysWhereTheTriadsComeFromWhenTheScaleHasNone()
    {
        var circle = Create();
        circle.UseKindCommand.Execute(ScaleKind.Blues);
        Assert.Equal("Stufenakkorde aus c-Moll", circle.DegreesText);
        Assert.Equal("C E♭ G", circle.DegreeChords[0].Notes);
    }

    [Fact]
    public void RemembersTheTabAndStopsTheScaleWhenItChanges()
    {
        var circle = Create();
        Assert.True(circle.IsScaleTab);
        circle.PlayScaleUpCommand.Execute(null);
        circle.ShowTabCommand.Execute(CircleTab.Trainer);
        Assert.False(circle.IsScalePlaying);
        Assert.True(circle.IsTrainerTab);
        Assert.True(Create().IsTrainerTab);
        Choose(circle, 3, minor: false);
        Assert.Equal("Akkorde auf E♭", circle.RootTabText);
    }

    private void Beat(CircleOfFifthsViewModel circle, int number, int beats = 4, bool skipped = false)
    {
        _metronome.LastBeat = new BeatInfo(number * 24000L, number % beats, skipped);
        circle.Tick();
    }

    [Fact]
    public void TheTrainerWritesTheScaleUpAndDownWithoutRhythm()
    {
        var circle = Create();
        Assert.Equal(4, circle.Trainer.Score!.Bars.Count);
        Assert.All(circle.Trainer.Score.Bars, bar => Assert.All(bar.Events, item => Assert.Equal(2, item.Length)));
        Assert.False(circle.Trainer.HasRhythm);
        Assert.Equal("Schrittweise", circle.Trainer.Motions.CurrentText);

        circle.Trainer.Octaves.Choose(2);
        circle.Trainer.Levels.Choose(3);
        Assert.True(circle.Trainer.HasRhythm);
        var again = Create().Trainer;
        Assert.Equal(2, again.Octaves.Value);
        Assert.Equal(3, again.Levels.Value);
    }

    [Theory]
    [InlineData(ScaleMotion.Repeated)]
    [InlineData(ScaleMotion.Thirds)]
    [InlineData(ScaleMotion.SeventhChords)]
    public void TheTrainerHasRangeAndRhythmOnlyStepwise(ScaleMotion motion)
    {
        var trainer = Create().Trainer;
        Assert.True(trainer.IsStepwise);
        trainer.Motions.Choose((int)motion);
        var plain = trainer.Score!.Bars.Count;
        trainer.Motions.Choose((int)ScaleMotion.Steps);
        trainer.Octaves.Choose(2);
        trainer.Levels.Choose(5);

        trainer.Motions.Choose((int)motion);
        Assert.False(trainer.IsStepwise);
        Assert.False(trainer.HasRhythm);
        Assert.Equal(plain, trainer.Score!.Bars.Count);

        // Zurück bei „Schrittweise“ gilt wieder, was dort eingestellt war.
        trainer.Motions.Choose((int)ScaleMotion.Steps);
        Assert.Equal((2, 5), (trainer.Octaves.Value, trainer.Levels.Value));
    }

    [Fact]
    public void TheTrainerKeepsItsRhythmWhileTheScaleIsTheSame()
    {
        var circle = Create();
        circle.Trainer.Levels.Choose(5);
        var before = circle.Trainer.Score!;
        _clef.Options.Choose((int)Clef.Bass);
        Assert.Equal(Clef.Bass, circle.Trainer.Clef);
        Assert.Equal(
            before.Bars.SelectMany(bar => bar.Events).Select(item => (item.Start, item.Length)),
            circle.Trainer.Score!.Bars.SelectMany(bar => bar.Events).Select(item => (item.Start, item.Length)));
        circle.ForwardCommand.Execute(null);
        Assert.Equal(1, circle.Trainer.Score.Fifths);
    }

    [Fact]
    public void TheTrainerFollowsTheMetronomeAndStartsOver()
    {
        var circle = Create();
        circle.ShowTabCommand.Execute(CircleTab.Trainer);
        _metronome.SetTempo(120);
        _metronome.SetMeter(Meter.FourFour);
        circle.Tick();
        Assert.Null(circle.Trainer.Position);

        _metronome.SetRunning(true);
        for (var beat = 0; beat < 18; beat++)
        {
            Beat(circle, beat);
            Assert.Equal(2 * (beat % 16), circle.Trainer.Position);
            _time.Advance(TimeSpan.FromSeconds(0.25));
            circle.Tick();
            Assert.Equal((2 * (beat % 16)) + 1, circle.Trainer.Position);
            _time.Advance(TimeSpan.FromSeconds(0.25));
        }

        Beat(circle, 18, skipped: true);
        Assert.Null(circle.Trainer.Position);
        circle.ForwardCommand.Execute(null); // die neue Tonleiter beginnt mit der nächsten Eins
        Beat(circle, 19);
        Assert.Null(circle.Trainer.Position);
        Beat(circle, 20);
        Assert.Equal(0, circle.Trainer.Position);

        _metronome.SetRunning(false);
        circle.Tick();
        Assert.Null(circle.Trainer.Position);
    }
}
