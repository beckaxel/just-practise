using JustPractise.Core.Analysis;

namespace JustPractise.Storage;

/// <summary>
/// Merkt sich, was aus den Aufnahmen erkannt wurde, damit jedes Stück nur einmal analysiert wird. Ein Ergebnis gilt,
/// solange Größe und Änderungszeit der Datei gleich bleiben.
/// </summary>
/// <remarks><see cref="Find"/> und <see cref="Store"/> lesen im Dateisystem; nicht vom UI-Thread aus aufrufen.</remarks>
public sealed class AnalysisCache(DataFileStore<AnalysisFile> store)
{
    private readonly Lazy<DataFileKeeper<AnalysisFile>> _file = new(() => new DataFileKeeper<AnalysisFile>(store));

    public PieceAnalysis? Find(string path) =>
        Stamp(path) is var (size, modified) && _file.Value.Value.Files.TryGetValue(path, out var entry)
            ? entry.For(size, modified)
            : null;

    public void Store(string path, PieceAnalysis analysis)
    {
        if (Stamp(path) is var (size, modified))
        {
            _file.Value.Update(file => file.With(path, AnalysisEntry.From(analysis, size, modified)));
        }
    }

    public Task FlushAsync() => _file.IsValueCreated ? _file.Value.FlushAsync() : Task.CompletedTask;

    private static (long Size, long Modified)? Stamp(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? (info.Length, info.LastWriteTimeUtc.Ticks) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
