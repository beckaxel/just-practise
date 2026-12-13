using JustPractise.Core.Tools;

namespace JustPractise.App.Shell;

/// <summary>
/// Ein Werkzeug im Werkzeugbereich. Es bringt selbst mit, was der Werkzeugbereich von ihm braucht; Karte,
/// Einstellungen und Schalter behandeln alle Werkzeuge gleich.
/// </summary>
public interface ITool
{
    ToolKind Kind { get; }

    /// <summary>Der große Knopf auf der Karte: starten und anhalten, einschalten oder eine Karte ziehen.</summary>
    void Trigger();

    /// <summary>Das Werkzeug wird ausgeschaltet und läuft nicht unsichtbar weiter.</summary>
    void SwitchOff()
    {
    }

    /// <summary>Hält die Anzeige aktuell, etwa 30-mal pro Sekunde.</summary>
    void Tick()
    {
    }

    /// <summary>Gleich klappen die Einstellungen auf.</summary>
    void PrepareSettings()
    {
    }
}
