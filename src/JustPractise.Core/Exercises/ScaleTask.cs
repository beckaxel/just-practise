using System.Text.Json;
using JustPractise.Core.Keys;

namespace JustPractise.Core.Exercises;

/// <summary>Eine Aufgabe der Tonleiterübung: eine Tonart mit einer Tonleiter.</summary>
/// <param name="Root">der notierte Grundton als Tonklasse, 0 = C</param>
public readonly record struct ScaleTask(int Root, ScaleKind Kind)
{
    /// <summary>Jeder gewählte Grundton mit jeder gewählten Tonleiter, wie sie in einem <see cref="PracticeRun"/> heißen.</summary>
    public static IReadOnlyList<string> All(IReadOnlyList<int> roots, IReadOnlyList<ScaleKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(kinds);
        return [.. roots.SelectMany(root => kinds.Select(kind => new ScaleTask(root, kind).ToFile()))];
    }

    /// <summary>Der Name in <c>settings.json</c>, z. B. <c>Eb dorian</c>.</summary>
    public string ToFile() => $"{KeyName.ToFile(Root, flatSixth: false)} {JsonNamingPolicy.CamelCase.ConvertName(Kind.ToString())}";

    /// <summary>Liest einen Namen wie <c>Eb dorian</c>; unbekannte ergeben <c>null</c>.</summary>
    public static ScaleTask? FromFile(string? name) =>
        name?.Split(' ') is [var root, var scale]
        && KeyName.FromFile(root) is { } key
        && Enum.TryParse<ScaleKind>(scale, ignoreCase: true, out var kind)
        && Enum.IsDefined(kind)
            ? new ScaleTask(key, kind)
            : null;
}
