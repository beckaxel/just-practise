using System.Text.Json;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Exercises;

public sealed class ScaleExerciseTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static readonly int[] EighthOrQuarter = [1, 2];
    private static readonly int[] COrG = [0, 7];
    private static readonly int[] ValidEnds = [0, 2, 4, 5, 6, 7];
    private static string Names(IEnumerable<WrittenNote> notes) =>
        string.Join(" ", notes.Select(note => note.Spelled.Name(NoteNaming.English) + note.Octave));

    [Fact]
    public void WritesOneOctaveUpAndDownWithTheTopRootTwice()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(7, ScaleKind.Major, false), ScaleKind.Major, 1);

        Assert.Equal("G4 A4 B4 C5 D5 E5 F♯5 G5 G5 F♯5 E5 D5 C5 B4 A4 G4", Names(notes));
    }

    [Fact]
    public void PutsCMajorOnTheMiddleC()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(0, ScaleKind.Major, false), ScaleKind.Major, 1);

        Assert.Equal(16, notes.Count);
        Assert.Equal("C4", Names(notes.Take(1)));
        Assert.Equal("C5 C5", Names(notes.Skip(7).Take(2)));
    }

    [Fact]
    public void WritesTwoOctavesWith30Notes()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(0, ScaleKind.Major, false), ScaleKind.Major, 2);

        Assert.Equal(30, notes.Count);
        Assert.Equal(notes[0].Midi + 24, notes[14].Midi);
        Assert.Equal(notes[14], notes[15]);
        Assert.Equal(notes[0], notes[^1]);
    }

    [Fact]
    public void GoesDownTheMelodicMinorNaturalAndTheBluesWithAFlatFifth()
    {
        var melodic = ScaleNotes.UpAndDown(ScaleKinds.Root(9, ScaleKind.MelodicMinor, false), ScaleKind.MelodicMinor, 1);
        Assert.Equal("A4 B4 C5 D5 E5 F♯5 G♯5 A5 A5 G5 F5 E5 D5 C5 B4 A4", Names(melodic));

        var jazz = ScaleNotes.UpAndDown(ScaleKinds.Root(9, ScaleKind.MelodicMinor, false), ScaleKind.MelodicMinor, 1, MelodicMinorDown.AsUp);
        Assert.Equal("A4 B4 C5 D5 E5 F♯5 G♯5 A5 A5 G♯5 F♯5 E5 D5 C5 B4 A4", Names(jazz));

        var blues = ScaleNotes.UpAndDown(ScaleKinds.Root(0, ScaleKind.Blues, false), ScaleKind.Blues, 1);
        Assert.Equal("C4 E♭4 F4 F♯4 G4 B♭4 C5 C5 B♭4 G4 G♭4 F4 E♭4 C4", Names(blues));
    }

    [Theory]
    [InlineData(2, ScaleKind.Dorian, 0)]
    [InlineData(9, ScaleKind.HarmonicMinor, 0)]
    [InlineData(0, ScaleKind.Blues, -3)]
    [InlineData(10, ScaleKind.Major, -2)]
    [InlineData(4, ScaleKind.Major, 4)]
    [InlineData(8, ScaleKind.NaturalMinor, 5)]
    public void UsesTheKeySignatureOfTheParentMajorKey(int root, ScaleKind kind, int fifths)
    {
        Assert.Equal(fifths, ScaleKinds.KeySignature(root, kind, flatSixth: false));
    }

    public static TheoryData<int, int> LevelsAndCounts()
    {
        var data = new TheoryData<int, int>();
        foreach (var level in new[] { 1, 2, 3, 4, 5 })
        {
            foreach (var count in new[] { 6, 7, 8, 11, 13, 15 })
            {
                data.Add(level, count);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LevelsAndCounts))]
    public void FillsWholeBarsInEveryPhrase(int level, int count)
    {
        var random = new Random(level * 100 + count);
        for (var i = 0; i < 50; i++)
        {
            var rhythm = ScaleRhythm.Generate([count, count], ScaleRhythm.AllElements.ToList(), level, null, random);

            Assert.Equal(2 * count, rhythm.Count(item => !item.IsRest));
            Assert.False(rhythm[0].IsRest);
            var position = 0;
            foreach (var item in rhythm)
            {
                Assert.Equal(position, item.Start);
                Assert.True(item.Start / ScaleRhythm.Bar == (item.Start + item.Length - 1) / ScaleRhythm.Bar, "crosses a bar line");
                position += item.Length;
            }

            Assert.Equal(0, position % ScaleRhythm.Bar);

            // Die zweite Phrase beginnt mit einem Ton am Taktanfang; davor klingt der letzte Ton der ersten bis zum Taktende.
            var notes = rhythm.Where(item => !item.IsRest).ToList();
            var second = notes[count];
            Assert.Equal(0, second.Start % ScaleRhythm.Bar);
            Assert.Equal(second.Start, notes[count - 1].Start + notes[count - 1].Length);
            foreach (var end in new[] { notes[count - 1], notes[^1] })
            {
                Assert.Contains(end.Start % ScaleRhythm.Bar, ValidEnds);
                Assert.Equal(0, (end.Start + end.Length) % ScaleRhythm.Bar);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void KeepsSyncopationsForTheHigherLevels(int level)
    {
        var random = new Random(level);
        for (var i = 0; i < 100; i++)
        {
            var rhythm = ScaleRhythm.Generate([8, 8], ScaleRhythm.AllElements.ToList(), level, null, random);
            // Der Schlusston jeder Phrase klingt bis zum Taktende und zählt nicht als Synkope.
            var notes = rhythm.Where(item => !item.IsRest).ToList();
            foreach (var item in notes.Where((_, index) => index is not (7 or 15)))
            {
                var inBar = item.Start % ScaleRhythm.Bar;
                Assert.True(item.Length == 1 || inBar % item.Length == 0, $"{item} is syncopated at level {level}");
            }
        }
    }

    [Fact]
    public void BringsSyncopationsAtLevelFive()
    {
        var random = new Random(5);
        var syncopated = Enumerable.Range(0, 50)
            .Select(_ => ScaleRhythm.Generate([15, 15], ScaleRhythm.AllElements.ToList(), 5, null, random))
            .Count(rhythm => rhythm.SkipLast(1).Any(item => !item.IsRest && item.Length >= 2 && item.Start % item.Length != 0));

        Assert.True(syncopated > 25, $"only {syncopated} of 50");
    }

    [Fact]
    public void LevelOneUsesOneValueWithoutRests()
    {
        var random = new Random(1);
        for (var i = 0; i < 30; i++)
        {
            var rhythm = ScaleRhythm.Generate([8, 8], ScaleRhythm.AllElements.ToList(), 1, null, random);

            Assert.DoesNotContain(rhythm, item => item.IsRest);
            Assert.Single(rhythm.Take(7).Concat(rhythm.Skip(8).Take(7)).Select(item => item.Length).Distinct());
        }
    }

    [Fact]
    public void UsesOnlyTheChosenElements()
    {
        var random = new Random(3);
        for (var i = 0; i < 50; i++)
        {
            var rhythm = ScaleRhythm.Generate([8, 8], [RhythmElement.Quarter, RhythmElement.Eighth], 5, null, random);

            Assert.DoesNotContain(rhythm, item => item.IsRest);
            Assert.All(rhythm.Take(7).Concat(rhythm.Skip(8).Take(7)), item => Assert.Contains(item.Length, EighthOrQuarter));
        }
    }

    [Fact]
    public void NeverRepeatsTheRhythmRightAway()
    {
        var random = new Random(7);
        IReadOnlyList<RhythmEvent>? previous = null;
        for (var i = 0; i < 50; i++)
        {
            var rhythm = ScaleRhythm.Generate([8, 8], ScaleRhythm.AllElements.ToList(), 3, previous, random);
            if (previous is not null)
            {
                Assert.False(rhythm.SequenceEqual(previous));
            }

            previous = rhythm;
        }
    }

    [Fact]
    public void WritesTheAccidentalAgainInEveryBar()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(9, ScaleKind.HarmonicMinor, false), ScaleKind.HarmonicMinor, 1);
        var quarters = ScaleRhythm.Generate([8, 8], [RhythmElement.Quarter], 1, null, new Random(1));

        var score = ScaleScore.Build(notes, quarters, ScaleKinds.KeySignature(9, ScaleKind.HarmonicMinor, false));

        Assert.Equal(0, score.Fifths);
        Assert.Equal(4, score.Bars.Count);
        // A H C D | E F G♯ A | A G♯ F E | D C H A: Das G♯ steht in zwei Takten, also zweimal mit Kreuz.
        Assert.Equal([null, 1, 1, null], score.Bars.Select(bar => bar.Events.Select(item => item.Accidental).SingleOrDefault(accidental => accidental is not null)));
    }

    [Fact]
    public void CancelsAnAccidentalWithANatural()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(0, ScaleKind.Blues, false), ScaleKind.Blues, 1);
        var eighths = ScaleRhythm.Generate([7, 7], [RhythmElement.Eighth], 1, null, new Random(1));

        var score = ScaleScore.Build(notes, eighths, 0);

        // C E♭ F F♯ G B♭ C. | C B♭ G G♭ F E♭ C.: Das F im zweiten Takt braucht kein Auflösungszeichen, es ist ein neuer Takt.
        Assert.Equal([null, -1, null, 1, null, -1, null], score.Bars[0].Events.Select(item => item.Accidental));
        Assert.Equal([null, -1, null, -1, null, -1, null], score.Bars[1].Events.Select(item => item.Accidental));
        Assert.Equal(2, score.Bars[0].Events[^1].Length);

        // Bei sechs Tönen je Phrase (Pentatonik) bleibt für den Schluss eine punktierte Viertel auf „3 und“.
        var pentatonic = ScaleRhythm.Generate([6, 6], [RhythmElement.Eighth], 1, null, new Random(1));
        Assert.Equal(new RhythmEvent(5, 3, false), pentatonic[5]);
    }

    [Fact]
    public void KnowsTheBarWhereTheScaleTurnsDown()
    {
        var notes = ScaleNotes.UpAndDown(ScaleKinds.Root(0, ScaleKind.Major, false), ScaleKind.Major, 2);
        var quarters = ScaleRhythm.Generate([notes.Count / 2, notes.Count / 2], [RhythmElement.Quarter], 1, null, new Random(1));

        var score = ScaleScore.Build(notes, quarters, 0, notes.Count / 2);
        var withoutTurn = ScaleScore.Build(notes, quarters, 0);

        Assert.Equal(8, score.Bars.Count);
        Assert.Equal(4, score.DownBar);
        Assert.Equal(8, withoutTurn.DownBar);
    }

    [Fact]
    public void NaturalisesTheNoteAfterASharpInTheSameBar()
    {
        WrittenNote[] notes = [new(31, 1), new(31, 0), new(28, 0)];
        RhythmEvent[] rhythm = [new(0, 2, false), new(2, 2, false), new(4, 4, false)];

        var score = ScaleScore.Build(notes, rhythm, 0);

        Assert.Equal([1, 0, null], score.Bars[0].Events.Select(item => item.Accidental));
    }

    [Fact]
    public void BeamsTwoEighthsWithinABeat()
    {
        WrittenNote[] notes = [new(28, 0), new(29, 0), new(30, 0), new(31, 0), new(32, 0)];
        RhythmEvent[] rhythm = [new(0, 1, false), new(1, 1, false), new(2, 1, false), new(3, 2, false), new(5, 1, false), new(6, 2, false)];

        var score = ScaleScore.Build(notes, rhythm, 0);

        Assert.Equal([true, false, false, false, false, false], score.Bars[0].Events.Select(item => item.BeamedWithNext));
    }

    [Fact]
    public void TakesTheChosenRootAsWrittenWhateverTheTransposition()
    {
        var settings = ScaleExerciseSettings.Default.WithFixedRoot(9, flatSixth: false).WithFixedScale(ScaleKind.Major);

        var exercise = ScaleExercise.Next(settings, null, 9, flatSixth: false, null, new Random(1));

        Assert.Equal(9, exercise.Root);
        Assert.Equal(9, exercise.Transposition);
        Assert.Equal("A", exercise.WrittenRoot.Name(NoteNaming.English));
        Assert.Equal(3, exercise.Score.Fifths);
    }

    [Fact]
    public void WritesNoKeySignatureWhenTheAccidentalsStandAtTheNotes()
    {
        var settings = ScaleExerciseSettings.Default.WithFixedRoot(2, false).WithFixedScale(ScaleKind.Major).WithAccidentalsAtNotes(true);

        var exercise = ScaleExercise.Next(settings, null, 0, false, null, new Random(1));

        Assert.Equal(0, exercise.Score.Fifths);
        Assert.Contains(exercise.Score.Bars.SelectMany(bar => bar.Events), item => item.Accidental == 1);
    }

    [Fact]
    public void TakesTheRootGeneratorAndKeepsTheRhythmWhenRewriting()
    {
        var settings = ScaleExerciseSettings.Default.WithRootGeneratorRoot();
        var exercise = ScaleExercise.Next(settings, 5, 0, false, null, new Random(4));
        Assert.Equal(5, exercise.Root);

        var rewritten = exercise.Rewrite(settings.WithAccidentalsAtNotes(true), 2, false, new Random(4));

        Assert.Equal(exercise.Rhythm, rewritten.Rhythm);
        Assert.Equal("F", rewritten.WrittenRoot.Name(NoteNaming.English));
        Assert.Equal(2, rewritten.Transposition);
    }

    [Fact]
    public void DrawsAgainWhatIsRandom()
    {
        var settings = ScaleExerciseSettings.Default.WithKeys([0, 7]).WithScales([ScaleKind.Major]);
        var random = new Random(2);
        ScaleExercise? previous = null;
        for (var i = 0; i < 20; i++)
        {
            var exercise = ScaleExercise.Next(settings, null, 0, false, previous, random);
            Assert.Contains(exercise.Root, COrG);
            if (previous is not null)
            {
                Assert.NotEqual(previous.Root, exercise.Root);
            }

            previous = exercise;
        }
    }

    [Fact]
    public void StoresOnlyWhatDiffersFromTheDefault()
    {
        var settings = ScaleExerciseSettings.Default
            .WithLevel(ScaleRhythm.DefaultLevel)
            .WithOctaves(1)
            .WithElements(ScaleRhythm.AllElements)
            .WithAccidentalsAtNotes(false)
            .WithMelodicMinorDown(MelodicMinorDown.Natural);
        Assert.True(settings.IsDefault);
        Assert.Equal(MelodicMinorDown.AsUp, settings.WithMelodicMinorDown(MelodicMinorDown.AsUp).EffectiveMelodicMinorDown);

        var changed = settings.WithFixedRoot(3, false).WithLevel(4).WithElements([RhythmElement.Quarter, RhythmElement.QuarterRest]);
        var json = JsonSerializer.Serialize(changed, Web);
        var read = JsonSerializer.Deserialize<ScaleExerciseSettings>(json, Web)!;

        Assert.Equal(3, read.FixedRoot);
        Assert.Equal(4, read.EffectiveLevel);
        Assert.Equal([RhythmElement.Quarter, RhythmElement.QuarterRest], read.EffectiveElements);
    }

    [Fact]
    public void KeepsAtLeastOneNoteValue()
    {
        var settings = ScaleExerciseSettings.Default.WithElements([RhythmElement.Quarter]);

        Assert.Same(settings, settings.WithElements([RhythmElement.HalfRest]));
    }
}
