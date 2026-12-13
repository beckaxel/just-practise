using JustPractise.Core.Analysis;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Pieces;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Tests.Analysis;

public sealed class PieceKeyTests
{
    [Fact]
    public void EveryKeySurvivesTheFile()
    {
        for (var root = 0; root < 12; root++)
        {
            Assert.Equal(new PieceKey(root, false), PieceKey.FromFile(new PieceKey(root, false).ToFile()));
            Assert.Equal(new PieceKey(root, true), PieceKey.FromFile(new PieceKey(root, true).ToFile()));
        }

        Assert.Equal("Ebm", new PieceKey(3, true).ToFile());
        Assert.Null(PieceKey.FromFile(null));
        Assert.Null(PieceKey.FromFile("m"));
        Assert.Null(PieceKey.FromFile("quatsch"));
    }

    [Theory]
    [InlineData(10, false, "B", "B♭")]
    [InlineData(11, true, "h", "B")]
    [InlineData(3, true, "e♭", "E♭")]
    [InlineData(8, false, "A♭", "A♭")]
    [InlineData(8, true, "g♯", "G♯")]
    [InlineData(1, true, "c♯", "C♯")]
    [InlineData(6, false, "F♯", "F♯")]
    public void NamesTheRootAsWrittenInTheKey(int root, bool minor, string german, string english)
    {
        Assert.Equal(german, new PieceKey(root, minor).RootName(NoteNaming.German));
        Assert.Equal(english, new PieceKey(root, minor).RootName(NoteNaming.English));
    }

    [Fact]
    public void TransposesForAnInstrument()
    {
        Assert.Equal(new PieceKey(2, false), new PieceKey(5, false).Transposed(9)); // F-Dur liest das Altsax als D-Dur
        Assert.Equal(new PieceKey(11, true), new PieceKey(1, true).Transposed(-2));
    }

    [Fact]
    public void ACorrectionIsWrittenToTheSidecarAndCanBeTakenBack()
    {
        var settings = FileSettings.Default.WithKey(new PieceKey(6, true)).WithBpm(1000);
        Assert.False(settings.IsDefault);

        var json = AppDataFiles.Sidecar.Write(new SidecarFile().WithSettings("a.mp3", settings));
        var read = AppDataFiles.Sidecar.Read(json).Value.SettingsFor("a.mp3");

        Assert.Equal("F#m", read.Key);
        Assert.Equal(400, read.Bpm);
        Assert.True(read.WithKey(null).WithBpm(null).IsDefault);
    }
}
