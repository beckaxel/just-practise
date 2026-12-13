using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Placement;
using JustPractise.Core.Tools;

namespace JustPractise.Core.Settings;

/// <summary>Inhalt von <c>device.json</c>: was nur auf diesem Rechner Sinn ergibt. Wird nie exportiert.</summary>
public sealed record DeviceMemory
{
    public const int CurrentFormat = 1;

    [JsonPropertyOrder(-1)]
    public int Format { get; init; } = CurrentFormat;

    /// <summary>Die gewählten Musikordner als absolute Pfade.</summary>
    public IReadOnlyList<string> MusicFolders { get; init; } = [];

    /// <summary>
    /// Die zuletzt gewählte Stelle in der Bibliothek (ein Ordner) als absoluter Pfad; die Pfadzeile zeigt sie.
    /// Ältere Versionen haben hier den zuletzt geöffneten Ordner gemerkt; der Baum klappt ihn dann beim Start auf.
    /// </summary>
    public string? LastFolder { get; init; }

    /// <summary>Das Eingabegerät des Stimmgeräts (Name); <c>null</c> für das Standardgerät.</summary>
    public string? InputDevice { get; init; }

    /// <summary>
    /// Wo die Töne der Übungen klingen: der Name eines MIDI-Geräts, z. B. eines E-Pianos; <c>null</c> für den
    /// Lautsprecher.
    /// </summary>
    public string? ToneOutput { get; init; }

    /// <summary>
    /// Was man auf einem MIDI-Keyboard spielt, klingt über den Lautsprecher; für Keyboards ohne eigenen Klang. Ohne
    /// Angabe aus, denn ein E-Piano klingt selbst.
    /// </summary>
    public bool? MidiKeysSound { get; init; }

    /// <summary>Der Entwickler-Modus zeigt Angaben für die Fehlersuche, z. B. verspätete Audio-Callbacks.</summary>
    public DeveloperSettings Developer { get; init; } = DeveloperSettings.Default;

    /// <summary>Was in der Bibliothek aufgeklappt und gewählt war.</summary>
    public LibraryState Library { get; init; } = LibraryState.Default;

    /// <summary>Aufteilung des Hauptfensters, z. B. die Breite der Bibliothek.</summary>
    public LayoutState Layout { get; init; } = LayoutState.Default;

    /// <summary>Welche Werkzeuge im Werkzeugbereich an sind und in welcher Reihenfolge.</summary>
    public ToolsState Tools { get; init; } = ToolsState.Default;

    /// <summary>Lage des Hauptfensters beim letzten Beenden; <c>null</c> vor dem ersten Beenden.</summary>
    public WindowPlacement? Window { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }
}

/// <summary>Der Entwickler-Modus, pro Rechner; standardmäßig aus.</summary>
public sealed record DeveloperSettings : IDataSection
{
    public static DeveloperSettings Default { get; } = new();

    public bool Enabled { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => !Enabled && Unknown is not { Count: > 0 };
}

/// <summary>Der Zustand des Bibliotheksbaums beim Beenden.</summary>
public sealed record LibraryState : IDataSection
{
    public static LibraryState Default { get; } = new();

    /// <summary>Aufgeklappte Ordner als absolute Pfade.</summary>
    public IReadOnlyList<string> ExpandedFolders { get; init; } = [];

    /// <summary>Aufgeklappte Stücke mit mehreren Dateien: Ordner und Titel, als Pfad zusammengesetzt.</summary>
    public IReadOnlyList<string> ExpandedPieces { get; init; } = [];

    /// <summary>Die gewählte Audiodatei als absoluter Pfad; sie wird beim Start wieder geladen.</summary>
    public string? SelectedFile { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault =>
        ExpandedFolders.Count == 0 && ExpandedPieces.Count == 0 && SelectedFile is null && Unknown is not { Count: > 0 };
}

/// <summary>Die Aufteilung des Hauptfensters.</summary>
public sealed record LayoutState : IDataSection
{
    public static LayoutState Default { get; } = new();

    /// <summary>Breite der Bibliothek in geräteunabhängigen Einheiten; <c>null</c> für die Standardbreite.</summary>
    public double? LibraryWidth { get; init; }

    /// <summary>Die Bibliothek ist auf eine schmale Leiste eingeklappt; ausgeklappt hat sie wieder <see cref="LibraryWidth"/>.</summary>
    public bool LibraryCollapsed { get; init; }

    /// <summary>Der Reiter der linken Seite: <c>exercises</c>; <c>null</c> heißt Bibliothek.</summary>
    public string? Sidebar { get; init; }

    /// <summary>Die zuletzt gewählte Übung, z. B. <c>scales</c>; <c>null</c> heißt das erste.</summary>
    public string? Exercise { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => LibraryWidth is null && !LibraryCollapsed && Sidebar is null && Exercise is null && Unknown is not { Count: > 0 };
}
