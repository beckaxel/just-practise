using JustPractise.Core.Exercises;

namespace JustPractise.Core.Tests.Exercises;

public sealed class PracticeRunTests
{
    private static readonly string[] Twelve = [.. Enumerable.Range(1, 12).Select(number => $"task{number}")];

    [Fact]
    public void AsksAgainWhatWasNotSolvedUntilEverythingIs()
    {
        var random = new Random(1);
        var run = PracticeRun.Shuffle(Twelve, random);
        var missed = new HashSet<string> { run.Tasks[2], run.Tasks[7], run.Tasks[11] };
        for (var i = 0; i < 12; i++)
        {
            Assert.Equal((false, i, 12), (run.IsRepeat, run.RoundPosition, run.RoundCount));
            run = run.Next(!missed.Contains(run.Current), random);
        }

        // Zweite Runde: genau die drei, und wieder geht eine daneben.
        Assert.Equal((true, 0, 3), (run.IsRepeat, run.RoundPosition, run.RoundCount));
        Assert.Equal(missed.Order(), run.Tasks.Skip(12).Order());
        Assert.NotEqual(run.Tasks[11], run.Current); // nicht dieselbe gleich noch einmal
        var twice = run.Current;
        run = run.Next(solved: false, random).Next(solved: true, random).Next(solved: true, random);

        Assert.Equal((true, 1, twice), (run.IsRepeat, run.RoundCount, run.Current));
        Assert.Equal((12, 9), (run.TaskCount, run.OnceCount));
        run = run.Next(solved: false, random);
        Assert.Equal((1, twice), (run.RoundCount, run.Current));
        Assert.Equal(PracticeRun.None, run.Next(solved: true, random));
    }

    [Fact]
    public void CanBeResumedInALaterRound()
    {
        var random = new Random(1);
        var run = PracticeRun.Shuffle(["a", "b"], random);
        Assert.False(run.CanResume);
        run = run.Next(solved: false, random).Next(solved: true, random);

        Assert.True(run.IsRepeat);
        Assert.True(run.CanResume);
        Assert.True(run.HasTasks(["b", "a"]));
        Assert.False(run.HasTasks(["a"]));
        Assert.False(run.HasTasks(["a", "b", "c"]));
        Assert.False((run with { RoundStart = 9 }).IsOpen); // von Hand kaputt geändert
    }

    [Fact]
    public void IntervalTasksCombineEveryRootWithEveryInterval()
    {
        Assert.Equal(["C third", "C flatSeventh", "F# third", "F# flatSeventh"], IntervalTask.All([0, 6], [IntervalKind.Third, IntervalKind.FlatSeventh]).OrderBy(name => name[0]));
        Assert.Equal("G♭", IntervalTask.FromFile("F# third", flatSixth: true)!.Root.Name(Core.Tuner.NoteNaming.English));
        Assert.Equal("F# third", IntervalTask.FromFile("F# third", flatSixth: true)!.ToFile());
        Assert.Null(IntervalTask.FromFile("F# tritone", flatSixth: true));
        Assert.Null(IntervalTask.FromFile("third", flatSixth: true));
    }

    [Theory]
    [InlineData(0, IntervalKind.DoubleFlatSeventh, "B♭♭ (= A)")]
    [InlineData(0, IntervalKind.SharpThird, "E♯")]
    [InlineData(0, IntervalKind.FlatFourth, "F♭")]
    [InlineData(0, IntervalKind.DoubleFlatThirteenth, "A♭♭ (= G)")]
    [InlineData(0, IntervalKind.FlatFourteenth, "B♭")]
    [InlineData(3, IntervalKind.Prime, "E♭")]
    [InlineData(0, IntervalKind.SharpPrime, "C♯")]
    [InlineData(0, IntervalKind.FlatOctave, "C♭")]
    [InlineData(11, IntervalKind.SharpSixth, "G♯♯ (= A)")]
    [InlineData(1, IntervalKind.DoubleFlatSixth, "B♭♭♭ (= A♭)")]
    public void SpellsRareIntervalsAndSaysWhichNoteItIs(int root, IntervalKind interval, string expected) =>
        Assert.Equal(expected, IntervalTask.Create(root, interval, false).TargetName(Core.Tuner.NoteNaming.English, false));

    [Fact]
    public void EveryIntervalOfEveryRootCanBeSolved()
    {
        foreach (var kind in Intervals.All)
        {
            for (var root = 0; root < 12; root++)
            {
                var task = IntervalTask.Create(root, kind, flatSixth: root % 2 == 0);
                var semitones = Intervals.Step(kind).Semitones;
                Assert.Equal((root + semitones) % 12, task.Target.Pitch);
                Assert.Equal(IntervalAnswer.Correct, task.Check(root + semitones)); // auch wenn er wie der Grundton klingt
                Assert.Equal(task, IntervalTask.FromFile(task.ToFile(), flatSixth: root % 2 == 0));
            }
        }
    }

    [Fact]
    public void AFixedRootBecomesTheOnlyOneToChooseFrom()
    {
        var settings = IntervalExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(3, false)).ForPractice();
        Assert.Null(settings.Root);
        Assert.Equal([3], settings.Roots.EffectiveKeys);
        Assert.Equal(12, IntervalExerciseSettings.Default.WithRoots(roots => roots.WithRootGeneratorRoot()).ForPractice().Roots.EffectiveKeys.Count);
        Assert.True(IntervalExerciseSettings.Default.ForPractice().IsDefault);
    }

    [Fact]
    public void ASkippedTaskCanStillBeAnswered()
    {
        var random = new Random(1);
        var run = PracticeRun.Shuffle(["a", "b", "c", "d"], random).Next(false, random, skipped: true).Next(false, random, skipped: true).Next(false, random);
        Assert.Equal([TaskOutcome.Skipped, TaskOutcome.Skipped, TaskOutcome.Wrong, TaskOutcome.Open], Enumerable.Range(0, 4).Select(run.OutcomeAt));

        var later = run.AnswerSkipped(0, solved: true).AnswerSkipped(1, solved: false);
        Assert.Equal([TaskOutcome.Right, TaskOutcome.Wrong, TaskOutcome.Wrong, TaskOutcome.Open], Enumerable.Range(0, 4).Select(later.OutcomeAt));
        Assert.Equal(new PracticeTally(1, 2, 0), later.Tally);
        Assert.Same(later, later.AnswerSkipped(1, solved: true)); // beantwortet ist beantwortet
        Assert.Same(later, later.AnswerSkipped(3, solved: true));
        Assert.Equal([run.TaskAt(1), run.TaskAt(2)], later.Next(true, random).Tasks.Skip(4).OrderBy(task => task == run.TaskAt(2)));
    }

    [Fact]
    public void CountsHowTheTasksOfARoundWent()
    {
        var random = new Random(1);
        var run = PracticeRun.Shuffle(["a", "b", "c", "d"], random);
        Assert.Equal(default, run.Tally);
        run = run.Next(true, random).Next(false, random).Next(false, random, skipped: true);
        Assert.Equal(new PracticeTally(1, 1, 1), run.Tally);
        Assert.Equal(2, run.Tally.Again);
        run = run.Next(true, random);
        Assert.Equal((2, default(PracticeTally)), (run.RoundCount, run.Tally)); // die Wiederholung zählt neu
    }
}
