using System.Text.Json;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Exercises;

public sealed class IntervalExerciseTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(0, IntervalKind.FlatSeventh, "B♭")]
    [InlineData(0, IntervalKind.SharpEleventh, "F♯")]
    [InlineData(0, IntervalKind.FlatFifth, "G♭")]
    [InlineData(0, IntervalKind.SharpFourth, "F♯")]
    [InlineData(6, IntervalKind.Ninth, "G♯")]
    [InlineData(3, IntervalKind.Third, "G")]
    [InlineData(1, IntervalKind.FlatThird, "F♭")]
    [InlineData(11, IntervalKind.SharpNinth, "C♯♯")]
    [InlineData(9, IntervalKind.FlatThirteenth, "F")]
    [InlineData(10, IntervalKind.Thirteenth, "G")]
    public void SpellsTheTargetMusically(int root, IntervalKind interval, string expected)
    {
        var task = IntervalTask.Create(root, interval, flatSixth: false);

        Assert.Equal(expected, Name(task.Target));
    }

    [Fact]
    public void WritesTheRootLikeTheRootGenerator()
    {
        Assert.Equal("E♭", IntervalTask.Create(3, IntervalKind.Fifth, false).Root.Name(NoteNaming.English));
        Assert.Equal("F♯", IntervalTask.Create(6, IntervalKind.Fifth, false).Root.Name(NoteNaming.English));
        Assert.Equal("G♭", IntervalTask.Create(6, IntervalKind.Fifth, true).Root.Name(NoteNaming.English));
        Assert.Equal("D♭", IntervalTask.Create(6, IntervalKind.Fifth, true).Target.Name(NoteNaming.English));
        Assert.Equal("H", IntervalTask.Create(11, IntervalKind.Fifth, false).Root.Name(NoteNaming.German));
    }

    [Fact]
    public void CountsTheTargetInAnyOctaveAndIgnoresTheRoot()
    {
        var task = IntervalTask.Create(0, IntervalKind.FlatSeventh, false);

        Assert.Equal(IntervalAnswer.Correct, task.Check(70));
        Assert.Equal(IntervalAnswer.Correct, task.Check(46));
        Assert.Equal(IntervalAnswer.Root, task.Check(48));
        Assert.Equal(IntervalAnswer.Wrong, task.Check(69));
    }

    [Fact]
    public void AWrittenAnswerMustBeSpelledRight()
    {
        var task = IntervalTask.Create(0, IntervalKind.SharpFourth, false);

        Assert.Equal(IntervalAnswer.Correct, task.Check(new SpelledNote(3, 1))); // F♯
        Assert.Equal(IntervalAnswer.Wrong, task.Check(new SpelledNote(4, -1))); // G♭ klingt gleich
        Assert.Equal(IntervalAnswer.Root, task.Check(new SpelledNote(0, 0)));
        Assert.Equal(IntervalAnswer.Wrong, task.Check(new SpelledNote(6, 1))); // H♯ klingt wie der Grundton
    }

    [Fact]
    public void ADoubleAccidentalCountsAsAnyNoteThatSoundsTheSame()
    {
        var task = IntervalTask.Create(0, IntervalKind.DoubleFlatSeventh, false); // H♭♭

        Assert.Equal(IntervalAnswer.Correct, task.Check(new SpelledNote(5, 0)));
        Assert.Equal(new SpelledNote(5, 0), task.SimpleTarget(false));
        Assert.Equal(IntervalAnswer.Wrong, task.Check(new SpelledNote(5, -1)));

        // ♯7 von C ist H♯: Nur so geschrieben ist es richtig, C ist dann falsch und nicht der Grundton.
        var seventh = IntervalTask.Create(0, IntervalKind.SharpSeventh, false);
        Assert.Equal(IntervalAnswer.Correct, seventh.Check(new SpelledNote(6, 1)));
        Assert.Equal(IntervalAnswer.Wrong, seventh.Check(new SpelledNote(0, 0)));

        // ♭♭2 von C klingt wie C: Hier zählt C.
        Assert.Equal(IntervalAnswer.Correct, IntervalTask.Create(0, IntervalKind.DoubleFlatSecond, false).Check(new SpelledNote(0, 0)));
    }

    [Fact]
    public void RemembersWhatStandsBelowTheTask()
    {
        var settings = IntervalExerciseSettings.Default;

        Assert.Equal(ScreenInput.None, settings.EffectiveInput);
        Assert.Equal(ScreenInput.Keyboard, (settings with { Keyboard = true }).EffectiveInput);
        foreach (var input in Enum.GetValues<ScreenInput>())
        {
            var json = JsonSerializer.Serialize(settings.WithInput(input), Web);
            Assert.Equal(input, JsonSerializer.Deserialize<IntervalExerciseSettings>(json, Web)!.EffectiveInput);
        }

        Assert.Contains("\"entry\":\"noteNames\"", JsonSerializer.Serialize(settings.WithInput(ScreenInput.NoteNames), Web), StringComparison.Ordinal);
        Assert.True(settings.WithInput(ScreenInput.Staff).WithInput(ScreenInput.None).IsDefault);
        Assert.False(settings.WithInput(ScreenInput.Staff).ShowsKeyboard);
        Assert.Equal(ScreenInput.None, (settings with { Entry = "drums" }).EffectiveInput);
    }

    [Fact]
    public void EachLevelAddsToThePrevious()
    {
        Assert.Equal([IntervalKind.FlatThird, IntervalKind.Third, IntervalKind.Fifth], Intervals.ForLevel(1));
        Assert.Equal(5, Intervals.ForLevel(2).Count);
        Assert.Equal(13, Intervals.ForLevel(3).Count);
        Assert.Equal(16, Intervals.ForLevel(4).Count);
        Assert.Equal((20, 49), (Intervals.ForLevel(5).Count, Intervals.All.Count)); // seltene gehören zu keiner Stufe
        for (var level = Intervals.MinLevel; level <= Intervals.MaxLevel; level++)
        {
            Assert.Equal(level, Intervals.LevelOf([.. Intervals.ForLevel(level)]));
        }

        Assert.Null(Intervals.LevelOf([IntervalKind.Fifth]));
    }

    [Fact]
    public void StartsWithLevelTwoAndStoresOnlyOtherChoices()
    {
        var settings = IntervalExerciseSettings.Default;

        Assert.Equal(2, settings.Level);
        Assert.True(settings.WithLevel(2).IsDefault);
        Assert.Equal(4, settings.WithLevel(4).Level);
        Assert.Null(settings.WithIntervals([IntervalKind.Fifth, IntervalKind.Ninth]).Level);
        Assert.Same(settings, settings.WithIntervals([]));
        Assert.False(settings.ShowsKeyboard);
        Assert.True(settings.WithKeyboard(true).ShowsKeyboard);
        Assert.True(settings.WithKeyboard(true).WithKeyboard(false).IsDefault);
        Assert.True(settings.WithPlayRoot(true).PlaysRoot);
        Assert.True(settings.WithPlayRoot(true).WithPlayRoot(false).IsDefault);
    }

    [Fact]
    public void StoresWhatIsPlayedApartFromWhetherItPlaysByItself()
    {
        var settings = IntervalExerciseSettings.Default;

        Assert.All(Enum.GetValues<IntervalSound>(), sound => Assert.Equal(sound, settings.WithSound(sound).EffectiveSound));
        Assert.Equal("inSequence", settings.WithSound(IntervalSound.InSequence).Play);
        Assert.Equal(IntervalSound.InSequence, settings.EffectiveSound);
        Assert.Equal(IntervalSound.Root, (settings with { PlayRoot = true }).EffectiveSound); // wie bisher gespeichert
        Assert.False(settings.WithSound(IntervalSound.Together).PlaysRoot);
        Assert.Equal(IntervalSound.Together, settings.WithSound(IntervalSound.Together).WithPlayRoot(true).WithPlayRoot(false).EffectiveSound);
        Assert.Equal(IntervalSound.InSequence, (settings with { Play = "backwards" }).EffectiveSound);
    }

    [Fact]
    public void PlaysTheSoundingRootInTheChosenRange()
    {
        var high = ToneSettings.Default;
        var low = high.WithLow(true);

        Assert.Equal(60, high.SoundingRoot(0, 0));
        Assert.Equal(71, high.SoundingRoot(11, 0));
        Assert.Equal(48, low.SoundingRoot(0, 0));
        Assert.Equal(60, high.SoundingRoot(9, 9)); // „A“ fürs Altsax klingt als C
        Assert.Equal(51, high.SoundingRoot(0, 9)); // „C“ fürs Altsax klingt als E♭3, wie seine Taste
        Assert.Equal(46, low.SoundingRoot(0, 2)); // „C“ für die B-Klarinette klingt als B♭2
        Assert.True(low.WithLow(false).IsDefault);
    }

    [Fact]
    public void TheKeyboardSoundsLikeTheRootAndRisesFromLeftToRight()
    {
        var settings = ToneSettings.Default;

        Assert.Equal(69, settings.SoundingKey(9, 0));
        Assert.Equal(51, settings.SoundingKey(0, 9)); // „C“ fürs Altsax klingt als E♭
        Assert.Equal(75, settings.SoundingKey(24, 9));
        Assert.Equal(57, settings.WithLow(true).SoundingKey(9, 0));
    }

    [Fact]
    public void EveryRootSoundsLikeItsKeyInTheLowerOctave()
    {
        foreach (var settings in new[] { ToneSettings.Default, ToneSettings.Default.WithLow(true) })
        {
            for (var transposition = 0; transposition < 12; transposition++)
            {
                Assert.All(Enumerable.Range(0, 12), root =>
                    Assert.Equal(settings.SoundingKey(root, transposition), settings.SoundingRoot(root, transposition)));
            }
        }
    }

    [Fact]
    public void StoresVolumeAndMutedKeyboardOnlyWhenChanged()
    {
        var settings = ToneSettings.Default;

        Assert.True(settings.KeyboardSounds);
        Assert.False(settings.WithKeyboardSound(false).KeyboardSounds);
        Assert.True(settings.WithKeyboardSound(false).WithKeyboardSound(true).IsDefault);
        Assert.Equal(-7.5, settings.WithVolumeDb(-7.5).EffectiveVolumeDb);
        Assert.Equal(ToneSettings.MaxVolumeDb, settings.WithVolumeDb(40).EffectiveVolumeDb);
        Assert.True(settings.WithVolumeDb(-7.5).WithVolumeDb(0).IsDefault);
    }

    [Fact]
    public void TakesOverTheTonesFromAnOlderSettingsFile()
    {
        var read = JsonSerializer.Deserialize<ExerciseSettings>(
            """{"intervals":{"range":"low","volumeDb":-6,"keyboardSound":false,"keyboard":true}}""", Web)!;
        Assert.Equal(new ToneSettings { Range = "low", VolumeDb = -6, KeyboardSound = false }, read.EffectiveTones);

        var changed = read.WithTones(read.EffectiveTones.WithLow(false).WithVolumeDb(0).WithKeyboardSound(true));

        Assert.True(changed.EffectiveTones.IsDefault); // der alte Ort gilt nicht wieder
        Assert.True(changed.Intervals.ShowsKeyboard);
    }

    [Fact]
    public void ReadsAndWritesTheSettingsFile()
    {
        var settings = IntervalExerciseSettings.Default
            .WithIntervals([IntervalKind.FlatNinth, IntervalKind.Third])
            .WithRoots(roots => roots.WithFixedRoot(3, flatSixth: false))
            .WithKeyboard(true);

        var json = JsonSerializer.Serialize(new ExerciseSettings { Intervals = settings }, Web);
        var read = JsonSerializer.Deserialize<ExerciseSettings>(json, Web)!.Intervals;

        Assert.Contains("\"flatNinth\"", json, StringComparison.Ordinal);
        Assert.Equal([IntervalKind.Third, IntervalKind.FlatNinth], read.EffectiveIntervals);
        Assert.Equal(3, read.Roots.FixedRoot);
        Assert.True(read.ShowsKeyboard);
    }

    [Fact]
    public void NeverAsksTheSameTwiceInARow()
    {
        var settings = IntervalExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(0, false)).WithLevel(1);
        var random = new Random(3);
        var task = IntervalTask.Next(settings, null, false, null, random);
        for (var i = 0; i < 50; i++)
        {
            var next = IntervalTask.Next(settings, null, false, task, random);
            Assert.NotEqual(task.Interval, next.Interval);
            Assert.Equal(0, next.Root.Pitch);
            task = next;
        }
    }

    [Fact]
    public void TakesTheRootFromTheRootGenerator()
    {
        var settings = IntervalExerciseSettings.Default.WithRoots(roots => roots.WithRootGeneratorRoot());

        var task = IntervalTask.Next(settings, rootGenerator: 8, flatSixth: false, previous: null, new Random(1));

        Assert.Equal("A♭", task.Root.Name(NoteNaming.English));
    }

    [Fact]
    public void CountsANoteOnlyWhenItIsSteady()
    {
        var stable = new StableNote(3);

        Assert.Null(stable.Feed(60));
        Assert.Null(stable.Feed(61));
        Assert.Null(stable.Feed(60));
        Assert.Null(stable.Feed(60));
        Assert.Equal(60, stable.Feed(60));
        Assert.Null(stable.Feed(60)); // klingt noch: zählt nicht noch einmal
        Assert.Null(stable.Feed(null));
        Assert.Null(stable.Feed(60));
        Assert.Null(stable.Feed(60));
        Assert.Equal(60, stable.Feed(60)); // nach einer Pause wieder
    }

    [Fact]
    public void IgnoresANoteThatStillSoundsFromTheLastTask()
    {
        var stable = new StableNote(2);
        stable.Feed(64);

        stable.Restart();

        Assert.Null(stable.Feed(64));
        Assert.Null(stable.Feed(64));
        Assert.Null(stable.Feed(65));
        Assert.Equal(65, stable.Feed(65));
    }

    private static string Name(SpelledNote note) => note.Name(NoteNaming.English);
}
