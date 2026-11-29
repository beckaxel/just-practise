using JustPractise.Audio.Metronome;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Tests.Metronome;

public sealed class ClickSoundTests
{
    private const int SampleRate = 48000;

    public static TheoryData<ClickSet> Sets => [.. Enum.GetValues<ClickSet>()];

    private static float Peak(ReadOnlyMemory<float> sound) => sound.ToArray().Max(Math.Abs);

    [Theory]
    [MemberData(nameof(Sets))]
    public void EverySetHasThreeShortSoundsOfTheSamePeak(ClickSet set)
    {
        var sound = ClickSound.Create(SampleRate, set);

        Assert.Equal(set, sound.Set);
        foreach (var clip in new[] { sound.Accented, sound.Normal, sound.Subdivision })
        {
            Assert.InRange(clip.Length, SampleRate / 200, SampleRate / 2); // 5 ms bis 0,5 s
            Assert.Equal(ClickSound.Amplitude, Peak(clip), 3);
            Assert.All(clip.ToArray(), sample => Assert.True(float.IsFinite(sample)));
        }

        Assert.NotEqual(sound.Accented.ToArray(), sound.Normal.ToArray());
        Assert.True(sound.Subdivision.Length <= sound.Normal.Length);
    }

    [Theory]
    [MemberData(nameof(Sets))]
    public void SoundsTheSameEveryTime(ClickSet set) =>
        Assert.Equal(ClickSound.Create(SampleRate, set).Normal.ToArray(), ClickSound.Create(SampleRate, set).Normal.ToArray());
}
