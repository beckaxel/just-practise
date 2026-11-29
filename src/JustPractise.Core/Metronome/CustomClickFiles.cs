namespace JustPractise.Core.Metronome;

/// <summary>Eigene Audiodateien für die Klänge des Metronoms, als Pfade; <c>null</c> heißt dort den Klick.</summary>
public sealed record CustomClickFiles(string? Accent, string? Beat, string? Subdivision)
{
    public static CustomClickFiles None { get; } = new(null, null, null);

    public string? For(ClickLevel level) => level switch
    {
        ClickLevel.Accent => Accent,
        ClickLevel.Subdivision => Subdivision,
        _ => Beat,
    };

    public CustomClickFiles With(ClickLevel level, string? path) => level switch
    {
        ClickLevel.Accent => this with { Accent = path },
        ClickLevel.Subdivision => this with { Subdivision = path },
        _ => this with { Beat = path },
    };
}
