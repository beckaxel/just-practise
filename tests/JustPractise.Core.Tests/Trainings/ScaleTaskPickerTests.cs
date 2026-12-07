using System.Text.Json;
using JustPractise.Core.Trainings;

namespace JustPractise.Core.Tests.Trainings;

public sealed class ScaleTaskPickerTests
{
    private static readonly JsonSerializerOptions CamelCase = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [Fact]
    public void NeverRepeatsThePreviousTask()
    {
        var random = new Random(3);
        ScaleTask? previous = null;
        for (var i = 0; i < 500; i++)
        {
            var task = ScaleTaskPicker.Next([0, 7], [ScaleKind.Major], [Rhythm.Eighths], [Phrasing.AllSlurred], [ScalePattern.UpDown], previous, random);
            Assert.NotEqual(previous, task);
            previous = task;
        }
    }

    [Fact]
    public void PicksOnlyFromWhatIsChosenAndCombinesOnlyWhatFits()
    {
        var random = new Random(11);
        ScaleTask? previous = null;
        for (var i = 0; i < 500; i++)
        {
            var task = ScaleTaskPicker.Next(
                [2, 9], [ScaleKind.Dorian, ScaleKind.Blues], [Rhythm.Triplets, Rhythm.Eighths],
                [Phrasing.AccentEveryThird, Phrasing.TwoSlurredTwoTongued], [ScalePattern.Thirds], previous, random);

            Assert.True(task.Root is 2 or 9);
            Assert.True(task.Scale is ScaleKind.Dorian or ScaleKind.Blues);
            Assert.Equal(ScalePattern.Thirds, task.Pattern);
            Assert.True(Rhythms.Fit(task.Rhythm, task.Phrasing));
            previous = task;
        }
    }

    [Fact]
    public void FallsBackToPhrasingsThatFitWhenNoChosenOneDoes()
    {
        var pairs = ScaleTaskPicker.Pairs([Rhythm.Triplets], [Phrasing.TwoSlurredTwoTongued]);

        Assert.Contains((Rhythm.Triplets, Phrasing.AllSlurred), pairs);
        Assert.All(pairs, pair => Assert.True(Rhythms.Fit(pair.Rhythm, pair.Phrasing)));
    }

    [Fact]
    public void ReachesEveryCombination()
    {
        var random = new Random(5);
        var seen = new HashSet<ScaleTask>();
        ScaleTask? previous = null;
        for (var i = 0; i < 2000; i++)
        {
            previous = ScaleTaskPicker.Next([0, 5], [ScaleKind.Major, ScaleKind.NaturalMinor], [Rhythm.Quarters], [Phrasing.AllSlurred, Phrasing.AllTongued], [ScalePattern.UpDown], previous, random);
            seen.Add(previous);
        }

        Assert.Equal(8, seen.Count);
    }

    [Fact]
    public void StoresOnlyWhatDiffersFromTheDefault()
    {
        var settings = ScaleTrainingSettings.Default
            .WithScales(ScaleKinds.Default)
            .WithRhythms(Rhythms.All)
            .WithKeys([0, 7, 2, 9, 4, 11, 6, 1, 8, 3, 10, 5])
            .WithPatterns([ScalePattern.UpDown]);

        Assert.True(settings.IsDefault);

        var changed = settings.WithScales([ScaleKind.Dorian, ScaleKind.Major]).WithKeys([3, 0]).WithUseKeyOfTheWeek(true);

        Assert.Equal(["major", "dorian"], changed.Scales);
        Assert.Equal(["C", "Eb"], changed.Keys);
        Assert.Equal([ScaleKind.Major, ScaleKind.Dorian], changed.EffectiveScales);
        Assert.Equal([0, 3], changed.EffectiveKeys);
        Assert.True(changed.EffectiveUseKeyOfTheWeek);
    }

    [Fact]
    public void IgnoresUnknownNamesFromANewerVersion()
    {
        var settings = JsonSerializer.Deserialize<ScaleTrainingSettings>(
            """{"scales":["bebop","lydian"],"rhythms":["quintuplets"],"keys":["X"]}""",
            CamelCase)!;

        Assert.Equal([ScaleKind.Lydian], settings.EffectiveScales);
        Assert.Equal(Rhythms.All, settings.EffectiveRhythms);
        Assert.Equal(12, settings.EffectiveKeys.Count);
    }
}
