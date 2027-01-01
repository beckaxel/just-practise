using System.Text.Json;
using System.Text.Json.Serialization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Instruments;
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

    /// <summary>Das Ausgabegerät (Name); <c>null</c> für das Standardgerät.</summary>
    public string? OutputDevice { get; init; }

    /// <summary>Das Eingabegerät des Stimmgeräts (Name); <c>null</c> für das Standardgerät.</summary>
    public string? InputDevice { get; init; }

    /// <summary>
    /// Wo die Töne der Übungen klingen: der Name eines MIDI-Geräts, z. B. eines E-Pianos; <c>null</c> für den
    /// Lautsprecher.
    /// </summary>
    public string? ToneOutput { get; init; }

    /// <summary>Das MIDI-Gerät, auf das die Übungen hören (Name); <c>null</c> für alle.</summary>
    public string? MidiInput { get; init; }

    /// <summary>
    /// Was man auf einem MIDI-Keyboard spielt, klingt über den Lautsprecher; für Keyboards ohne eigenen Klang. Ohne
    /// Angabe aus, denn ein E-Piano klingt selbst.
    /// </summary>
    public bool? MidiKeysSound { get; init; }

    /// <summary>
    /// Die Gesamtlautstärke in dB; ohne Angabe 0. Sie gehört zu den Lautsprechern dieses Rechners, deshalb steht sie
    /// nicht in den Einstellungen.
    /// </summary>
    public double? MasterVolumeDb { get; init; }

    /// <summary>
    /// Wie groß die App alles zeigt, in Prozent und zusätzlich zur Skalierung des Systems; <c>null</c> für 100. Welche
    /// Werte es gibt, steht in <see cref="DisplayPercents"/>.
    /// </summary>
    public int? DisplayPercent { get; init; }

    /// <summary>Der Entwickler-Modus zeigt Angaben für die Fehlersuche, z. B. verspätete Audio-Callbacks.</summary>
    public DeveloperSettings Developer { get; init; } = DeveloperSettings.Default;

    /// <summary>Was in der Bibliothek aufgeklappt und gewählt war.</summary>
    public LibraryState Library { get; init; } = LibraryState.Default;

    /// <summary>
    /// Musikordner und Bibliothek der weiteren Instrumente, über deren Kennung; die des Hauptinstruments stehen in
    /// <see cref="MusicFolders"/>, <see cref="LastFolder"/> und <see cref="Library"/>.
    /// </summary>
    public IReadOnlyDictionary<string, InstrumentLibrary> InstrumentLibraries { get; init; } = new Dictionary<string, InstrumentLibrary>();

    /// <summary>Aufteilung des Hauptfensters, z. B. die Breite der Bibliothek.</summary>
    public LayoutState Layout { get; init; } = LayoutState.Default;

    /// <summary>Welche Werkzeuge im Werkzeugbereich an sind und in welcher Reihenfolge.</summary>
    public ToolsState Tools { get; init; } = ToolsState.Default;

    /// <summary>
    /// Welche Werkzeuge der neuen Oberfläche eingeblendet und aufgeklappt sind, über ihren Namen, z. B. <c>tuner</c>; in
    /// den Modi „Technik“ und „Theorie“ mit dem Modus davor, z. B. <c>theory.tuner</c>.
    /// </summary>
    public IReadOnlyDictionary<string, ToolStripState> ToolStrips { get; init; } = new Dictionary<string, ToolStripState>();

    /// <summary>Lage des Hauptfensters beim letzten Beenden; <c>null</c> vor dem ersten Beenden.</summary>
    public WindowPlacement? Window { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>Die Anzeigegrößen zur Wahl; kleiner wären Knöpfe mit dem Finger nicht mehr sicher zu treffen.</summary>
    public static IReadOnlyList<int> DisplayPercents { get; } = [70, 80, 90, 100, 110, 120, 130];

    /// <summary>Die geltende Anzeigegröße; ein Wert, den es nicht gibt, zählt als 100.</summary>
    [JsonIgnore]
    public int EffectiveDisplayPercent => DisplayPercent is { } percent && DisplayPercents.Contains(percent) ? percent : 100;

    public DeviceMemory WithDisplayPercent(int percent) => this with { DisplayPercent = percent == 100 ? null : percent };

    /// <summary>Musikordner und Bibliothek eines Instruments; <c>null</c> für das Hauptinstrument.</summary>
    public InstrumentLibrary LibraryFor(string? instrument) => instrument is null
        ? new InstrumentLibrary { MusicFolders = MusicFolders, LastFolder = LastFolder, Library = Library }
        : InstrumentLibraries.GetValueOrDefault(instrument) ?? InstrumentLibrary.Default;

    public DeviceMemory WithToolStrip(string tool, ToolStripState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return this with { ToolStrips = ToolStrips.With(tool, state) };
    }

    public DeviceMemory WithLibrary(string? instrument, InstrumentLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        if (instrument is null)
        {
            return this with { MusicFolders = library.MusicFolders, LastFolder = library.LastFolder, Library = library.Library };
        }

        return this with { InstrumentLibraries = InstrumentLibraries.With(instrument, library) };
    }
}

/// <summary>Musikordner und Zustand der Bibliothek für ein Instrument.</summary>
public sealed record InstrumentLibrary : IDataSection
{
    public static InstrumentLibrary Default { get; } = new();

    /// <inheritdoc cref="DeviceMemory.MusicFolders"/>
    public IReadOnlyList<string> MusicFolders { get; init; } = [];

    /// <inheritdoc cref="DeviceMemory.LastFolder"/>
    public string? LastFolder { get; init; }

    public LibraryState Library { get; init; } = LibraryState.Default;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => MusicFolders.Count == 0 && LastFolder is null && Library.IsDefault && Unknown is not { Count: > 0 };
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

    /// <summary>Der Reiter der linken Seite oder der Modus: <c>technique</c> oder <c>exercises</c>; <c>null</c> heißt Bibliothek.</summary>
    public string? Sidebar { get; init; }

    /// <summary>Die zuletzt gewählte Übung, z. B. <c>scales</c>; <c>null</c> heißt das erste.</summary>
    public string? Exercise { get; init; }

    /// <summary>
    /// Gruppen auf den Einstellungsseiten der Übungen, die anders als ab Werk auf- oder zugeklappt sind, über ihren
    /// Namen, z. B. <c>scales.modes</c>.
    /// </summary>
    public IReadOnlyDictionary<string, bool> Groups { get; init; } = new Dictionary<string, bool>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    [JsonIgnore]
    public bool IsDefault => LibraryWidth is null && !LibraryCollapsed && Sidebar is null && Exercise is null && Groups.Count == 0
        && Unknown is not { Count: > 0 };

    public bool IsGroupOpen(string name, bool isOpenByDefault) => Groups.TryGetValue(name, out var isOpen) ? isOpen : isOpenByDefault;

    public LayoutState WithGroup(string name, bool isOpen, bool isOpenByDefault)
    {
        var groups = new Dictionary<string, bool>(Groups);
        groups.Remove(name);
        if (isOpen != isOpenByDefault)
        {
            groups[name] = isOpen;
        }

        return this with { Groups = groups };
    }
}
