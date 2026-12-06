using System.Text.Json;

namespace JustPractise.Core.Tools;

/// <summary>
/// Welche Werkzeuge im Werkzeugbereich an sind und in welcher Reihenfolge sie stehen. Die eingeschalteten teilen sich
/// die Breite gleichmäßig, Größen gibt es nicht.
/// </summary>
public sealed class ToolArrangement
{
    private readonly HashSet<ToolKind> _off;

    public ToolArrangement(IEnumerable<ToolKind> order, IEnumerable<ToolKind> off)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(off);
        Order = Complete(order);
        _off = [.. off.Where(Enum.IsDefined)];
    }

    /// <summary>Die Grundanordnung, alle an.</summary>
    public static IReadOnlyList<ToolKind> DefaultOrder { get; } = [ToolKind.KeyOfTheWeek, ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer];

    public static ToolArrangement Default { get; } = new(DefaultOrder, []);

    /// <summary>Alle Werkzeuge in ihrer Reihenfolge, auch die ausgeschalteten.</summary>
    public IReadOnlyList<ToolKind> Order { get; }

    /// <summary>Die eingeschalteten Werkzeuge in ihrer Reihenfolge: die Karten im Werkzeugbereich.</summary>
    public IReadOnlyList<ToolKind> Shown => [.. Order.Where(IsOn)];

    public bool IsOn(ToolKind tool) => !_off.Contains(tool);

    public ToolArrangement Switch(ToolKind tool, bool on) =>
        IsOn(tool) == on ? this : new ToolArrangement(Order, on ? _off.Where(other => other != tool) : [.. _off, tool]);

    /// <summary>Setzt ein Werkzeug an die Stelle <paramref name="index"/> der ganzen Reihenfolge.</summary>
    public ToolArrangement Move(ToolKind tool, int index)
    {
        var order = Order.Where(other => other != tool).ToList();
        order.Insert(Math.Clamp(index, 0, order.Count), tool);
        return order.SequenceEqual(Order) ? this : new ToolArrangement(order, _off);
    }

    public bool SameAs(ToolArrangement other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Order.SequenceEqual(other.Order) && _off.SetEquals(other._off);
    }

    /// <summary>Aus <c>device.json</c>; unbekannte Namen (z. B. von einer neueren Version) zählen nicht.</summary>
    public static ToolArrangement From(ToolsState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new ToolArrangement(Parse(state.Order), Parse(state.Off));
    }

    /// <summary>Für <c>device.json</c>; die Grundanordnung ohne ausgeschaltete Werkzeuge wird nicht gespeichert.</summary>
    public ToolsState ToState() => new()
    {
        Order = Order.SequenceEqual(DefaultOrder) ? [] : [.. Order.Select(Name)],
        Off = [.. Order.Where(tool => !IsOn(tool)).Select(Name)],
    };

    private static string Name(ToolKind tool) => JsonNamingPolicy.CamelCase.ConvertName(tool.ToString());

    private static IEnumerable<ToolKind> Parse(IEnumerable<string> names) =>
        names.Select(name => Enum.TryParse<ToolKind>(name, ignoreCase: true, out var tool) && Enum.IsDefined(tool) ? tool : (ToolKind?)null)
            .OfType<ToolKind>();

    /// <summary>
    /// Jedes Werkzeug genau einmal. Fehlt eines, z. B. weil es neu ist, kommt es an seinen Platz aus der
    /// Grundanordnung: hinter das nächste davorstehende, das schon da ist, sonst an den Anfang.
    /// </summary>
    private static List<ToolKind> Complete(IEnumerable<ToolKind> order)
    {
        var result = order.Where(Enum.IsDefined).Distinct().ToList();
        for (var i = 0; i < DefaultOrder.Count; i++)
        {
            var tool = DefaultOrder[i];
            if (result.Contains(tool))
            {
                continue;
            }

            var before = DefaultOrder.Take(i).Reverse().Select(other => result.IndexOf(other)).FirstOrDefault(index => index >= 0, -1);
            result.Insert(before + 1, tool);
        }

        return result;
    }
}
