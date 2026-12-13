using JustPractise.Core.Analysis;
using JustPractise.Core.Pieces;

namespace JustPractise.Core.Tests.Pieces;

public sealed class NameHintsTests
{
    [Theory]
    [InlineData("Menuett a-Moll.mp3", "Am")]
    [InlineData("Sonate B-Dur.mp3", "Bb")]
    [InlineData("Sonate Es-Dur - Playalong.mp3", "Eb")]
    [InlineData("Etüde fis-Moll.mp3", "F#m")]
    [InlineData("Walzer As Dur.mp3", "Ab")]
    [InlineData("Song Bb major.mp3", "Bb")]
    [InlineData("Song - E minor.mp3", "Em")]
    [InlineData("Blues in G.mp3", "G")]
    [InlineData("Blues in Bb 120.mp3", "Bb")]
    [InlineData("Blues in F#m.mp3", "F#m")]
    [InlineData("Blues in B.mp3", null)]        // deutsch B♭, englisch H: lieber erkennen
    [InlineData("Once in A Lifetime.mp3", null)]
    [InlineData("Alone in Berlin.mp3", null)]
    [InlineData("Autumn Leaves Eb.mp3", null)]  // Stimmung des Instruments, keine Tonart
    [InlineData("Autumn Leaves.mp3", null)]
    [InlineData("Track 55 C Dur 100 Eb Instr.mp3", "Eb")] // für Es-Instrumente geschrieben, klingt in Es
    [InlineData("Track 56 G Dur 100 Bb Bck.mp3", "F")]
    [InlineData("Skala F Dur Alto.mp3", null)]
    [InlineData("Improvise In C-F-G-C Major.mp3", null)]
    public void ReadsTheKeyFromTheName(string fileName, string? key) =>
        Assert.Equal(PieceKey.FromFile(key), NameHints.Read(fileName).Key);

    [Theory]
    [InlineData("Blues 60bpm.mp3", 60)]
    [InlineData("Blues - Playalong 120.mp3", 120)]
    [InlineData("Blues 80 - Demo.mp3", 80)]
    [InlineData("Bossa100.mp3", 100)]
    [InlineData("30 Blues 30.mp3", null)]       // Titelnummer
    [InlineData("07 Blues.mp3", null)]
    [InlineData("Take 5.mp3", null)]
    [InlineData("Blues 1959.mp3", null)]
    [InlineData("Fall ´90.mp3", null)]
    public void ReadsTheTempoFromTheName(string fileName, int? bpm) => Assert.Equal(bpm, NameHints.Read(fileName).Bpm);
}
