using JustPractise.App.Metronome;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Settings;
using JustPractise.Core.Tools;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Die Werkzeuge der neuen Oberfläche, die sich über das Menü ein- und ausblenden lassen.</summary>
/// <remarks>In der Leiste ist höchstens eins aufgeklappt: Klappt man eins auf, geht das andere zu.</remarks>
public sealed class ToolStrips
{
    private readonly ToolStrip[] _strips;
    private bool _isChangingMode;

    public ToolStrips(TunerViewModel tuner, MetronomeViewModel metronome, TimerViewModel timer, DataFileKeeper<DeviceMemory> memory)
    {
        Tuner = new ToolStrip(tuner, AppMode.PlayAlong, memory);
        Metronome = new ToolStrip(metronome, AppMode.PlayAlong, memory);
        Timer = new HeaderTool(timer, memory);
        _strips = [Tuner, Metronome];
        foreach (var strip in _strips)
        {
            strip.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ToolStrip.IsExpanded) && strip.IsExpanded && !_isChangingMode)
                {
                    CollapseAllBut(strip);
                }
            };
        }

        KeepOneExpanded();
    }

    public ToolStrip Tuner { get; }

    public ToolStrip Metronome { get; }

    public HeaderTool Timer { get; }

    /// <summary>Zeigt die Werkzeuge so, wie sie in diesem Modus zuletzt waren.</summary>
    public void ShowMode(AppMode mode)
    {
        _isChangingMode = true;
        foreach (var strip in _strips)
        {
            strip.ShowMode(mode);
        }

        _isChangingMode = false;
        KeepOneExpanded();
    }

    /// <summary>Klappt das aufgeklappte Werkzeug zu; gibt zurück, ob eins aufgeklappt war.</summary>
    public bool Collapse()
    {
        var open = Array.Find(_strips, strip => strip.IsExpanded);
        open?.Collapse();
        return open is not null;
    }

    /// <summary>Das Werkzeug ist zu sehen und darf auf Tastenkürzel hören.</summary>
    public bool IsShown(ToolKind tool) => tool switch
    {
        ToolKind.Tuner => Tuner.IsShown,
        ToolKind.Metronome => Metronome.IsShown,
        ToolKind.Timer => Timer.IsShown,
        _ => false,
    };

    /// <summary>In der Datei könnten auch beide als aufgeklappt stehen.</summary>
    private void KeepOneExpanded()
    {
        if (Array.Find(_strips, strip => strip.IsExpanded) is { } open)
        {
            CollapseAllBut(open);
        }
    }

    private void CollapseAllBut(ToolStrip open)
    {
        foreach (var other in _strips.Where(other => other != open))
        {
            other.Collapse();
        }
    }
}
