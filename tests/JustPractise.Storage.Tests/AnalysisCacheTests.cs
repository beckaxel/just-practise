using JustPractise.Core.Analysis;

namespace JustPractise.Storage.Tests;

public sealed class AnalysisCacheTests : IDisposable
{
    private static readonly PieceAnalysis Analysis = new(new PieceKey(7, false), new PieceKey(4, true), 132, -12);

    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private AnalysisCache Cache() => new(new AppDataLocation(_directory.Path).Analysis());

    [Fact]
    public async Task RemembersAResultAcrossStarts()
    {
        var file = _directory.Create("a.mp3", "x");
        var cache = Cache();
        Assert.Null(cache.Find(file));

        cache.Store(file, Analysis);
        await cache.FlushAsync();

        Assert.Equal(Analysis, Cache().Find(file));
    }

    [Fact]
    public async Task ForgetsAResultWhenTheFileChanges()
    {
        var file = _directory.Create("a.mp3", "x");
        var cache = Cache();
        cache.Store(file, Analysis);
        await cache.FlushAsync();

        File.WriteAllText(file, "something else");

        Assert.Null(cache.Find(file));
    }

    [Fact]
    public async Task IgnoresAMissingFile()
    {
        var cache = Cache();
        cache.Store(_directory.File("gone.mp3"), Analysis);
        await cache.FlushAsync();

        Assert.Null(cache.Find(_directory.File("gone.mp3")));
    }
}
