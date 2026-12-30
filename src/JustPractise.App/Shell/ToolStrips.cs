using JustPractise.App.Keys;
using JustPractise.App.Metronome;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Die Werkzeuge der neuen Oberfläche, die sich über das Menü ein- und ausblenden lassen.</summary>
/// <remarks>
/// Vom Player und den Streifen ist immer genau eins aufgeklappt: Klappt man eins auf, geht das vorige zu. Klappt ein
/// Werkzeug zu oder verschwindet es, geht der Player auf; klappt der Player zu, das zuletzt aufgeklappte Werkzeug, das
/// zu sehen ist. Ohne sichtbares Werkzeug bleibt der Player aufgeklappt.
/// </remarks>
public sealed class ToolStrips
{
    public ToolStrips(
        TunerViewModel tuner, CircleOfFifthsViewModel circle, MetronomeViewModel metronome, TimerViewModel timer,
        DataFileKeeper<DeviceMemory> memory, DataFileKeeper<AppSettings> settings)
    {
        Tuner = new ToolStrip(tuner, belowByDefault: false, memory, settings);
        Circle = new ToolStrip(circle, belowByDefault: true, memory, settings);
        Metronome = new ToolStrip(metronome, belowByDefault: true, memory, settings);
        Timer = new HeaderTool(timer, memory);
        Player = new PlayerStrip();

        ToolStrip[] tools = [Tuner, Circle, Metronome];
        IExpandable[] all = [Player, .. tools];
        IExpandable open = tools.FirstOrDefault(tool => tool is { IsShown: true, IsExpanded: true }) ?? (IExpandable)Player;
        ToolStrip? last = open as ToolStrip;
        Player.CanCollapse = tools.Any(tool => tool.IsShown);
        foreach (var tool in tools)
        {
            tool.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ToolStrip.IsShown))
                {
                    Player.CanCollapse = tools.Any(other => other.IsShown);
                }
            };
        }

        foreach (var part in all)
        {
            if (part != open)
            {
                part.Collapse();
            }

            part.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(IExpandable.IsExpanded))
                {
                    return;
                }

                if (part.IsExpanded)
                {
                    last = part as ToolStrip ?? last;
                    foreach (var other in all.Where(other => other != part))
                    {
                        other.Collapse();
                    }
                }
                else if (!all.Any(other => other.IsExpanded))
                {
                    // Für den Player springt das zuletzt aufgeklappte Werkzeug ein, für ein Werkzeug der Player.
                    var next = part == Player ? last is { IsShown: true } ? last : tools.FirstOrDefault(tool => tool.IsShown) : null;
                    ((IExpandable?)next ?? Player).Expand();
                }
            };
        }
    }

    public PlayerStrip Player { get; }

    public ToolStrip Tuner { get; }

    public ToolStrip Circle { get; }

    public ToolStrip Metronome { get; }

    public HeaderTool Timer { get; }

    /// <summary>Stimmgerät, Quintenzirkel und Metronom gibt es nur beim Mitspielen; den Übetimer immer.</summary>
    public void SetPlayingAlong(bool playingAlong) => Tuner.IsOffered = Circle.IsOffered = Metronome.IsOffered = playingAlong;

    /// <summary>Das Werkzeug ist zu sehen und darf auf Tastenkürzel hören.</summary>
    public bool IsShown(ToolKind tool) => tool switch
    {
        ToolKind.Tuner => Tuner.IsVisible,
        ToolKind.CircleOfFifths => Circle.IsVisible,
        ToolKind.Metronome => Metronome.IsVisible,
        ToolKind.Timer => Timer.IsShown,
        _ => false,
    };
}
