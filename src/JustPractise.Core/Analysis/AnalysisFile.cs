using System.Text.Json;
using System.Text.Json.Serialization;

namespace JustPractise.Core.Analysis;

/// <summary>Inhalt von <c>analysis.json</c> im Cache: was die App aus den Aufnahmen erkannt hat. Darf jederzeit gelöscht werden.</summary>
public sealed record AnalysisFile
{
    public const int CurrentFormat = 1;

    /// <summary>Steigt, wenn das Verfahren besser wird; ältere Ergebnisse gelten dann nicht mehr.</summary>
    public const int CurrentMethod = 1;

    [JsonPropertyOrder(-1)]
    public int Format { get; init; } = CurrentFormat;

    /// <summary>Über den absoluten Pfad der Audiodatei.</summary>
    public IReadOnlyDictionary<string, AnalysisEntry> Files { get; init; } = new Dictionary<string, AnalysisEntry>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    public AnalysisFile With(string path, AnalysisEntry entry) =>
        this with { Files = new Dictionary<string, AnalysisEntry>(Files, StringComparer.Ordinal) { [path] = entry } };
}

/// <summary>Das Ergebnis für eine Datei. Es gilt, solange Größe und Änderungszeit dieselben sind.</summary>
public sealed record AnalysisEntry
{
    public int Method { get; init; }

    public long Size { get; init; }

    /// <summary>Die Änderungszeit in UTC als Ticks.</summary>
    public long Modified { get; init; }

    public string? Key { get; init; }

    public string? SecondKey { get; init; }

    public int? Bpm { get; init; }

    public int Cents { get; init; }

    public static AnalysisEntry From(PieceAnalysis analysis, long size, long modified)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        return new AnalysisEntry
        {
            Method = AnalysisFile.CurrentMethod,
            Size = size,
            Modified = modified,
            Key = analysis.Key?.ToFile(),
            SecondKey = analysis.SecondKey?.ToFile(),
            Bpm = analysis.Bpm,
            Cents = analysis.Cents,
        };
    }

    public PieceAnalysis? For(long size, long modified) =>
        Method == AnalysisFile.CurrentMethod && Size == size && Modified == modified
            ? new PieceAnalysis(PieceKey.FromFile(Key), PieceKey.FromFile(SecondKey), Bpm, Cents)
            : null;
}
