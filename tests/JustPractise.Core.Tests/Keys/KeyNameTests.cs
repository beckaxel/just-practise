using JustPractise.Core.Keys;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Keys;

public sealed class KeyNameTests
{
    [Fact]
    public void SpellsTheCircleLikeKeySignatures()
    {
        Assert.Equal(
            ["C", "G", "D", "A", "E", "H", "F♯", "D♭", "A♭", "E♭", "B", "F"],
            KeyDeck.Circle.Select(key => KeyName.Display(key, flatSixth: false, NoteNaming.German)));
        Assert.Equal(
            ["C", "G", "D", "A", "E", "B", "G♭", "D♭", "A♭", "E♭", "B♭", "F"],
            KeyDeck.Circle.Select(key => KeyName.Display(key, flatSixth: true, NoteNaming.English)));
    }

    [Theory]
    [InlineData("C", 0)]
    [InlineData("F#", 6)]
    [InlineData("Gb", 6)]
    [InlineData("bb", 10)]
    [InlineData(" Eb ", 3)]
    [InlineData("Cb", 11)]
    [InlineData("B#", 0)]
    [InlineData("H", null)]
    [InlineData("", null)]
    [InlineData("C#x", null)]
    public void ReadsFileNames(string name, int? expected)
    {
        Assert.Equal(expected, KeyName.FromFile(name));
    }

    [Fact]
    public void WritesFileNamesWithTheChosenSixth()
    {
        Assert.Equal("F#", KeyName.ToFile(6, flatSixth: false));
        Assert.Equal("Gb", KeyName.ToFile(6, flatSixth: true));
        Assert.Equal("Bb", KeyName.ToFile(10, flatSixth: false));
    }
}
