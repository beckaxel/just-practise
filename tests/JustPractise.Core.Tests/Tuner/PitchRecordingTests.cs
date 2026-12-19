using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Tuner;

public sealed class PitchRecordingTests
{
    [Fact]
    public void KeepsEverythingFromTheStart()
    {
        var recording = new PitchRecording();
        for (var i = 0; i < 3000; i++)
        {
            recording.Advance(TimeSpan.FromMilliseconds(100));
            recording.Add(69, i);
        }

        Assert.Equal(3000, recording.Points.Count);
        Assert.Equal(TimeSpan.FromMilliseconds(100), recording.Points[0].At);
        Assert.Equal(TimeSpan.FromMinutes(5), recording.Duration);
    }

    [Fact]
    public void RunsOnWithoutANote()
    {
        var recording = new PitchRecording();
        recording.Add(69, 0);
        recording.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(TimeSpan.FromSeconds(5), recording.Duration - Assert.Single(recording.Points).At);
    }

    [Fact]
    public void FindsTheFirstPointFromATime()
    {
        var recording = new PitchRecording();
        for (var i = 0; i < 5; i++)
        {
            recording.Add(69, 0);
            recording.Advance(TimeSpan.FromSeconds(1));
        }

        int First(double seconds) => PitchRecording.FirstFrom(recording.Points, TimeSpan.FromSeconds(seconds));

        Assert.Equal(0, First(-1));
        Assert.Equal(2, First(2));
        Assert.Equal(3, First(2.5));
        Assert.Equal(5, First(9));
        Assert.Equal(0, PitchRecording.FirstFrom([], TimeSpan.Zero));
    }
}
