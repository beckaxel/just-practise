using System.Text.Json;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ChordExerciseTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(0, ChordKind.Major, "C", "C E G")]
    [InlineData(6, ChordKind.HalfDiminished, "F♯m7♭5", "F♯ A C E")]
    [InlineData(0, ChordKind.DiminishedSeventh, "Cdim7", "C E♭ G♭ B♭♭")]
    [InlineData(4, ChordKind.Augmented, "Eaug", "E G♯ B♯")]
    [InlineData(5, ChordKind.Sus4, "Fsus4", "F B♭ C")]
    [InlineData(2, ChordKind.MinorMajorSeventh, "Dm(maj7)", "D F A C♯")]
    [InlineData(10, ChordKind.DominantSeventh, "B♭7", "B♭ D F A♭")]
    [InlineData(3, ChordKind.MinorSixth, "E♭m6", "E♭ G♭ B♭ C")]
    public void SpellsChordsTheWayTheyAreWritten(int root, ChordKind kind, string symbol, string notes)
    {
        var task = ChordTask.Create(root, kind, flatSixth: false);

        Assert.Equal(symbol, task.Symbol(NoteNaming.English));
        Assert.Equal(notes, string.Join(' ', task.Tones.Select(tone => tone.Note.Name(NoteNaming.English))));
    }

    [Theory]
    [InlineData(ChordKind.Major, "", "")]
    [InlineData(ChordKind.Minor, "m", "")]
    [InlineData(ChordKind.Diminished, "", "dim")]
    [InlineData(ChordKind.MajorSeventh, "", "maj7")]
    [InlineData(ChordKind.HalfDiminished, "m", "7♭5")]
    [InlineData(ChordKind.MinorMajorSeventh, "m", "(maj7)")]
    [InlineData(ChordKind.MinorSixth, "m", "6")]
    public void OnlyTheMinorSignIsAsBigAsTheRoot(ChordKind kind, string quality, string extension) =>
        Assert.Equal((quality, extension), (Chords.Quality(kind), Chords.Extension(kind)));

    [Fact]
    public void EveryChordHasDistinctNotesThatItRecognizesInEveryOctave()
    {
        foreach (var kind in Chords.All)
        {
            for (var root = 0; root < 12; root++)
            {
                var task = ChordTask.Create(root, kind, flatSixth: false);
                Assert.Equal(task.Tones.Count, task.Tones.Select(tone => tone.Note.Pitch).Distinct().Count());
                for (var i = 0; i < task.Tones.Count; i++)
                {
                    Assert.Equal((root + Chords.Steps(kind)[i].Semitones) % 12, task.Tones[i].Note.Pitch);
                    Assert.Equal(i, task.IndexOf(task.Tones[i].Note.Pitch + 48));
                }
            }
        }

        Assert.Equal(-1, ChordTask.Create(0, ChordKind.Major, false).IndexOf(61));
    }

    [Fact]
    public void AWrittenChordToneMustBeSpelledRight()
    {
        var minor = ChordTask.Create(0, ChordKind.Minor, flatSixth: false); // C E♭ G

        Assert.Equal(1, minor.IndexOf(new SpelledNote(2, -1)));
        Assert.Equal(-1, minor.IndexOf(new SpelledNote(1, 1))); // D♯ klingt gleich
        Assert.Equal(0, minor.IndexOf(new SpelledNote(0, 0)));

        var diminished = ChordTask.Create(0, ChordKind.DiminishedSeventh, flatSixth: false); // C E♭ G♭ H♭♭
        Assert.Equal(3, diminished.IndexOf(new SpelledNote(5, 0))); // A für H♭♭
        Assert.Equal(new SpelledNote(5, 0), diminished.SimpleTone(3, false));
        Assert.Equal("B♭♭ (= A)", diminished.ToneName(3, NoteNaming.English, false));
    }

    [Fact]
    public void RemembersRunAndInputAndReadsTasksBack()
    {
        var settings = ChordExerciseSettings.Default.WithInput(ScreenInput.Staff);
        var read = JsonSerializer.Deserialize<ChordExerciseSettings>(JsonSerializer.Serialize(settings, Web), Web)!;

        Assert.Equal(ScreenInput.Staff, read.EffectiveInput);
        Assert.True(read.WithInput(ScreenInput.None).IsDefault);
        Assert.Equal(ScreenInput.Keyboard, (ChordExerciseSettings.Default with { Keyboard = true }).EffectiveInput);

        var tasks = ChordTask.All(ChordExerciseSettings.Default.Roots.EffectiveKeys, ChordExerciseSettings.Default.EffectiveChords);
        Assert.Equal(12 * 5, tasks.Count);
        Assert.Contains("Eb minorSeventh", tasks);
        Assert.Equal("E♭m7", ChordTask.FromFile("Eb minorSeventh", false)!.Symbol(NoteNaming.English));
        Assert.Null(ChordTask.FromFile("Eb nonsense", false));

        var fixedRoot = ChordExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(3, false)).ForPractice();
        Assert.Equal([3], fixedRoot.Roots.EffectiveKeys);
    }

    [Fact]
    public void EachLevelAddsChords()
    {
        Assert.Equal([ChordKind.Major, ChordKind.Minor], Chords.ForLevel(1));
        Assert.Equal(5, Chords.ForLevel(2).Count);
        Assert.Equal(8, Chords.ForLevel(3).Count);
        Assert.Equal(12, Chords.ForLevel(4).Count);
        Assert.Equal(Chords.All, Chords.ForLevel(5));
        for (var level = Chords.MinLevel; level <= Chords.MaxLevel; level++)
        {
            Assert.Equal(level, Chords.LevelOf([.. Chords.ForLevel(level)]));
        }

        Assert.Null(Chords.LevelOf([ChordKind.Sus4]));
    }

    [Fact]
    public void StartsWithLevelTwoAndStoresOnlyOtherChoices()
    {
        var settings = ChordExerciseSettings.Default;

        Assert.Equal(2, settings.Level);
        Assert.True(settings.WithLevel(2).IsDefault);
        Assert.Equal(["sus4"], settings.WithChords([ChordKind.Sus4]).Chords);
        Assert.Same(settings, settings.WithChords([]));
    }

    [Fact]
    public void NeverAsksTheSameTwiceInARow()
    {
        var settings = ChordExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(0, false)).WithLevel(1);
        var random = new Random(3);
        var task = ChordTask.Next(settings, null, false, null, random);
        for (var i = 0; i < 50; i++)
        {
            var next = ChordTask.Next(settings, null, false, task, random);
            Assert.NotEqual(task.Kind, next.Kind);
            task = next;
        }
    }
}
