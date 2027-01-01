# Technologiekonzept

> Arbeitsstand, noch nicht versioniert. Die fachlichen Anforderungen stehen in [funktionen.md](funktionen.md).

## Entscheidung

**just practise wird eine native Desktop-App in C#** mit:

- **Sprache:** C# auf .NET (aktuelle LTS-Version, derzeit .NET 10), Nullable Reference Types aktiv
- **UI-Framework:** [Avalonia](https://avaloniaui.net/) (ab Version 12.1)
- **Audio:** die plattformübergreifende .NET-Audio-Engine [SoundFlow](https://github.com/LSXPrime/SoundFlow) (gewählt in Prüfpunkt 2, [OwnAudioSharp](https://github.com/ModernMube/OwnAudioSharp) bleibt Ersatz)
- **Nativer Code:** Einzelne rechenintensive Bausteine (z. B. Time-Stretching) dürfen in C oder C++ umgesetzt und per P/Invoke eingebunden werden.
- **Plattformen:** Linux, Windows und macOS

Die Entscheidung steht unter dem Vorbehalt der [Prüfpunkte für den Prototyp](#prüfpunkte-für-den-prototyp).

### Begründung

- **Freier Dateizugriff:** Die App liest und schreibt direkt im Dateisystem. Es gibt keine Ordnerfreigaben, keine Berechtigungen, die verfallen, und keine gesperrten Ordner. Das passt zum Dateibrowser und zu den Sidecar-Dateien.
- **Unabhängig vom Browser:** Die App läuft überall gleich, ohne Einschränkung auf bestimmte Browser.
- **Audio ist machbar:** Es gibt inzwischen ausgereifte Audio-Engines für .NET mit MIT-Lizenz (Wiedergabe, Aufnahme, Mischen, Time-Stretching). Was fehlt, wird in C# oder bei Bedarf in C/C++ ergänzt. Das Metronom erzeugt seine Klicks direkt im Audio-Callback und ist damit sample-genau.
- **C# eignet sich für ein großes Projekt:** starke Typisierung, gute Werkzeuge, klare Struktur. C# ist die bevorzugte Sprache des Hauptentwicklers.
- **Avalonia** ist ausgereift, MIT-lizenziert und läuft auf allen drei Desktop-Betriebssystemen. Seit Version 12.1 unterstützt es Wayland nativ, einschließlich Touch. Gezeichnet wird über Skia, das reicht für Wellenform, Stimmgerät-Nadel und Notizen über den Noten.
- **Keine Laufzeitumgebung nötig:** Die App wird `self-contained` ausgeliefert, .NET muss nicht installiert sein.
- **Alle Tastenkürzel verfügbar:** Kein Browser beansprucht Kürzel für sich.

### Verworfene Alternativen

- **PWA (TypeScript, Svelte, Vite):** Die Web Audio API wäre sehr attraktiv gewesen. Dagegen sprechen die Beschränkung auf Chromium-Browser (Firefox und Safari unterstützen die File System Access API nicht), die nötige Ordnerfreigabe mit Berechtigungen, die der Browser verwaltet, und Tastenkürzel, die dem Browser gehören. Zudem installieren nur wenige Nutzer PWAs auf dem Desktop.
- **Electron:** schwergewichtig (rund 100 MB Installer, hoher Speicherbedarf) und umständlich in der Entwicklung (Haupt- und Renderer-Prozess, IPC).
- **Tauri:** leicht, nutzt aber die Web-Engine des Systems. Unter Linux ist das WebKitGTK; dort hängen Audioformate von GStreamer-Plugins ab, Mikrofonzugriff und AudioWorklet sind unsicher. Dazu kommt eine Rust-Toolchain.
- **Photino (C# mit eingebettetem WebView):** Das Projekt wird kaum noch gepflegt (letztes Release Januar 2025). Unter Linux setzt es ein installiertes WebKitGTK voraus.
- **Tauri mit C#-Kern als eigenem Prozess:** drei Toolchains, zwei Prozesse und dieselbe WebKitGTK-Abhängigkeit
- **.NET MAUI:** keine offizielle Unterstützung für Linux
- **Qt/QML (C++), Flutter (Dart):** höhere Hürde für Mitwirkende bzw. schwache Audio-Unterstützung auf dem Desktop

### Bewusste Einschränkungen

- **Kein Mobil:** Mobile Geräte sind kein Ziel. Avalonia könnte Android und iOS grundsätzlich bedienen, der Dateibrowser setzt aber freien Ordnerzugriff voraus.
- **Installation bzw. Paket pro Plattform:** Anders als eine Webseite muss die App heruntergeladen werden. Updates brauchen einen eingebauten Updater (siehe [Auslieferung](#auslieferung)).
- **Signierung:** Unsignierte Apps lösen unter macOS und Windows Warnungen aus. Die Signierung unter macOS kostet Geld (Apple Developer Program) und entfällt deshalb. Siehe [Signierung](#signierung).

## Anforderungen an die Technologie

### Aus dem Funktionskonzept

- **Plattformen:** Desktop unter Linux, Windows und macOS
- **Einfache Installation:** ein Installer bzw. Paket pro Plattform und eine portable Variante (AppImage, ZIP)
- **Keine weitere Laufzeitumgebung:** .NET wird mitgeliefert.
- **Offline:** Die App läuft komplett offline. Es gibt keine Abhängigkeit von Online-Diensten. Von sich aus nimmt sie keinen Kontakt nach außen auf, auch nicht für Updates.
- **Schneller Start**
- **Anzeigegröße:** Der Inhalt jedes Fensters steht in einem `DisplayScaler` (ein `LayoutTransformControl`), der das Layout mit entsprechend mehr oder weniger Platz rechnet; Text bleibt scharf. Popups (Menüs, Auswahllisten, Tooltips) übernehmen die Größe über `Popup.InheritsTransform`. Unter Windows bei 150 % mit 80, 100 und 120 % geprüft
- **Touch-Bedienung:** über die Pointer-Events von Avalonia, einheitlich für Maus, Touch und Stift

### Aus dem Open-Source-Ansatz

- **Keine Kosten:** Das Projekt nutzt nur kostenlose Werkzeuge und Dienste. Nichts darf laufende Kosten verursachen, es gibt keine Werbung und keine Spenden. Fällt ein kostenloser Dienst weg, muss das Projekt ohne ihn auskommen, notfalls mit Einschränkungen (z. B. unsignierte Pakete).
- Kostenlose Werkzeuge: Beitragen geht ohne kostenpflichtige Lizenzen oder IDEs (.NET SDK, VS Code, Rider für nicht-kommerzielle Nutzung, Visual Studio Community)
- Entwickeln ist unter Linux, Windows und macOS gleichermaßen möglich
- Einfacher Einstieg: klonen, `dotnet run`. Nativer Code wird vorgebaut bereitgestellt (z. B. über die CI), damit Mitwirkende ohne C/C++-Toolchain auskommen.
- Verbreitete Sprache bzw. verbreitetes Framework, damit möglichst viele beitragen können
- Abhängigkeiten müssen lizenzrechtlich mit MIT verträglich sein. GPL-Bibliotheken werden gemieden (z. B. Rubber Band). LGPL-Bibliotheken sind mit MIT verträglich, wenn sie als eigenständige, dynamisch geladene Bibliothek eingebunden werden, die der Nutzer austauschen kann (z. B. FFmpeg). Statisch gelinkt werden sie nie. Ihr Lizenztext wird mitgeliefert, und der Quellcode der verwendeten Version ist verlinkt. FFmpeg wird ohne GPL- und `nonfree`-Bestandteile gebaut bzw. verwendet.

### Aus dem Audioplayer

- Decodieren von MP3, WAV, FLAC, OGG und M4A/AAC
- Time-Stretching (50–150 %) ohne Tonhöhenänderung
- Berechnen und Rendern einer Wellenform, auch bei langen Stücken
- Dateisystemzugriff für den Dateibrowser und die Sidecar-Dateien

### Aus dem Stimmgerät

- Audio-Eingang mit wählbarem Eingabegerät
- Tonhöhenerkennung in Echtzeit und eine flüssig animierte Nadel
- Messen des Pegels für die Lautstärkeanzeige

### Aus den Übungen

- MIDI-Eingang unter Linux, Windows und macOS, mit Anstecken während des Laufs
- Notenschrift für eine Zeile Rhythmus mit Bögen, Punkten und Akzenten
- Tonhöhenerkennung wie beim Stimmgerät, dazu das Erkennen stabiler Einzeltöne
- Logik für Tonleitern, Intervalle und Akkorde mit richtiger Schreibweise (Core, gut testbar)

### Aus künftigen Funktionen

- Notenanzeige: PDFs und Bilder rendern
- Overlay mit Notizen über den Noten: Zeichnen mit Finger, Stift und Maus, mit Druckstärke

## Bibliotheken

Die Lizenzen sind vor dem Einsatz am jeweiligen Paket zu prüfen.

| Baustein | Lösung | Lizenz |
|---|---|---|
| Audio-Engine (Ausgabe, Eingabe, Mischen) | [SoundFlow](https://github.com/LSXPrime/SoundFlow) (Backend: miniaudio) | MIT |
| Decodieren MP3, WAV, FLAC, OGG | über die Audio-Engine (miniaudio) | MIT-0 / Public Domain |
| Decodieren M4A/AAC | FFmpeg, schlank selbst gebaut (nur AAC und ALAC in M4A/MP4), mitgeliefert und dynamisch geladen (Prüfpunkt 4) | LGPL |
| Time-Stretching | [signalsmith-stretch](https://github.com/Signalsmith-Audio/signalsmith-stretch) (C++, nur Header) über einen eigenen C-Wrapper und P/Invoke | MIT |
| Time-Stretching, Rückfallebene | WSOLA aus SoundFlow, einfachere Qualität | MIT |
| Wellenform | eigene Berechnung der Spitzenwerte, Darstellung mit Avalonia/Skia | – |
| Metronom | eigene Klickerzeugung im Audio-Callback, keine Bibliothek | – |
| Tonhöhenerkennung | eigene Umsetzung des McLeod-Verfahrens (MPM) oder von YIN in C# | – |
| Pegelmessung | eigene Berechnung (RMS, Spitzenwert) | – |
| Ton- und Akkordlogik | eigene Komponente; als Grundlage zu prüfen: [DryWetMIDI](https://github.com/melanchall/drywetmidi) (Noten, Akkorde, Skalen) | MIT |
| MIDI-Ein- und -Ausgang | eigenes P/Invoke auf den ALSA-Sequencer (`libasound.so.2`) und WinMM (`winmm.dll`), entschieden mit Prüfpunkt 11; kein nativer Bau. CoreMIDI für macOS bleibt der Community überlassen. RtMidi wurde verglichen und leistet dasselbe, bräuchte aber CMake in der CI; DryWetMIDI unterstützt Geräte nur unter Windows und macOS. | – |
| Klaviertöne der Übungen | 20 Töne aus dem [Salamander Grand Piano](https://freepats.zenvoid.org/Piano/acoustic-grand-piano.html) V3 von Alexander Holm (Yamaha C5, Anschlagstufe 8 von 16, C2 bis A6 in kleinen Terzen), mit `tools/piano.cs` zu mono, 4 s und gleichstufig auf A = 440 Hz gestimmt (gemessen mit dem Stimmgerät der App), als WAV in `JustPractise.Audio` eingebettet (7,1 MB); beim Abspielen um höchstens einen Halbton und auf den Kammerton verschoben. Verglichen mit Upright KW (CC0) und den Iowa-Samples (ohne förmliche Lizenz). | CC BY 3.0 |
| Notenschrift für Übungen | Schrift [Bravura](https://github.com/steinbergmedia/bravura) (SMuFL), Notensatz (Violinschlüssel, Takte, Vorzeichen, Balken) selbst gezeichnet mit Avalonia/Skia | SIL OFL 1.1 |
| Übersetzungen (Platzhalter, Mehrzahl) | [MessageFormat.NET](https://github.com/jeffijoe/messageformat.net), Laden der Sprachdateien selbst umgesetzt | MIT |
| MVVM | [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT |
| Dependency Injection | [Microsoft.Extensions.DependencyInjection](https://github.com/dotnet/runtime) | MIT |
| Notenanzeige | PDFium über [PDFiumCore](https://github.com/Dtronix/PDFiumCore) | BSD-3 / Apache 2.0 |
| Zeichnen | Pointer-Events mit Druckstärke aus Avalonia; Glättung der Striche nach dem Verfahren von perfect-freehand (MIT), nach C# portiert | – |
| Installer und Updates | [Velopack](https://velopack.io/) | MIT |
| Tests | xUnit v3 auf der Microsoft Testing Platform | Apache 2.0 |

## Projektaufbau

```
just-practise/
├── JustPractise.slnx            Solution im neuen Format
├── global.json                  legt die SDK-Version fest
├── Directory.Build.props        gemeinsame Einstellungen aller Projekte
├── Directory.Packages.props     zentrale Paketversionen
├── .editorconfig                Codestil
├── src/
│   ├── JustPractise.Core/       Fachlogik ohne Abhängigkeiten
│   ├── JustPractise.Audio/      Audio-Schicht
│   ├── JustPractise.Storage/    Dateisystem und Persistenz
│   └── JustPractise.App/        Avalonia-Oberfläche
├── native/
│   └── stretch/                 C-Wrapper um signalsmith-stretch (CMake)
├── tests/
│   ├── JustPractise.Core.Tests/
│   ├── JustPractise.Audio.Tests/
│   └── JustPractise.Storage.Tests/
├── prototypes/                  kleine Testprogramme für einzelne Prüfpunkte
└── docs/
```

### Projekte

| Projekt | Inhalt | Darf verwenden |
|---|---|---|
| **Core** | Gruppierung zu Stücken, Modelle für Sidecar-Dateien und Einstellungen, Ton- und Akkordnamen, Logik von Timer und Metronom (z. B. Taktart, Betonung), Tastenbelegung | nichts |
| **Audio** | Schnittstelle zur Audio-Engine und deren Umsetzung, Player (Loop, Tempo, Lautstärke), Klickerzeugung des Metronoms, Tonhöhenerkennung, Pegelmessung, Spitzenwerte der Wellenform, Anbindung des nativen Codes | Core |
| **Storage** | Durchlaufen der Ordner, atomares Lesen und Schreiben der Sidecar-Dateien, Einstellungen und gerätespezifisches Gedächtnis, Caches, Dateiüberwachung | Core |
| **App** | Oberfläche nach MVVM, Übersetzungen, Zusammenstecken der Teile per Dependency Injection | alle |

- **Namensraum:** `JustPractise`
- **Austauschbare Audio-Engine:** Die Engine steckt hinter einer eigenen Schnittstelle. Der Rest der App kennt SoundFlow nicht, die Engine bleibt austauschbar.
- **Signalverarbeitung ohne Engine:** Tonhöhenerkennung, Pegelmessung und Klickerzeugung arbeiten nur auf Puffern. Getestet wird mit erzeugten Signalen (z. B. Sinus mit 440 Hz).
- **App nach Funktionen gegliedert:** `Shell/` (Hauptfenster), `FileBrowser/`, `Player/`, `Timer/`, `Metronome/`, `Tuner/`, `Keys/` (Grundton-Generator), `Exercises/`, statt nach Art (`Views/`, `ViewModels/`). Alles zu einer Komponente liegt zusammen. Bedienelemente, die mehrere Komponenten gleich nutzen (z. B. `StepSlider` für Tempo und Lautstärke), liegen in `Controls/`, alle Symbole und gemeinsamen Stile in `Styles/`.
- **Werkzeuge und Übungen über je eine Schnittstelle:** Ein Werkzeug (`ITool`) bringt selbst mit, was sein großer Knopf tut und wie es anhält; `ToolArea` kümmert sich für alle gleich um Karte, Reihenfolge, Ein- und Ausschalten und aufgeklappte Einstellungen. Eine Übung (`IExercise`) sagt, was nächste Aufgabe, Anhören und Lösung bedeuten. Die Einstellungen von Intervall- und Akkordübung sind ein gemeinsamer Baustein (`TaskOptions`). Tastenkürzel führt `ShortcutRunner` aus.
- **Gemeinsame Einstellungen** in `Directory.Build.props`: Nullable aktiv, Warnungen als Fehler, Analyzer aktiv. Paketversionen stehen zentral in `Directory.Packages.props`.

### Nativer Code

- Der Quellcode liegt unter `native/` und wird mit CMake gebaut.
- Die CI baut die Bibliotheken für alle Plattformen und hängt sie an ein GitHub-Release. Ein Skript lädt sie beim Build herunter, Mitwirkende brauchen keine C/C++-Toolchain. Wird das unhandlich, folgt später ein NuGet-Paket.
- Wer am nativen Code arbeitet, baut ihn lokal selbst. Der lokale Build hat Vorrang vor dem heruntergeladenen.

### Einstieg für Entwickler

- Der Einstieg soll unter Linux, Windows und macOS gleich einfach sein. Die Anleitung steht auf Englisch in `README.md` (Schnellstart) und `CONTRIBUTING.md` (Voraussetzungen pro System, Befehle, nativer Code), damit sie möglichst viele Mitwirkende erreicht. Die Konzeptdokumente bleiben auf Deutsch.
- Skripte für Entwickler liegen unter `tools/` und sind einzelne C#-Dateien, die mit `dotnet run` laufen. Einzige Voraussetzung ist das .NET SDK, das ohnehin nötig ist. Es gibt also ein Skript für alle Systeme statt Bash und PowerShell nebeneinander.
- `tools/setup.cs` prüft Git, CMake und einen C++-Compiler, unter Windows auch MSYS2 für FFmpeg, und nennt für fehlende Werkzeuge den Befehl des jeweiligen Systems (winget, apt, dnf, pacman, zypper, Homebrew bzw. `xcode-select`). Es installiert nie selbst etwas und ruft kein `sudo` auf. Danach baut es fehlende native Bibliotheken und die Solution. Unter Windows richtet es die Build-Umgebung von Visual Studio (vcvarsall) selbst ein, eine normale Eingabeaufforderung genügt. Fehlt nur MSYS2, baut es alles außer `native/aac`. Mit `--strict` (in der CI) bricht es ab, wenn eine native Bibliothek nicht gebaut werden kann.
- Sobald die CI fertige native Bibliotheken veröffentlicht, lädt `tools/setup.cs` sie herunter. Bis dahin baut jeder sie selbst; die App baut und läuft auch ohne sie, nur ohne Tempoänderung (`jpstretch`) und ohne M4A (`jpaac`).
- Die CI baut und testet auf Linux, Windows und macOS, jeweils x64 und arm64 (macOS nur Apple Silicon). Releases gibt es vorerst nur für x64.

## Datenhaltung

### Dateizugriff

- Der Nutzer wählt einen oder mehrere Ordner über den Ordnerdialog von Avalonia (`StorageProvider`). Die App merkt sich die Pfade im gerätespezifischen Gedächtnis.
- Gelesen und geschrieben wird direkt mit `System.IO`. Es gibt keine Berechtigungsabfragen.
- **Nie vom UI-Thread:** Die Klassen in Storage blockieren, weil Dateien in Cloud-Ordnern erst geladen werden müssen (siehe Prüfpunkt 2). Die App ruft sie im Hintergrund auf.
- **Erst lesen, dann schreiben:** Eine Datendatei wird nur geschrieben, wenn sie beim letzten Lesen fehlte oder lesbar war. Eine Datei, die sich nicht lesen lässt (z. B. Cloud-Laufwerk nicht eingebunden), gilt wie eine beschädigte und wird nicht überschrieben.
- Änderungen im Dateisystem erkennt die App über `FileSystemWatcher`, ein rekursiver Watcher je Bibliotheksordner (Prüfpunkt 8). Ein Ereignis markiert nur den betroffenen Ordner; nach kurzer Ruhe (einige hundert ms) liest die App ihn neu ein. Bei einem Ordner-Ereignis liest sie auch den Ordner selbst samt Unterordnern neu.
- Lässt sich ein Ordner nicht überwachen (unter Linux ist z. B. die Grenze von inotify erreicht), überwacht die App nur den geöffneten Ordner und fragt dessen Änderungszeitpunkt ab. Netzlaufwerke werden nicht eigens unterstützt (Prüfpunkt 8).

### Regeln für alle Dateien

Sie gelten für Sidecar-Dateien, Einstellungen und das gerätespezifische Gedächtnis.

- **JSON** über `System.Text.Json`, als UTF-8, eingerückt und damit für Menschen lesbar. Umlaute stehen lesbar in der Datei, nicht als `\u00FC`. Kommentare und Kommas am Ende werden beim Lesen toleriert. Ohne Quellgenerator: Er setzt fehlende `init`-Eigenschaften auf `null` statt auf ihren Standardwert und unterstützt `init` bei unbekannten Feldern nicht.
- **Modelle und Format in Core:** Die Records und die Regeln dieses Abschnitts liegen in `JustPractise.Core` (`AppDataFiles`), Storage liest und schreibt nur die Dateien.
- **Feldnamen** englisch in camelCase, unabhängig von der Sprache der Oberfläche
- **Versionsnummer:** Jede Datei beginnt mit `"format": 1`. Ändert sich das Format, migriert die App ältere Dateien beim Lesen schrittweise auf die aktuelle Version.
- **Nur Abweichungen speichern:** Fehlt ein Feld, gilt der Standardwert. Ändert sich ein Standard in einer neuen Version, wirkt er auch für bestehende Dateien.
- **Einheit im Feldnamen,** wo es eine gibt, z. B. `startMs`, `volumeDb`, `referenceHz`
- **Unbekannte Felder bleiben erhalten:** Liest eine ältere App-Version eine Datei, die eine neuere geschrieben hat, behält sie beim Speichern die Felder, die sie nicht kennt (`[JsonExtensionData]`). Das ist wichtig, wenn Ordner oder Einstellungen über die Cloud auf Rechnern mit verschiedenen Versionen liegen.
- **Datei aus der Zukunft:** Ist `format` höher, als die App kennt, liest sie die Datei, soweit sie kann, überschreibt sie aber nicht.
- **Beschädigte Datei:** Die App nutzt Standardwerte, zeigt einen Hinweis und überschreibt die Datei nicht.
- **Atomares Schreiben:** in eine temporäre Datei im selben Ordner schreiben und sie danach per `File.Move(..., overwrite: true)` bzw. `File.Replace` an die Stelle der alten setzen. Auf demselben Laufwerk ist das ein atomares Umbenennen.

### Sidecar-Dateien

- Pro Stück gibt es eine Sidecar-Datei, benannt nach dem erkannten Titel (z. B. `Autumn Leaves.jps`).
- Eine Erkennungslogik gruppiert Dateien zu Stücken. Sie ist ein reines C#-Modul ohne UI, mit Unit-Tests über viele Beispieldateinamen.

Beispiel:

```json
{
  "format": 1,
  "files": {
    "Autumn Leaves - Demo.mp3": {
      "sections": [{ "startMs": 0 }, { "startMs": 12350 }, { "startMs": 47800 }],
      "selected": 1,
      "loop": true,
      "tempo": 0.8,
      "volumeDb": -3.0
    },
    "Autumn Leaves - Playalong 80.mp3": {
      "volumeDb": 2.5
    }
  },
  "members": [
    "Autumn Leaves - Demo.mp3",
    "Autumn Leaves - Playalong 80.mp3",
    "Autumn Leaves.pdf"
  ]
}
```

- **`files`:** Einstellungen pro Audiodatei, über den Dateinamen ohne Pfad zugeordnet. Alle Dateien eines Stücks liegen im selben Ordner.
- **Übeabschnitte:** `sections` listet die Abschnitte nach ihrem Anfang in ganzen Millisekunden; der erste beginnt immer bei 0, jeder weitere Anfang ist ein Übemarker. Millisekunden sind genau genug für von Hand gesetzte Marker und hängen nicht von der Samplerate ab, beim Abspielen rechnet die App auf Samples um. Ein Abschnitt ist ein Objekt, damit er später einen Namen (`name`) bekommen kann. `selected` ist der gewählte Abschnitt (ab 0) und fehlt, wenn das ganze Stück gewählt ist. `loop` hält fest, ob die Auswahl wiederholt wird.
- **Tempo:** als Faktor, `0.8` entspricht 80 %
- **Lautstärke:** Verstärkung in dB, 0 heißt unverändert
- **Tonart und Tempo des Stücks:** nur nach einer Korrektur von Hand, als `key` (klingend, englisch, Moll mit `m`: `Eb`, `F#m`) und `bpm` (30 bis 400)
- **Transponieren:** `transpose` in Halbtönen (−6 bis 6) und `fineTune` (`true`, wenn die Abweichung vom Kammerton ausgeglichen wird); ohne Verschiebung steht nichts da
- **Instrumente:** Die Felder einer Datei gelten für das Hauptinstrument (`instruments.main` in `settings.json`). Weitere Instrumente stehen darunter in `instruments`, über ihre Kennung, mit denselben Feldern außer `key` und `bpm`, die für alle gelten. So bleiben ältere Sidecar-Dateien unverändert gültig. Nach demselben Muster stehen Metronom und Übungen weiterer Instrumente in `settings.json` (`instruments.metronomes`, `instruments.exercises`) und ihre Musikordner in `device.json` (`instrumentLibraries`).
- **`members`:** nur vorhanden, wenn die Gruppierung von Hand korrigiert wurde. Die Liste hat Vorrang vor der automatischen Erkennung. Eine Datei, die hier steht, ordnet die Erkennung keinem anderen Stück mehr zu.
- **Umbenennen in der App:** über `File.Move`. Die App passt dabei die Einträge in `files` und `members` an.
- **Verwaiste Einträge:** Wird eine Datei außerhalb der App umbenannt oder gelöscht, bleibt ihr Eintrag erhalten. Taucht die Datei wieder auf, sind ihre Einstellungen noch da. Die App löscht verwaiste Einträge nicht.
- **Notizen zu Noten:** Handschriftliche Notizen können groß werden. Ob sie in die `.jps` oder in eine eigene Datei pro Notenblatt kommen, wird bei der Notenanzeige entschieden.

### Einstellungen und gerätespezifisches Gedächtnis

- **Gerätespezifisches Gedächtnis:** liegt als `device.json` im Anwendungsdatenordner des Systems (Linux `~/.config/just-practise`, Windows `%APPDATA%\just-practise`, macOS `~/Library/Application Support/just-practise`). Es bleibt immer lokal und enthält die Musikordner, den Speicherort der Einstellungen, die zuletzt gewählte Stelle der Bibliothek (`lastFolder`), was im Bibliotheksbaum aufgeklappt und gewählt war (`library`: `expandedFolders`, `expandedPieces`, `selectedFile`), Ausgabegerät und Eingabegerät des Stimmgeräts (`outputDevice`, `inputDevice`, ohne Angabe das Standardgerät), das MIDI-Gerät, auf das die Übungen hören (`midiInput`, ohne Angabe alle), die Gesamtlautstärke in dB (`masterVolumeDb`, ohne Angabe 0; −40 ist stumm), welche Werkzeuge im Werkzeugbereich in welcher Reihenfolge stehen (`tools`, ohne Angabe die Grundanordnung), die Zustände der Komponenten, die Anzeigegröße in Prozent (`displayPercent`, ohne Angabe 100), den Entwickler-Modus (`developer.enabled`) und die Lage des Hauptfensters (`window`: Position in Bildschirmpixeln, Größe des Inhalts in geräteunabhängigen Einheiten, maximiert ja/nein). Bildschirme und ihre Anordnung gehören zum Rechner, deshalb steht die Fensterlage hier und nicht in den Einstellungen.
- **Caches** liegen getrennt im Cache-Ordner des Systems (Linux `~/.cache/just-practise`, Windows `%LOCALAPPDATA%\just-practise\cache`, macOS `~/Library/Caches/just-practise`). Sie dürfen jederzeit gelöscht werden. In `analysis.json` steht, welche Tonart, welches Tempo und welche Stimmung die App je Datei erkannt hat, über den absoluten Pfad; ein Eintrag gilt, solange Größe und Änderungszeit der Datei gleich bleiben und das Verfahren dasselbe ist (`method`).
- **Einstellungen:** als `settings.json`, ohne eigenen Speicherort ebenfalls im Anwendungsdatenordner. Mit eigenem Speicherort in einem vom Nutzer gewählten Ordner, z. B. in einem Cloud-Ordner.

Beispiel für `settings.json` (gekürzt):

```json
{
  "format": 1,
  "language": { "ui": "de", "noteNames": "german", "accidentals": "sharp" },
  "timer": {
    "minutes": 25,
    "sound": { "enabled": true, "sound": "bell", "volumeDb": -6 },
    "soundPerInstrument": true,
    "ownSounds": { "main": { "enabled": true, "sound": "alarmClock" } }
  },
  "metronome": {
    "current": { "bpm": 92, "meter": "7/4", "subdivisions": 2, "swing": true, "swingPercent": 62, "trainer": true },
    "sound": "custom",
    "customBeatFile": "/home/anna/Musik/Klänge/rim.wav",
    "volumeDb": -2.0,
    "accentVolumeDb": 3.0,
    "subdivisionVolumeDb": -9.5,
    "presets": [
      { "name": "Etüde 7/8, 92 BPM", "settings": { "bpm": 92, "meter": "7/8" } }
    ]
  },
  "tuner": {
    "referenceHz": 440,
    "instruments": [ { "name": "Tenorsax", "transposeSemitones": -14 } ],
    "selectedInstrument": "Tenorsax"
  },
  "keyOfTheWeek": { "keys": ["C", "G", "D", "F", "Bb"], "flatSixth": false, "current": "G", "deck": ["F", "C"], "drawn": ["D"] },
  "shortcuts": { "metronome.toggle": "N" }
}
```

- **Gliederung:** ein Abschnitt pro Bereich (Sprache, Komponenten, Tastenkürzel). Abschnitte, die ganz auf Standardwerten stehen, und leere Listen werden nicht geschrieben.
- **Werkzeuge der neuen Oberfläche:** Welche eingeblendet und aufgeklappt sind, steht in `device.json` unter `toolStrips` (`shown`, `expanded`), nur wo es von der Grundeinstellung abweicht: in Mitspielen unter dem Namen des Werkzeugs, z. B. `tuner`, in den anderen Modi mit dem Modus davor, z. B. `technique.tuner` und `theory.tuner`. Beim Übetimer steht dort `"shown": false`, wenn er ausgeblendet ist. Der Modus selbst steht unter `layout.sidebar` (`technique`, `exercises` für Theorie, ohne Angabe Mitspielen).
- **Stimmgerät:** `tunerShowsSounding: true` an einem Instrument in `instruments.own` zeigt den klingenden statt des notierten Tons; `tuner.showsSounding` hält wie `transposeSemitones` fest, was gerade gilt.
- **Klang des Übetimers:** `timer.sound` gilt für alle Instrumente (`enabled`, `sound` mit `alarmClock`, `gong`, `bell` oder `custom`, `file`, `volumeDb` von −30 bis +6). Steht `soundPerInstrument` auf `true`, gelten stattdessen die Einträge in `ownSounds`, über die Kennung des Instruments (`main` für das Hauptinstrument); fehlt einer, gilt `sound`. Beides bleibt beim Umschalten stehen. Wecker, Gong und Glocke berechnet die App selbst (`AlarmSound`), sie haben alle dieselbe Spitze.
- **Betonte Schläge:** Die Eins ist ohne Angabe betont, `accentFirst: false` schaltet das ab. `accents` nennt die weiteren betonten Schläge, z. B. `[3]`; fehlt es, gibt es keine.
- **Zufällig stumme Schläge:** `skip: true` in `current` schaltet es ein, `skipPercent` nennt die Wahrscheinlichkeit pro Schlag von 5 bis 90 (ohne Angabe 20). Ausgelost wird in `BeatClock` auf dem Audio-Thread.
- **Lautstärke und Klang des Metronoms:** stehen neben `current`, nicht in einer Einstellung: `volumeDb` (Schläge), `accentVolumeDb` und `subdivisionVolumeDb`, dazu `sound` (Klangset, z. B. `woodblock`; `custom` für eigene Dateien mit `customAccentFile`, `customBeatFile`, `customSubdivisionFile` als absolute Pfade). Eine benannte Einstellung ändert Lautstärke und Klang also nicht. Liegt die Einstellungsdatei in einem Cloud-Ordner, kann ein Pfad auf einem anderen Rechner fehlen; dort klingt dann der Klick, und die App zeigt das an.
- **Grundton-Generator:** steht unter seinem früheren Namen `keyOfTheWeek` (auch in `device.json`; bei den Übungen `week`), damit vorhandene Dateien ohne Umzug weiter gelten. `keys` sind die gewählten Töne (ohne Angabe alle zwölf), `flatSixth` wählt G♭ statt F♯, `current` ist die gezogene Karte (fehlt, solange der Stapel verdeckt ist) und `deck` der restliche Stapel von oben nach unten. `drawn` sind die Karten dieser Runde vor der offenen, die älteste zuerst; damit geht es auch nach einem Neustart zurück. `previous` sind alle Karten der vorherigen Runde; blättert man gerade in ihr, stehen ihre Karten in `current`, `deck` und `drawn` und die der laufenden Runde in `upcoming`. Die Töne stehen als klingende Tonklassen mit englischen Namen und `b`/`#` in der Datei, unabhängig von der Tonbezeichnung der Oberfläche.
- **Tastenkürzel:** Gespeichert werden nur die vom Nutzer geänderten Kürzel. Neue Standardkürzel aus Updates kommen so automatisch an.
- **Instrumente** werden über ihren Namen angesprochen. Der Name muss eindeutig sein.
- **Export und Import** betreffen nur die Einstellungen. Die Exportdatei ist eine Kopie von `settings.json` mit der Endung `.jpsettings`, ein eigenes Format gibt es nicht. Ein Import ersetzt die Einstellungen komplett und läuft durch dieselbe Migration wie das Lesen.
- **Änderungen von außen:** Liegt die Einstellungsdatei in einem Cloud-Ordner, können zwei Rechner gleichzeitig schreiben. Die App schreibt immer die ganze Datei, der letzte Schreibvorgang gewinnt. Ändert sich die Datei von außen, lädt die App sie neu. Sie erkennt das über `FileSystemWatcher` und den Änderungszeitpunkt.

## Auslieferung

- **Lizenzen der Bausteine:** `THIRD-PARTY-NOTICES.txt` im Wurzelordner enthält für jeden mitgelieferten Baustein (NuGet-Pakete samt ihrer nativen Bibliotheken, signalsmith in `native/`, die .NET-Laufzeit) Version, Projektseite, Lizenz und den vollständigen Lizenztext. Die Datei liegt neben der App und wird im Fenster „Über just practise“ angezeigt. Kommt ein Paket dazu oder ändert sich eine Version, wird die Datei angepasst; ein Test prüft, dass jedes Paket aus `Directory.Packages.props` darin steht.

Pakete und Updates laufen über [Velopack](https://velopack.io/). Die App wird `self-contained` gebaut, .NET muss nicht installiert sein.

### Pakete

| Plattform | Installation | Portable Variante |
|---|---|---|
| Windows | `Setup.exe`, installiert pro Benutzer ohne Administratorrechte | eine einzelne exe |
| macOS | `.pkg` mit dem App-Bundle | ZIP mit der `.app` |
| Linux | AppImage, ein Paket für alle Distributionen | Das AppImage ist selbst portabel. |

- **Architekturen:** x64 und arm64 auf allen drei Plattformen. arm64 deckt Apple Silicon, Windows auf ARM und z. B. einen Raspberry Pi ab. Der native Code (Time-Stretching, FFmpeg) wird ebenfalls für beide Architekturen bereitgestellt.
- **Portable Variante:** läuft ohne Installation. Die Daten liegen wie bei der installierten Variante im Anwendungsdatenordner des Systems, nicht neben der App. Unter Windows ist sie eine einzelne exe (.NET Single File, komprimiert, rund 70 MB) statt des ZIPs von Velopack. Die nativen Bibliotheken entpackt .NET beim ersten Start in einen Cache unter `%TEMP%`. Sie ist keine Velopack-Installation und aktualisiert sich nicht selbst; die Einstellungen verlinken stattdessen die Releases.
- **Desktop-Eintrag unter Linux:** Velopack legt für das AppImage keine `.desktop`-Datei an. Ohne sie kann der Desktop das Fenster keiner App zuordnen; KDE merkt sich beim Anpinnen den Pfad im Einhängeordner des AppImage (`/tmp/.mount_…`), der bei jedem Start anders heißt. Die App schreibt deshalb beim Start, wenn `$APPIMAGE` gesetzt ist, `~/.local/share/applications/just-practise.desktop` (mit `Exec` und `TryExec` auf das AppImage und `StartupWMClass=just-practise`, passend zur `WM_CLASS`, die Avalonia aus dem Namen der Programmdatei bildet) und das Icon nach `~/.local/share/icons/hicolor/512x512/apps/`. Der Name des Icons enthält die ersten 8 Zeichen seines SHA-256, damit ein neues Icon nie hinter einem Cache des Desktops verschwindet; alte Icons löscht die App. Geschrieben wird nur bei Änderungen. Wird das AppImage verschoben, passt der nächste Start den Pfad an; wird es gelöscht, blendet `TryExec` den Eintrag aus. Unter Wayland läuft Avalonia 12.1 über XWayland, dort zählt ebenfalls die `WM_CLASS`.
- **Flatpak:** vorerst nicht. Die Sandbox widerspricht dem freien Dateizugriff (nötig wäre `--filesystem=home` oder `host`), und Flatpak übernimmt die Updates selbst. Kann später kommen, falls Bedarf besteht.

### Bauen und Veröffentlichen

- Ein Versions-Tag (z. B. `v0.3.0`) startet den Build in GitHub Actions, auf Runnern für Linux, Windows und macOS.
- `vpk pack` erzeugt pro Plattform und Architektur die Pakete. Die CI hängt sie an das GitHub-Release.
- Die arm64-Builds kosten nichts extra: Für öffentliche Repositories stellt GitHub arm64-Runner kostenlos bereit, und .NET baut für andere Architekturen ohne Mehraufwand.

### Updates

- **Nur auf Knopfdruck:** Die App sucht nie von sich aus nach Updates. Der Nutzer stößt die Prüfung in den Einstellungen an.
- **Quelle:** die GitHub-Releases des Projekts
- **Ablauf:** Gibt es ein Update, zeigt die App die neue Version an. Der Nutzer entscheidet, ob es heruntergeladen wird. Installiert wird beim Neustart der App, nie mitten im Üben.
- **Delta-Updates:** Velopack lädt nur die Änderungen gegenüber der installierten Version.
- **Ohne Netz:** Die App meldet, dass keine Verbindung besteht. Sonst passiert nichts.
- Ein automatisches Prüfen (abschaltbar) kann später dazukommen, falls Nutzer es wünschen.

## Signierung

Signiert wird nur, was kostenlos möglich ist (siehe [Keine Kosten](#aus-dem-open-source-ansatz)).

- **Windows:** Die ersten Versionen erscheinen unsigniert. SmartScreen warnt dann, man startet die App über „Weitere Informationen“ und „Trotzdem ausführen“. Sobald das Projekt die Bedingungen erfüllt, wird die kostenlose Signierung für Open-Source-Projekte bei der [SignPath Foundation](https://signpath.org/) beantragt. Als Herausgeber steht dann „SignPath Foundation“ im Zertifikat.
- **macOS:** nur ad-hoc signiert, wie es Apple Silicon mindestens verlangt. Velopack erledigt das. Gatekeeper blockiert die App beim ersten Start, man gibt sie unter „Systemeinstellungen > Datenschutz & Sicherheit > Dennoch öffnen“ frei. Die Download-Seite erklärt das kurz.
- **Linux:** keine Signatur nötig. Jedes Release enthält SHA-256-Prüfsummen.
- **Keine Notarisierung unter macOS:** Sie setzt das kostenpflichtige Apple Developer Program voraus und entfällt dauerhaft.

### Umsetzung

- Signiert wird nur im Release-Workflow der CI. Schlüssel und Zugangsdaten liegen als Secrets in GitHub.
- Lokale Builds und Builds von Mitwirkenden sind unsigniert und brauchen keinen Zugang zu Schlüsseln.
- **macOS und Mikrofon:** Das App-Bundle bekommt im `Info.plist` einen Text, wofür das Mikrofon genutzt wird (`NSMicrophoneUsageDescription`). Ob macOS die Mikrofonfreigabe einer nur ad-hoc signierten App nach Updates erneut abfragt, ist offen. Mangels Mac prüft das das Projekt nicht selbst, Rückmeldungen aus der Community sind willkommen.

## Übersetzungen

Weder Avalonia noch .NET bringen Übersetzungen im JSON-Format mit. Die App nutzt deshalb eine eigene schlanke Lösung. Platzhalter und Mehrzahl übernimmt [MessageFormat.NET](https://github.com/jeffijoe/messageformat.net) (MIT).

### Sprachdateien

- Eine Datei pro Sprache, benannt nach dem Sprachcode: `en.json`, `de.json`. Sie liegen in `JustPractise.App/Localization/` und sind in die App eingebettet.
- **Englisch ist die Referenz:** Neue Texte kommen immer zuerst in `en.json`. Die anderen Sprachen übersetzen von dort.
- **Gliederung nach Komponenten,** passend zu den Ordnern der App. Die Schlüssel beschreiben die Bedeutung, nicht den englischen Text, z. B. `player.play`.
- **Name der Sprache:** `language.name` enthält den Namen der Sprache in ihr selbst, z. B. „Deutsch“ oder „Français“. So zeigt ihn die Sprachauswahl an.
- **Platzhalter und Mehrzahl** im ICU-MessageFormat. Platzhalter haben Namen, damit Übersetzer die Wortstellung frei wählen können. Die Mehrzahl deckt auch Sprachen mit mehreren Mehrzahlformen ab.

Beispiel:

```json
{
  "language": { "name": "Deutsch" },
  "player": {
    "play": "Abspielen",
    "tempo": "Tempo {percent} %"
  },
  "timer": {
    "remaining": "{minutes, plural, one {noch # Minute} other {noch # Minuten}}"
  }
}
```

### Eigene Sprachdateien ohne Neubau

- Zusätzlich lädt die App Sprachdateien aus dem Ordner `translations` im Anwendungsdatenordner (z. B. `~/.config/just-practise/translations/fr.json`).
- Eine Datei dort hat Vorrang vor der eingebetteten Datei derselben Sprache. So kann man eine neue Sprache oder eine verbesserte Übersetzung sofort in der App ausprobieren, ohne die App zu bauen.
- Fertige Übersetzungen kommen über einen Beitrag ins Repository und werden dann eingebettet.

### Verhalten

- **Rückfall:** Fehlt ein Schlüssel in einer Sprache, zeigt die App den englischen Text, fehlt er auch dort, den Schlüssel selbst. Eine unvollständige Übersetzung ist damit nutzbar.
- **Umschalten ohne Neustart:** XAML bindet Texte über eine Markup-Erweiterung, z. B. `{l:Tr player.play}`, an einen Übersetzungsdienst. Wechselt die Sprache, aktualisieren sich alle Texte.
- **Zahlen- und Datumsformat:** Die Sprache der Oberfläche legt die `CultureInfo` fest, z. B. `92,5` im Deutschen.
- **Ton- und Akkordnamen** stehen nicht in den Sprachdateien. Sie entstehen in der eigenen Komponente in Core (siehe [Weitere Festlegungen](#weitere-festlegungen)).

### Absicherung

- Ein Unit-Test prüft alle eingebetteten Sprachdateien: gültiges JSON, gültige ICU-Syntax, keine Schlüssel, die es in `en.json` nicht gibt, und dieselben Platzhalter wie in `en.json`.
- Später möglich: Ein Source Generator erzeugt aus `en.json` Konstanten für die Schlüssel. Tippfehler in Schlüsseln werden dann zu Compilerfehlern.
- Später möglich: Übersetzen über [Weblate](https://weblate.org/), kostenlos für Open-Source-Projekte. Es versteht JSON mit ICU-Syntax, das Format passt also bereits.

## Weitere Festlegungen

- **Nur eine Instanz** (`Shell/SingleInstance.cs`): Wer die Sperrdatei `instance.lock` exklusiv öffnen kann (unter Linux per `flock`), ist die erste Instanz; das ist auch bei zwei gleichzeitigen Starts eindeutig, und das System gibt die Sperre beim Beenden oder Absturz frei. Die erste Instanz wartet an einem Unix Domain Socket `instance.sock` (unter Windows 10 und neuer ebenso vorhanden). Eine weitere Instanz schickt dort „nach vorn holen“ und endet, gleich nach Velopacks Start-Hooks. Beide Dateien liegen unter Linux in `$XDG_RUNTIME_DIR/just-practise`, sonst im temporären Ordner des Nutzers. Unter Windows erlaubt die neue Instanz vorher mit `AllowSetForegroundWindow`, dass die erste ihr Fenster in den Vordergrund holt. Erreicht eine weitere Instanz die erste 3 s lang nicht (z. B. weil sie gerade endet), startet sie selbst, damit die App nie gar nicht aufgeht.
- **Bildschirmschoner aufhalten** (siehe [Funktionskonzept](funktionen.md#bildschirmschoner)): hinter `IScreenSaverInhibitor`. Windows über `SetThreadExecutionState` (`ES_CONTINUOUS | ES_DISPLAY_REQUIRED | ES_SYSTEM_REQUIRED`, vom UI-Thread). Linux über die D-Bus-Schnittstelle `org.freedesktop.ScreenSaver` (`Inhibit`/`UnInhibit`, KDE, GNOME, Xfce u. a.) mit `Tmds.DBus.Protocol`, das Avalonia ohnehin mitbringt; die Sperre hängt an der Verbindung und endet mit der App. Avalonia selbst bietet das (`TopLevel.RequestPlatformInhibition`) in Version 12.1 nur unter macOS an. macOS bleibt vorerst ohne.
- **Tastenkürzel** wirken global im Fenster, unabhängig vom Fokus, außer in Textfeldern. Die Belegung ist frei änderbar und wird aus den Einstellungen geladen, statt fest im Code zu stehen.
- **Mehrsprachigkeit von Anfang an:** Kein Text steht fest im Code, alle Texte kommen aus Übersetzungsdateien im JSON-Format. Sie sind für Mitwirkende ohne Programmierkenntnisse bearbeitbar. Details unter [Übersetzungen](#übersetzungen).
- **Ton- und Akkordnamen** erzeugt eine eigene, gut testbare Komponente, unabhängig von der Sprache der Oberfläche. Intern rechnet die App nur mit Tonhöhen und Akkordtypen, die Namen entstehen erst bei der Anzeige.
- **Struktur gegen Wildwuchs:** Fachlogik (Gruppierung, Ton- und Akkordnamen, Einstellungsformat) liegt in reinen Bibliotheken ohne UI und wird mit xUnit getestet. Audio ist eine eigene, abgekapselte Schicht. Die Oberfläche folgt MVVM: Views enthalten nur Darstellung und Bedienung.
- **Kleine, abgeschlossene Klassen:** Klassen sind standardmäßig `sealed`. Gemeinsames Verhalten entsteht durch Komposition aus kleinen Klassen, nicht durch Basisklassen. Vererbung ist die begründete Ausnahme. Die Vererbung, die das Framework vorgibt, bleibt flach (Views von `UserControl`, ViewModels von `ObservableObject`).
- **Interfaces nur an echten Grenzen,** z. B. Audio-Engine, Dateisystem, Speichern der Einstellungen. Nicht jede Klasse bekommt ein Interface.
- **Records für Daten,** z. B. Inhalt der Sidecar-Dateien, Einstellungen, Metronom-Einstellungen. Sie sind unveränderlich.
- **Dependency Injection:** Klassen bekommen ihre Abhängigkeiten über den Konstruktor. Der Container wird nur beim Start der App angefasst, dort steht, welche Klasse wofür verwendet wird. Keine Klasse holt sich selbst etwas aus dem Container, `IServiceProvider` wird nie injiziert. ViewModels werden ebenfalls über den Container erzeugt. Reine Fachlogik in Core wird einfach mit `new` erzeugt.
- **Zeit über `TimeProvider`:** Timer und Metronom fragen die Zeit über `TimeProvider` ab, damit Tests die Zeit gezielt vorlaufen lassen können.
- **Regeln für den Audio-Thread:** Im Audio-Callback wird kein Speicher angelegt und nicht gesperrt (keine `lock`s, kein I/O). Puffer werden vorab angelegt. Die Objekte im Audio-Callback werden einmal zusammengesteckt, im laufenden Betrieb erzeugt der Container nichts. Zwischen UI und Audio vermitteln lock-freie Warteschlangen. So stört die Speicherbereinigung von .NET die Wiedergabe möglichst nicht. Reicht das nicht, wandert das Mischen in nativen Code und C# steuert nur noch.
- **Regeln für die Speicherbereinigung** (aus Prüfpunkt 1): Die App nutzt den Workstation-GC mit Hintergrund-GC und legt das in der Projektdatei fest (`ServerGarbageCollection` aus, `ConcurrentGarbageCollection` an). Unter Linux nutzt sie die GC mit Segmenten statt mit Regionen (`System.GC.Name` = `libclrgc.so`, Teil der .NET-Runtime); `tools/pack.cs` bricht ab, wenn die Datei im Paket fehlt. Sie ruft nie `GC.Collect` auf und schaltet die Verdichtung des Large Object Heap nicht ein. Decodiertes Audio liegt in Blöcken im nativen Speicher außerhalb des GC-Heaps (`AudioBlock`). Andere langlebige Daten wie Wellenform-Spitzen oder Caches liegen in wenigen großen Arrays statt in vielen kleinen Objekten, und sehr viele langlebige Objekte werden nicht auf einmal angelegt. Vor dem Start der Wiedergabe rechnen Player und Metronom einige Blöcke ins Leere, damit JIT und erste Berechnungen nicht im Audio-Callback anfallen. Die App zählt verspätete Callbacks und zeigt sie in einer Diagnoseansicht, damit Aussetzer im echten Betrieb auffallen.
- **Nativer Code** hat eine schlanke C-Schnittstelle und wird per P/Invoke angesprochen. Die CI baut ihn für alle Plattformen.

## Prüfpunkte für den Prototyp

Der Prototyp entsteht unter Debian und wird danach unter Windows geprüft. Unter macOS prüft das Projekt mangels Gerät nicht selbst, das bleibt der Community überlassen. Er wird gleich in der endgültigen [Projektstruktur](#projektaufbau) gebaut, vor allem die Audio-Schicht bleibt erhalten. Prüfpunkte außerhalb davon (z. B. AAC, Touch) werden als kleine Testprogramme unter `prototypes/` geprüft.

1. **Aussetzer durch Speicherbereinigung:** Laufen Wiedergabe, Time-Stretching und Metronom gleichzeitig ohne Aussetzer, auch wenn die UI unter Last steht und Speicher anlegt? Welche Puffergrößen sind nötig, unter PipeWire/PulseAudio und Windows?

   **Ergebnis (Debian und Windows 11, November 2026): Der Audio-Callback bleibt vorerst in C#, mit festen Regeln (siehe [Weitere Festlegungen](#weitere-festlegungen)).** Geprüft mit `prototypes/GcCheck`: Ein Avalonia-Fenster zeichnet und legt Speicher an, während eine Datei mit signalsmith-stretch bei 50 % und das Metronom laufen. `--matrix` fährt automatisch sechs Lastphasen mit verschiedenen Puffergrößen und GC-Einstellungen. Gemessen wurden verspätete Callbacks, Blöcke über Budget, GC-Pausen und unter Linux die xruns von PipeWire. Gehörte Aussetzer wurden per Leertaste markiert.
   - **Normalbetrieb ohne Aussetzer:** Mit Workstation-GC und Hintergrund-GC lief die Wiedergabe auf beiden Systemen ohne hörbare Aussetzer, auch bei 300 MB/s neu angelegtem Speicher und 8 Mio. dauerhaft lebenden Objekten. Die kleinen GCs hielten höchstens 3–10 ms (Debian) bzw. 1,5–3 ms (Windows) an. Die vollen GCs liefen von selbst immer im Hintergrund.
   - **Blockierende volle GCs sind hörbar:** Der Audio-Callback läuft in verwaltetem Code, ein blockierender voller GC hält ihn an. Gemessen bei erzwungenem GC: 35–54 ms ohne zusätzliche Objekte (Heap 125 MB), 103–115 ms mit 1 Mio. Objekten, 540–810 ms mit 8 Mio. Objekten. Unter Debian war jeder davon hörbar, unter Windows bei kleinem Speicher nur ein Teil. Dasselbe passiert, wenn sehr viele langlebige Objekte auf einmal entstehen. Größere Puffer helfen dagegen nicht.
   - **Ausgeschieden:** Server-GC (kleine GCs bis 187 ms) und GC ohne Hintergrund-GC (260–330 ms Pause auch ohne erzwungenen GC). `GCLatencyMode.SustainedLowLatency` brachte keinen Vorteil.
   - **Puffergröße:** 10 ms reichen, 20 ms ebenso. 5 ms sind unter Debian zu knapp (einzelne verspätete Callbacks schon in Ruhe). Unter Windows kommen die Callbacks bei 5 ms paarweise, weil Windows intern in 10-ms-Schritten arbeitet.
   - **Puffer in der App (beim ersten Release-Kandidaten):** Mit 10 ms meldete die App unter Debian beim Start und beim Laden einer Datei oft einen verspäteten Callback, auch ohne Wiedergabe. Der Audio-Code allein (gleiche `AudioSession` ohne Gerät) blieb beim Laden ohne verspäteten Callback, mit GC-Pausen bis 1 ms. Mitschnitte der App mit EventPipe zeigten blockierende kleine GCs der Oberfläche: Gen0 rund 12 ms, Gen1 12 bis 22 ms. Beim Laden legt der Blockpool neue große Arrays an, das startet einen Hintergrund-GC; eine Gen1-GC währenddessen hielt 27,5 ms an und ergab eine Lücke von 47 ms. Die Zeit fällt in der GC selbst an, das Anhalten der Threads dauert unter 0,2 ms. **Entscheidung:** Die App öffnet das Gerät mit 20 ms pro Periode; Starten, Springen und Tempowechsel reagieren damit rund 10 ms später, was beim Üben nicht auffällt. Das halbiert das Problem, löst es aber nicht. Danach: (1) Die lange Lücke direkt nach dem Start (bis 100 ms nach dem ersten Callback, mit und ohne GC) kommt vom Anlaufen des Geräts unter PipeWire, bevor etwas spielen kann; der Zähler lässt die erste halbe Sekunde nach dem Öffnen aus. (2) Eine größere Gen0 (`GCgen0size` 64 MB) verhinderte die GC beim Start, lässt sich aber nur als Umgebungsvariable setzen, nicht in `runtimeconfig.json`; für eine installierte App ist das keine Lösung. (3) **Entscheidung:** Die Blöcke für decodiertes Audio liegen im nativen Speicher statt in `float[]` (`AudioBlock`, ein `SafeHandle`). Laden legt damit nichts mehr im Large Object Heap an und löst keinen Hintergrund-GC aus, und der GC-Heap bleibt klein. Danach lief beim Laden kein Hintergrund-GC mehr, aber eine Gen1-GC allein hielt weiter 27,8 ms an (Lücke 44 ms). (4) Die GC mit Regionen, Standard seit .NET 7, ist auf diesem Rechner (i7-1265U, Energieprofil ausgeglichen) für kleine Heaps langsam: Gen0 rund 12 ms bei 3,7 MB überlebenden Objekten. Die GC mit Segmenten (`libclrgc.so`) brauchte für dieselbe Gen0 4,7–6,1 ms und beim Klicken im Dateibrowser für Gen1 10,5 ms, Gen0 3–9,6 ms; die größte Lücke lag bei 24 ms, ohne verspäteten Callback. **Entscheidung:** Unter Linux nutzt die App die GC mit Segmenten. Unter Windows waren die kleinen GCs in Prüfpunkt 1 ohnehin kurz (1,5–3 ms), dort bleibt die Standard-GC. Microsoft liefert die Segment-GC als Ersatz mit, sie kann in einer späteren .NET-Version wegfallen; dann wird das neu bewertet. Hörtest unter Debian (November 2026): Stück und Metronom liefen, dabei wurde im Dateibrowser geklickt und geladen; keine Aussetzer zu hören. Sind danach noch Aussetzer hörbar, gilt die Entscheidung unten (Audio-Callback in nativen Code).
   - **Vorrechnen vor dem Start:** senkt den längsten Block in der ersten Sekunde von 3 auf 0,7–1,3 ms. Die Spitzen von 5–10 ms aus Prüfpunkt 3 traten damit nicht mehr auf.
   - **Bluetooth:** Unter Debian erzeugte die Ausgabe über Bluetooth zusätzliche Aussetzer, die nicht vom Callback kamen. Gemessen wurde deshalb über die eingebauten Lautsprecher.
   - **Entscheidung:** Ein blockierender voller GC kommt im Normalbetrieb nicht vor, ist aber nicht ausgeschlossen (Speichermangel, starke Zersplitterung, `GC.Collect` in einer Bibliothek). Die App hält sich an die Regeln für die Speicherbereinigung und zählt verspätete Callbacks. Treten im echten Betrieb Aussetzer auf, wandert der ganze Audio-Callback (Stretching, Mischen, Klick, Loop) in nativen Code und C# steuert nur noch über eine lock-freie Warteschlange. Dafür liegt die Audio-Schicht hinter einer eigenen Schnittstelle, ein Wechsel betrifft nur sie. Ein nativer Ringpuffer mit 100–200 ms Vorlauf wurde verworfen, weil Tempowechsel, Springen und Metronom-Start dann verzögert reagieren.
2. **Audio-Engine:** SoundFlow oder OwnAudioSharp? Kriterien: Pflegezustand, API, Latenz, Ein- und Ausgabegeräte wählbar

   **Ergebnis (Debian, November 2026): SoundFlow 1.4.2.** Geprüft mit `prototypes/SoundFlowCheck`. OwnAudioSharp wurde nicht im Detail geprüft: Es zieht Avalonia in einer anderen Version, OnnxRuntime sowie VST- und MIDI-Unterstützung mit und bringt eine 16 MB große Bibliothek mit Rust-Backend. Es bleibt Ersatz, falls SoundFlow scheitert.
   - **API:** klar. Eine eigene Klangerzeugung (Metronom-Klick) ist eine einzige Klasse, die sample-genau im Audio-Callback läuft. Streaming, Springen, Loop-Punkte und WSOLA-Time-Stretching sind eingebaut. Eine 7-minütige MP3 ist in rund 50 ms geöffnet, weil gestreamt wird. Die Umrechnung von 44,1 auf 48 kHz stimmt.
   - **Latenz:** Rundlauf (Klick ausgeben, über Lautsprecher und Mikrofon wieder einlesen) im Median 20 ms bei 10 ms Puffer unter PipeWire. Bei 5, 10 und 20 ms Puffer kommen die Callbacks gleichmäßig, ohne Aussetzer und ohne hörbare Knackser, auch mit Wiedergabe, Metronom bis 400 bpm und Mikrofon gleichzeitig.
   - **Geräte:** Ein- und Ausgabegeräte lassen sich auflisten und wählen. Ein Wechsel des Ausgabegeräts oder der Puffergröße während der Wiedergabe funktioniert, ohne den Ablauf neu aufzubauen.
   - **Pflegezustand, Schwachpunkt:** Der Maintainer pausiert von Januar 2026 bis Februar 2027. Die Aufzählung `MiniAudioBackend` ist gegenüber miniaudio um eins verschoben (gemeldet wird „Oss“, aktiv ist PulseAudio). Mit der Standardwahl des Backends ist das harmlos. Das Risiko ist tragbar, weil SoundFlow unter MIT steht und sich notfalls forken lässt, die Geräteansteuerung im gut gepflegten miniaudio steckt und die Engine hinter einer eigenen Schnittstelle liegt.
   - **Windows 11 (November 2026, Laptop mit Realtek-Lautsprechern und Mikrofon-Array):** WASAPI läuft (gemeldet wird wegen der verschobenen Aufzählung „Null“). Klonen, `dotnet build` und `dotnet test` funktionieren ohne Anpassungen. Bei 10 und 20 ms Puffer kommen die Callbacks gleichmäßig, mit Wiedergabe, Metronom bis 400 bpm und Mikrofon gleichzeitig, ohne Aussetzer oder Knackser. Bei 5 ms kommen die Callbacks paarweise, weil Windows intern in 10-ms-Schritten arbeitet; hörbar ist das nicht. Folgt die Ausgabe dem Standardgerät, wechselt sie beim Verbinden eines Bluetooth-Lautsprechers automatisch mit, mit einer Lücke von rund 360 ms. Der Rundlauf liegt bei rund 100 ms (10 ms Puffer) bzw. 112 ms (20 ms Puffer), also mit etwa 90 ms festem Anteil, vermutlich durch die Signalverarbeitung des eingebauten Mikrofon-Arrays. Über Bluetooth sind es über 300 ms.
   - **Umrechnung der Rate unter Windows (beim Bau des Players):** Öffnet die App das Gerät mit der Rate der Datei (meist 44,1 kHz), rechnet miniaudio auf die 48 kHz des WASAPI-Mischers um. Die Blöcke bleiben gleich groß (441 Frames), kommen aber unregelmäßig: im Mittel alle 10 ms, dazwischen Abstände bis 22 ms, die durch kurz aufeinanderfolgende Callbacks ausgeglichen werden. Hörbar ist das nicht, aber ein Zähler, der jeden Abstand einzeln mit dem 1,8-Fachen der Periode vergleicht, meldet rund 20 verspätete Callbacks pro Sekunde, auch in der Pause. Der Zähler misst deshalb den Vorlauf gegenüber dem eigenen Zeitplan: Bis zu zwei Perioden Vorsprung fangen einen folgenden langen Abstand auf, verspätet ist ein Callback erst bei mehr als 0,8 Perioden Rückstand. Bei gleichmäßigen Callbacks ist das dieselbe Grenze wie bisher. Auch so blieb etwa alle 30 s ein Callback mit genau einer Periode Rückstand, unhörbar.

     **Entscheidung:** Die App öffnet das Gerät mit der Rate des Mischers (`SoundFlowOutput.MixSampleRate`: das Format des Standardgeräts im geteilten Modus, sonst 48 kHz) und lässt es offen, wenn Dateien mit anderer Rate geladen werden. signalsmith-stretch rechnet die Rate mit um: Er liest pro Ausgabe-Frame Tempo × Dateirate / Geräterate Frames und gleicht die Tonhöhe mit dem Transpositionsfaktor Dateirate / Geräterate aus (`jp_stretch_create` mit Ein- und Ausgaberate, Schnittstelle Version 3). Damit rechnet weder miniaudio (nur linear) noch das System um, die Callbacks kommen gleichmäßig, und der Wechsel zwischen Dateien verschiedener Rate braucht kein Neuöffnen mehr. Die Rechenlast steigt bei 44,1 kHz Datei auf 48 kHz von Ø 0,19 auf 0,27 ms pro 10-ms-Block (gut 35-mal schneller als Echtzeit, kein Block über 1 ms; Debian). Unter Windows (48-kHz-Mischer, 44,1-kHz-Datei, ganzes Stück von 2:23) kamen die Blöcke danach gleichmäßig mit 480 Frames. Es blieb ein einziger verspäteter Callback (20 ms Abstand, eine ausgelassene Periode), nicht hörbar; das gilt als normaler Zeitversatz von Windows. Unter Debian klingt die Umrechnung durch signalsmith so gut wie vorher die durch PipeWire.
   - **Rundlauf unter Windows gegengeprüft:** Mit dem eingebauten Mikrofon-Array ohne Audioverbesserungen erkennt die Messung den Klick gar nicht mehr, mit Verbesserungen liegt sie wie zuvor knapp über 100 ms. Mit einem externen Mikrofon über ein USB-Mischpult (Eingabegerät „Line (2- ProFX)“) ergibt sich im Median 91,7 ms (91,5 bis 93,9 ms), sehr gleichmäßig. Der feste Anteil von rund 80–90 ms kommt also nicht von der Signalverarbeitung des Mikrofon-Arrays, sondern liegt im Ausgabeweg oder im geteilten Modus von WASAPI. Für die App spielt das keine Rolle: Metronom und Player brauchen keinen kurzen Rundlauf, und das Stimmgerät verträgt die Verzögerung (Prüfpunkt 5).
   - **Hinweis:** Eine MP3 aus einem OneDrive-Ordner, die nur online lag, brauchte 5,4 s zum Öffnen. Das Öffnen darf die Oberfläche daher nie blockieren, und der Audio-Thread darf nie direkt auf eine Datei warten, die erst geladen wird (siehe Prüfpunkte 7 und 8).

3. **Time-Stretching:** Qualität und CPU-Last von signalsmith-stretch über P/Invoke im Vergleich zu WSOLA bei 50 % und 150 %. Lässt sich die native Bibliothek in der CI für alle Plattformen bauen?

   **Ergebnis (Debian und Windows 11, November 2026): signalsmith-stretch 1.4.0.** Geprüft mit `prototypes/StretchCheck`, einmal als Messung über 30 s eines Stücks (`render`, Blöcke wie bei 10 ms Puffer), einmal als Wiedergabe im echten Audio-Callback (`play`). Verglichen wurden signalsmith in der Standard-Einstellung, mit `split` und mit `cheaper` gegen das in SoundFlow eingebaute WSOLA (`Balanced` und `HighQuality`).
   - **Einbindung:** `native/stretch` ist ein kleiner C-Wrapper (`jp_stretch.h`) um signalsmith-stretch, gebaut mit CMake. signalsmith-stretch und signalsmith-linear 0.6.4 (beide MIT) holt CMake per `FetchContent`, festgelegt auf einen Commit. Die Bibliothek landet in `native/bin/<rid>/`. Unter Windows ist die C++-Laufzeit statisch eingebunden, unter Linux libstdc++ und libgcc, es braucht also kein VC-Redistributable und keine passende libstdc++.
   - **Klang:** signalsmith klingt bei 50 % und 150 % gut. `cheaper` ist kaum davon zu unterscheiden.
   - **CPU-Last:** signalsmith rechnet 40- bis 60-mal schneller als Echtzeit (Ø 0,2 ms pro 10-ms-Block), `cheaper` 60- bis 90-mal. WSOLA ist drei- bis sechsmal teurer, `HighQuality` braucht einzelne Blöcke von 11 bis 22 ms und reißt damit das Budget bei 10 ms Puffer auf beiden Systemen.
   - **Echtzeit:** In der Wiedergabe war unter Windows bei 10 und 20 ms Puffer kein Block über Budget, ohne hörbare Aussetzer. Unter Debian lag der längste Block unter 1,5 ms, unter Windows bei 5 bis 10 ms. Der Höchstwert fiel in die ersten Callbacks nach dem Start, vermutlich weil .NET den Code dort noch auf dem Audio-Thread übersetzt. Abhilfe (Vorrechnen vor dem Start, ReadyToRun) wird mit Prüfpunkt 1 und 9 geklärt.
   - **Latenz:** signalsmith verzögert um 120 ms (`split` 150 ms, `cheaper` 140 ms), WSOLA um 46 bis 93 ms. Wie sich das beim Starten, Springen und Loopen auswirkt, klärt der Einbau in den Player.

     **Gelöst beim Bau des Players:** Starten und Springen nutzen `outputSeek` von signalsmith (C-Schnittstelle Version 2). Die Ausgabe beginnt damit genau an der Zielstelle, die Verzögerung entfällt dort. Weil `outputSeek` hart umschaltet, blendet der Player beim Springen 5 ms aus und danach 5 ms ein. `tools/setup.cs` baut die native Bibliothek neu, sobald ihre Quellen neuer sind, etwa nach einem `git pull`.
   - **WSOLA in SoundFlow:** verwirft Ausgabe, die nicht in den Puffer des Callbacks passt. Für den Einsatz wäre ein eigener Zwischenpuffer nötig. Es bleibt nur Ersatz, falls die native Bibliothek auf einer Plattform nicht läuft.
   - **Wahl:** signalsmith in der Standard-Einstellung. `cheaper` ist die Reserve für schwache Rechner, der Klangunterschied ist minimal.
   - **Bau in der CI:** auf Linux, Windows und macOS, jeweils x64 und arm64 (macOS nur Apple Silicon), mit den Tests (siehe Prüfpunkt 10).
4. **AAC:** Decodieren über dynamisch geladenes FFmpeg unter Linux, Windows und macOS, LGPL-konform. Unter Linux die System-Bibliotheken nutzen oder mitliefern? Wie groß wird das Paket?

   **Ergebnis (Debian und Windows 11, November 2026): ein selbst gebautes, schlankes FFmpeg 9.1 wird auf allen Plattformen mitgeliefert, mit `--enable-small` und ohne x86-Assembly.** Geprüft mit `prototypes/AacCheck` (Konsole, ohne Tonausgabe) an fünf Handy-Videos (AAC-LC, 48 kHz, stereo, 45–78 s, 115–190 MB), zu denen dieselbe Aufnahme auch als MP3 vorlag.
   - **Bau:** `native/aac` (anfangs `prototypes/AacCheck/native`) lädt den Release-Tarball (SHA-256 fest im CMake-Skript) und baut nur den Demuxer `mov` (M4A, MP4) und die Decoder `aac` (mit HE-AAC) und `alac` (Apple Lossless, kommt in M4A ebenfalls vor), dazu `avformat`, `avcodec` und `avutil` als eigene Bibliotheken. Programme, Netzwerk, Encoder, Filter und `swresample` fehlen; die Rate rechnet signalsmith ohnehin um. Ein kleiner C-Wrapper `jpaac` (öffnen, Format abfragen, float interleaved lesen) verbirgt die FFmpeg-Strukturen vor C#. Er decodiert schon beim Öffnen den ersten Frame, weil erst der sicher Rate und Kanäle zeigt (bei HE-AAC verdoppelt SBR die Rate gegenüber dem Kopf).
   - **Nicht die System-Bibliotheken:** Jede Distribution hat eine andere Hauptversion mit anderer ABI (Debian 13 avcodec 61, Ubuntu 22.04 avcodec 58), und das AppImage soll ohne Zusatzpakete laufen. Die eigenen Bibliotheken brauchen unter Linux nur libc und libm (höchstens glibc 2.35). `jpaac` findet sie über `$ORIGIN`, unter Windows liegen sie neben dem Programm.
   - **Windows:** configure braucht eine Unix-Shell. Es läuft in der Bash von MSYS2 und kompiliert mit MSVC (`--toolchain=msvc`), aufgerufen aus CMake in der Developer-Eingabeaufforderung von Visual Studio. Die C-Laufzeit ist wie bei `jpstretch` statisch eingebunden. Die Import-Bibliotheken (`.lib`) legt FFmpeg unter Windows nach `bin/`, nicht nach `lib/`.
   - **LGPL:** FFmpeg wird nur als eigene, austauschbare Bibliothek gebaut (`--enable-shared`, ohne `--enable-gpl`), nie statisch. Beim Einbau in die App kommen Lizenztext, Build-Optionen und der Link auf den Quell-Tarball in `THIRD-PARTY-NOTICES.txt`.
   - **Größe:**

     | | Linux | Windows |
     |---|---|---|
     | `--enable-small`, ohne Assembly (gewählt) | 1,41 MiB | 2,02 MiB |
     | ohne `--enable-small`, ohne Assembly | 2,11 MiB | 2,36 MiB |
     | ohne `--enable-small`, mit Assembly (nasm) | 2,28 MiB | – |
     | `--enable-small`, mit Assembly | 1,58 MiB | – |

   - **Geschwindigkeit:** ohne Assembly und mit `--enable-small` rund 600–700-mal schneller als Echtzeit, unter Debian und Windows gleich; das liegt im Bereich der MP3s aus Prüfpunkt 7. Die Datei öffnet in 1–5 ms, die ersten 5 s liegen nach 9–17 ms vor. `--enable-small` ist nicht langsamer. Assembly bringt rund ein Drittel mehr (gut 850-mal), ist für die App aber unerheblich und hätte nasm als weiteres Werkzeug verlangt. Beim allerersten Lesen der großen Videos unter Windows (OneDrive und Virenschutz) sank die Rate auf 72–109-mal; die CPU-Zeit zeigte, dass das Warten aufs Lesen war.
   - **Richtig decodiert:** Unter Debian und Windows kamen auf das Frame genau dieselben Ergebnisse heraus. Die Encoder-Verzögerung schneidet FFmpeg ab (rund 1000 Frames weniger als laut Datei). Die Lautstärke-Hüllkurve (RMS je 10 ms) stimmt mit der MP3 derselben Aufnahme überein (Korrelation 0,94–0,97 bei Trommel-Aufnahmen, gleiche Länge auf wenige Hundertstel, konstanter Versatz von 50 ms). Angehört als WAV klingt es wie das Video.
   - **Werte über 1,0:** AAC liefert Spitzen bis +1 dB (9–16 Samples pro Datei), die Wiedergabe muss damit umgehen.
   - **Fehler:** Eine MP3, eine fehlende und eine abgeschnittene Datei liefern einen Fehlercode, nichts stürzt ab. Pfade mit Umlauten und ♯ funktionieren (UTF-8). FFmpeg schreibt seine Meldungen (z. B. „moov atom not found“) auf die Konsole; in der App kommen sie ins Log.
   - **In der App:** `tools/setup.cs` baut `native/aac` mit (unter Windows mit MSYS2 und der Build-Umgebung von Visual Studio), die CI auf allen fünf Plattformen. `AacDecoder` liest M4A und rohes AAC hinter `IAudioDecoder`, `FormatDecoder` wählt nach der Endung. Rohes AAC (ADTS) nennt Rate und Kanäle erst nach dem Lesen einiger Pakete; `jpaac` liest dafür die Stream-Infos nur, wenn sie im Kopf fehlen, damit M4A schnell bleibt. Ohne Encoder-Angaben kommen dort gut 1000 Frames mehr heraus. FFmpeg steht mit Lizenztext, Quell-Tarball und Build-Optionen in `THIRD-PARTY-NOTICES.txt` und im Dialog „Über just practise“.
5. **Mikrofon:** Wahl des Eingabegeräts, Latenz und stabile Tonhöhenerkennung

   **Ergebnis (Debian, November 2026): McLeod-Verfahren (MPM) in C#, Fenster 4096 Samples bei 48 kHz, 25 Messungen pro Sekunde.** Geprüft mit `prototypes/TunerCheck`: Es liest das Eingabegerät über SoundFlow (mono, 48 kHz, 10 ms Puffer) in einen Ringpuffer (`InputRing`), ein eigener Thread misst alle 40 ms das letzte Fenster (`PitchDetector`). `--selftest` prüft ohne Gerät mit erzeugten Tönen.
   - **Verfahren:** normierte Autokorrelation (NSDF) über eine eigene Radix-2-FFT, dann der erste Gipfel, der mindestens 93 % des höchsten erreicht (gegen Oktavfehler), parabolisch interpoliert. Unterhalb von −60 dBFS gilt das Signal als Stille, unter einer Klarheit von 0,85 als kein Ton. Erkannt werden 25 bis 4500 Hz; das Fenster von 85 ms fasst auch beim E1 (41 Hz) gut drei Perioden.
   - **Erzeugte Töne:** von E1 bis C7 auf weniger als 0,15 Cent genau, auch mit Obertönen, die stärker sind als der Grundton, und mit leichtem Rauschen; reines Rauschen ergibt keinen Ton.
   - **Rechenzeit:** 2,4–6 ms pro Messung (Debug-Build), also höchstens 15 % eines Kerns bei 25 Messungen pro Sekunde; beim Messen wird nichts angelegt, in 90 s lief keine Speicherbereinigung.
   - **Altsaxophon über das eingebaute Laptop-Mikrofon:** 1946 Messungen in 90 s, Töne von F3 bis Fis5 (klingend) richtig erkannt, kein einziger Oktavsprung und kein Ausreißer auf einen anderen Ton. Bei gehaltenem Ton streuen die Messungen um 0,7–2 Cent; größere Streuung (5–12 Cent) gab es nur beim Ansetzen und beim bewusst verstimmten Spielen. Gehaltene Töne wurden fast immer zu 100 % erkannt.
   - **Pegel:** Das Laptop-Mikrofon regelt kräftig nach (Raum ohne Ton etwa −42 dBFS, gespielt bis knapp 0 dBFS). Für das Stimmgerät spielt das keine Rolle; für die spätere Lautstärkeanzeige zählen deshalb nur relative Pegel, wie im Konzept vorgesehen.
   - **Reaktionszeit:** Fenster (85 ms), Messabstand (bis 40 ms) und Puffer (20 ms) ergeben etwa 0,1 bis 0,15 s bis zur Anzeige. Für die Nadel in der App kommt eine leichte Glättung dazu, damit sie ruhig steht, aber Tonwechseln sofort folgt.
   - **Windows 11 (November 2026),** mit dem Stimmgerät der App und dem Altsaxophon über das eingebaute Mikrofon-Array: Die Tonerkennung arbeitet ohne Mängel, mit und ohne die Audioverbesserungen von Windows. Mit Audioverbesserungen regelt Windows den Pegel nach (automatische Verstärkung), die Pegelanzeige steht dann fast immer in der Mitte. Ohne sie (*Einstellungen → System → Sound → Eingabegerät → Audioverbesserungen: Aus*) zeigt sie den echten Pegel. SoundFlow kann das Mikrofon nicht im Raw-Modus von WASAPI öffnen, der die Verbesserungen umgehen würde. Ob die App bei der späteren Lautstärkeanzeige auf das Abschalten hinweist, wird dort entschieden.
   - **Externes Mikrofon (Windows 11, November 2026):** Ein Bühnenmikrofon über ein USB-Mischpult (Eingabegerät „Line (2- ProFX)“, als Standard gewählt) funktioniert in der App hervorragend: Pegelanzeige und Stimmgerät arbeiten ohne Mängel.
6. **Touch und Stift:** Avalonia unter Wayland und X11 sowie unter Windows, einschließlich Druckstärke

   **Ergebnis (Debian 13 und Windows 11, November 2026): Touch und Stift funktionieren mit Avalonia 12 ohne Zusatzarbeit, Druck, Neigung, Radierer und Stifttaste kommen unter Windows an.** Geprüft mit `prototypes/TouchCheck`: eine Zeichenfläche (eine Linie je Finger oder Stift, Strichstärke nach Druck) und Bedienelemente wie in der App. Unter Debian ein Touchscreen ohne Stift in einer Wayland-Sitzung und einer X11-Sitzung von KDE Plasma; Avalonia hat keinen eigenen Wayland-Weg und läuft unter Wayland über XWayland. Unter Windows ein Touchscreen mit Stift, Bildschirm auf 125–150 % skaliert.
   - **Finger:** Ein und zwei Finger gleichzeitig zeichnen sauber, bis 175 (Debian) bzw. 267 (Windows) Punkte pro Sekunde. Ab drei Fingern greifen KDE und Windows mit eigenen Gesten ein, das Programm bekommt dann nur noch zwei; die App braucht höchstens zwei (Pinch).
   - **Bedienelemente:** Knöpfe mit 48 und 24 px, Schieberegler, Schalter, Wischen in einer Liste mit Nachlauf, Pinch mit zwei Fingern, Tippen und langes Drücken (öffnet das Kontextmenü) funktionieren auf beiden Systemen.
   - **Stift (Windows):** Druck von 0 bis 0,9 in rund 640 Stufen, Neigung, Radierer-Ende und Stifttaste werden erkannt, bis 262 Punkte pro Sekunde. Der Touchscreen unter Debian meldet keinen Druck (immer 0,5).
   - **Zeichnen muss inkrementell sein:** Solange die Testfläche bei jeder Bewegung alle Striche neu malte, hing der Stift beim schnellen Schreiben unter Windows deutlich hinterher. Seit neue Striche nur noch in ein Bild dazukommen, reagiert er gut. Das Bild muss dieselbe Einheit haben wie die Zeigerkoordinaten (logische Punkte); in Bildschirmpixeln lagen die Striche bei Skalierung um den Faktor neben dem Stift. Das gilt später für Anmerkungen in Noten.
   - **X11:** In der X11-Sitzung verhält sich Touch wie unter Wayland, ohne Probleme. Einziger Unterschied: Der Mauszeiger springt bei jeder Berührung mit an die Stelle des Fingers. Das macht der X-Server selbst (er bewegt den Zeiger für Touch mit), die App muss nichts tun.
   - **Nicht geprüft:** ein Stift unter Linux. Das einzige Gerät mit Stift läuft unter Windows; das bleibt der Community überlassen.
7. **Speicher bei langen Stücken:** ganz decodieren (10 Minuten Stereo ≈ 200 MB) oder in Teilen streamen?

   **Ergebnis (Debian und Windows 11, November 2026): ganz decodieren, als float, in Blöcken fester Größe (4 MB) aus einem Pool.** Geprüft mit `prototypes/DecodeCheck` (Konsole, ohne Tonausgabe) an den drei größten MP3s der Testsammlung (6,6–7,9 min). Ausgelegt ist die App auf Stücke bis 15 Minuten; das sind bei 48 kHz Stereo rund 350 MB als float.
   - **Decodieren ist schnell:** 560- bis 900-mal schneller als Echtzeit, eine 8-minütige MP3 ist in 0,5–0,8 s ganz decodiert. Die ersten 5 s liegen nach 20–40 ms vor, die Wiedergabe kann also starten, während der Rest im Hintergrund decodiert wird. Die Wellenform-Spitzen (je 256 Frames) aus dem decodierten Puffer brauchen rund 200 ms. Die Ergebnisse unter Debian und Windows unterscheiden sich kaum.
   - **Streamen springt nicht sample-genau:** Nach einem Sprung lag der Decoder je nach Datei und Ziel 0, −64 oder +47 Frames neben dem Ziel und meldete trotzdem die Zielposition, auf beiden Systemen gleich. Für Loops und Sprünge beim Üben ist ganz decodieren daher auch fachlich die bessere Wahl. Ein Sprung dauerte 0,3–6,7 ms.
   - **float statt short:** short halbiert den Speicher, decodiert aber nicht schneller und braucht beim Abspielen eine Umrechnung. Bei 15 Minuten als Obergrenze ist float tragbar.
   - **Blöcke aus einem Pool:** Ein neues großes Array pro Datei ließ beim schnellen Wechsel den Heap auf 2,1–2,8 GB wachsen und löste unter Windows einen blockierenden vollen GC von 72 ms aus. Mit dem Pool legt die nächste Datei nichts Neues an (2 MB statt 284 MB), der Inhalt ist identisch mit dem Array. Ein Block enthält nur ganze Frames, so liegt ein Frame nie über einer Blockgrenze.
   - **Großer Puffer und GC:** Ein Puffer von 350 MB verlängert die GC-Pausen unter Debian nicht (kleine GCs höchstens 3,3 ms). Unter Windows waren die kleinen GCs in diesem Lauf allgemein länger (bis 16 ms mit einem float-Array, 2,8 ms mit dem Pool), und im Szenario mit dem Pool hielt einmal ein Hintergrund-GC 48 ms an. Das wäre hörbar. Es kam nur einmal vor, unter Debian lag derselbe Fall bei höchstens 0,7 ms, ein Zusammenhang mit dem Pool ist daher unwahrscheinlich. Die Last (100 MB/s, 500 000 lebende Objekte, dazu Reste der vorherigen Szenarien) ist härter als eine echte Oberfläche.
   - **Tags nicht lesen:** SoundFlow erkennt Dateien mit ID3v2.2-Tags (gut die Hälfte der Testsammlung) nicht als MP3 und decodiert sie dann fünfmal langsamer, linear auf 48 kHz umgerechnet. Mit `ReadOptions.ReadTags = false` stimmt es. Ohne Tags schätzt SoundFlow die Länge dieser Dateien vorab doppelt so lang. Die App verlässt sich daher nicht auf die Schätzung, sondern nimmt die Länge nach dem Decodieren.
   - **Offen:** Der Pool gibt Speicher nie zurück (inzwischen: Er behält nach einem Dateiwechsel so viele Blöcke, wie die aktuelle Datei braucht, und die Blöcke liegen im nativen Speicher, siehe Prüfpunkt 1); wann er schrumpft, klärt der Bau des Players. Der Hintergrund-GC von 48 ms unter Windows wird im Player mit dem Zähler für verspätete Callbacks beobachtet.
8. **Dateiüberwachung:** `FileSystemWatcher` bei großen Musikordnern und in Cloud-Ordnern

   **Ergebnis (Debian und Windows 11, November 2026): ein rekursiver `FileSystemWatcher` je Bibliotheksordner. Er meldet nur, welcher Ordner sich geändert hat; die App liest den Ordner nach kurzer Ruhe neu ein.** Geprüft mit `prototypes/WatchCheck` (Konsole): `scan` überwacht einen großen Ordner und misst einen Abfragelauf, `stress` erzeugt Änderungen in Bursts und prüft, was ankommt, `listen` gibt Ereignisse aus, um Cloud-Änderungen von Hand zu prüfen. Großer Ordner war der OneDrive-Ordner mit 8740 Ordnern und 78 400 Dateien; unter Debian synchronisiert ihn der Client `onedrive` (abraunegg) auf ext4, unter Windows der OneDrive-Client mit Dateien bei Bedarf.
   - **Großer Ordner:**

     | | Debian | Windows |
     |---|---|---|
     | Watcher rekursiv starten | 128 ms | 7 ms |
     | Speicher je Watcher | etwa 4 MiB | kaum messbar |
     | Abfragelauf über alle Einträge | 0,3 s | 6 s, danach 2,1 s |
     | Abfragelauf nur Änderungszeit der Ordner | 0,1 s | 2 s |

   - **inotify unter Linux:** ein Watch je Ordner (8741), erlaubt waren 249 859. Seit Linux 5.11 hängt die Grenze vom Arbeitsspeicher ab, ältere Kernel (z. B. Debian 11) erlauben nur 8192. Knapper ist die Zahl der Instanzen: Jeder `FileSystemWatcher` belegt eine eigene, erlaubt sind 128 je Benutzer, und andere Programme belegten schon 42. Deshalb ein Watcher je Bibliotheksordner, nie einer je geöffnetem Ordner. Die Regel „bei großen Sammlungen nur geöffnete Ordner überwachen“ ist damit nur noch der Ersatz, wenn der Watcher nicht startet. Das Erreichen der Grenze wurde nicht nachgestellt, weil es auch andere Programme auf dem Rechner gestört hätte.
   - **Abfragen ist teuer:** Unter Windows dauert ein Lauf über die ganze Sammlung Sekunden. Abgefragt wird deshalb nur als Ersatz und nur der geöffnete Ordner.
   - **Stresstest:** Anlegen, Umbenennen, Ändern und Löschen von bis zu 10 000 Dateien kamen auf beiden Systemen vollständig an, ohne Pufferüberlauf (unter Windows mit dem Standardpuffer von 8 KB). Auch nach dem Umbenennen oder Hineinschieben eines Ordners stimmen die Pfade späterer Ereignisse darin.
   - **Neue Ordner unter Linux:** Was sofort in einem neuen Ordner entsteht, meldet .NET unter Linux teilweise nicht (5 von 420 und 12 von 60 Dateien), weil der Watch für den neuen Ordner erst danach steht. Ein von außen hineingeschobener Ordner wird auf beiden Systemen nur als Ordner gemeldet, ohne seinen Inhalt. Deshalb liest die App bei jedem Ordner-Ereignis den Ordner samt Inhalt neu ein. Unter Windows fehlte nichts.
   - **Atomares Speichern** (temporäre Datei schreiben, über das Ziel umbenennen) meldet unter Windows zusätzlich ein `Deleted` für das Ziel. Ein einzelnes Ereignis sagt also nichts Endgültiges; erst das Neueinlesen nach der Ruhe zeigt den Stand.
   - **OneDrive unter Windows:** Änderungen aus der Cloud kommen als gewöhnliche Ereignisse an. Umbenennen kommt als `Renamed`, Verschieben zwischen Ordnern als `Deleted` und `Created`, Ersetzen als Folge von gut zehn Ereignissen in wenigen Millisekunden mit einer temporären Datei `~RF….TMP`. Es kamen auch Umbenennungen an, die nur die Unicode-Form änderten (NFD → NFC, „Frühling“ mit getrenntem Umlaut), darunter eine `.jps`. Namen werden deshalb vor jedem Vergleich nach NFC normalisiert, wie es die Gruppierung schon tut.
   - **Dateien nur online (Windows):** Eine Datei, die nur als Platzhalter vorliegt und in der Cloud geändert wird, meldet sich mit `Changed`; die App braucht für OneDrive also kein Abfragen. Auch „Speicherplatz freigeben“ (`Changed`), Öffnen (`Changed`) und „Immer auf diesem Gerät behalten“ (dasselbe Ersetzen-Muster wie beim Herunterladen) lösen Ereignisse aus. Der Ordner wird dann einmal unnötig neu eingelesen; das ist billig, weil Einlesen nichts herunterlädt.
   - **Netzlaufwerke (SMB) werden nicht eigens unterstützt:** Die App liest einen Ordner auf einem NAS wie jeden anderen. Ob Änderungen von anderen Rechnern automatisch erscheinen, ist dort nicht zugesichert (unter Linux meldet inotify sie in der Regel gar nicht); im Zweifel den Ordner neu öffnen. Geprüft wurde das nicht.
   - **OneDrive unter Linux** (Client `onedrive` 2.5, fragt die Cloud ohne eigene Einstellung alle 5 Minuten ab): Änderungen aus der Cloud kommen als gewöhnliche Ereignisse an. Neue Dateien lädt der Client in `….partial` und benennt sie dann um, Umbenennen und Verschieben zwischen Ordnern kommen als `Renamed`, Löschen als `Deleted`, ein hochgeladener Ordner als `Created` und danach jede Datei darin. Eine Änderung am Inhalt kam im selben Abgleich wie das Umbenennen als `Changed`. Die `.partial`-Dateien sieht die App nicht, weil sie keine Audio-Endung haben.
9. **Startzeit und Paketgröße:** mit und ohne Native AOT bzw. ReadyToRun

   **Ergebnis (Debian und Windows 11, November 2026): ReadyToRun, ohne Native AOT.** Gemessen mit `tools/startup.cs`: Es veröffentlicht die App self-contained mit und ohne ReadyToRun und startet beide Varianten abwechselnd je elfmal. Ist die Umgebungsvariable `JUST_PRACTISE_STARTUP_PROBE` gesetzt, schreibt die App die Zeit seit Prozessstart an mehreren Messpunkten in eine Datei und beendet sich nach dem ersten gezeichneten Bild (`Shell/StartupProbe.cs`). Sie öffnet dabei das Audiogerät, spielt aber nichts ab.

   | | Debian ohne ReadyToRun | Debian mit ReadyToRun | Windows ohne ReadyToRun | Windows mit ReadyToRun |
   |---|---|---|---|---|
   | Größe entpackt | 106 MB | 121 MB | 108 MB | 124 MB |
   | Größe gezippt | 45 MB | 52 MB | 46 MB | 53 MB |
   | erstes Bild (Median) | 1,95 s | 1,22 s | 1,54 s | 1,03 s |

   - **Wohin die Zeit geht (mit ReadyToRun):** Laufzeit bis `Main` 50 ms, Avalonia mit Skia, Fluent-Theme und Schrift 490 ms, DI-Container, Einstellungen und Sprachdateien 84 ms, Audiogerät mit Vorrechnen 78 ms, ViewModels und Fenster 196 ms, Öffnen bis zum ersten Bild 320 ms. Der Anteil der App selbst liegt bei gut 160 ms. Unter Windows ist Avalonia schneller bereit (200 ms), dafür braucht das Öffnen des Audiogeräts über WASAPI 390 ms. Das Gerät im Hintergrund zu öffnen, würde den Start unter Windows also merklich verkürzen; das kommt nach der ersten Version (siehe [Roadmap](roadmap.md#später)).
   - **ReadyToRun** ist im App-Projekt eingeschaltet (`PublishReadyToRun`) und wirkt nur bei `dotnet publish`. Es nimmt auch dem Audio-Thread das Übersetzen in den ersten Callbacks ab (siehe Prüfpunkt 3).
   - **Debug-Symbole aus NuGet-Paketen** kommen nicht ins Paket. SkiaSharp und HarfBuzz liefern unter Windows rund 100 MB davon mit, das Paket war damit 224 MB groß. Die eigenen Symbole bleiben für Zeilennummern in Fehlerberichten.
   - **Einzelne exe (portable Variante unter Windows):** komprimiert mit ReadyToRun 66 MB, gezippt 60 MB. Sie startet im Median so schnell wie die normale Variante (2,35 statt 2,32 s in einem zweiten Windows-Lauf, in dem alle Varianten langsamer waren). Das Entpacken kostet gut 400 ms vor `Main`, der Rest läuft danach schneller. SoundFlow findet `miniaudio` und der Player `jpstretch` auch aus dem entpackten Cache; Gerät, Wiedergabe mit Tempo und Link auf die Releases funktionieren.
   - **Native AOT** wurde nicht gemessen. JSON wird per Reflection gelesen, und auch DI und MessageFormat müssten dafür umgebaut werden. Es kommt erst wieder in Frage, falls der Start mit ReadyToRun auf schwächeren Rechnern zu langsam ist.
10. **arm64:** Bringen Audio-Engine und FFmpeg native Bibliotheken für arm64 unter allen drei Plattformen mit? Läuft das AppImage unter Debian ohne zusätzliche Pakete (FUSE)?

    **Zwischenstand (Debian 13, November 2026):** Das AppImage von Velopack 1.2.161 (x64) startet, mit Icon und Desktop-Eintrag. Ohne FUSE lässt es sich mit `--appimage-extract-and-run` starten.
    - **Kein `libfuse2` nötig:** Das AppImage von 0.1.0-rc.5 nutzt die neue Laufzeit [type2-runtime](https://github.com/AppImage/type2-runtime) (Commit 3d17002). Sie ist statisch gebaut (keine einzige gemeinsame Bibliothek) und bringt libfuse 3, squashfuse, zstd und zlib selbst mit. Sie braucht nur das Programm `fusermount` oder `fusermount3` im PATH, also das Paket `fuse3`. Das ist auf Desktop-Systemen praktisch immer da, unter Debian 13 etwa als Abhängigkeit von `xdg-desktop-portal` und `flatpak`. Fehlt es, meldet das AppImage „No suitable fusermount binary found“ und startet mit `--appimage-extract-and-run` trotzdem. Geprüft durch Untersuchen der Datei, ohne frisches System.
    - **Lizenzen der Laufzeit:** Die Laufzeit nennt ihre Bestandteile (MIT, musl, libfuse unter LGPL 2, squashfuse, zstd, zlib) samt Quellcode selbst (`--appimage-help`); sie kommt mit Velopack ins Paket.
    - **arm64:** Die CI baut und testet seit Prüfpunkt 4 auch auf Linux, Windows und macOS mit arm64 (macOS nur Apple Silicon): `jpstretch`, FFmpeg und `jpaac` bauen dort, die Audio-Tests laden sie und laufen durch. Ob die App auf einem ARM-Gerät startet und spielt, ist mangels Gerät ungeprüft; Pakete gibt es vorerst nur für x64.

11. **MIDI-Eingang (für die Übungen):** Empfängt die App Noten von einem MIDI-Keyboard bzw. E-Piano über USB unter Linux (ALSA, auch unter PipeWire) und Windows? Geprüft mit einem kleinen Programm unter `prototypes/MidiCheck`:
    - **Bibliothek:** RtMidi über seine C-Schnittstelle, gebaut mit CMake unter `native/`, im Vergleich zu eigenem P/Invoke direkt auf den ALSA-Sequencer und WinMM. Kriterien: Aufwand, Größe, Bau in der CI für alle Plattformen, Lizenz.
    - **Geräte:** Auflisten, Anstecken und Abziehen während des Laufs, mehrere Geräte. Unter Windows: Kann die App das Gerät öffnen, während ein anderes Programm es nutzt (WinMM öffnet Geräte exklusiv)?
    - **Daten:** Note-on mit Anschlagstärke 0 gilt als Note-off, Running Status, Pedal und andere Nachrichten werden ignoriert.
    - **Thread:** Die Noten kommen auf einem eigenen Thread an und gehen ohne Sperren an die Oberfläche.

    **Zwischenstand (Debian, Dezember 2026), ohne Gerät:** `prototypes/MidiCheck` hat drei Backends: `alsa` (eigenes P/Invoke auf den ALSA-Sequencer in `libasound.so.2`), `winmm` (eigenes P/Invoke auf `winmm.dll`) und `rtmidi` (RtMidi 6.0.0 über seine C-Schnittstelle, gebaut mit CMake unter `prototypes/MidiCheck/native`). `--selftest` prüft den Parser (Running Status, Note-on mit Stärke 0, Clock und SysEx mitten drin, Pedal), `--send` spielt als virtuelles Keyboard, das auftaucht und wieder verschwindet. Damit unter Linux geprüft:
    - **Beide Linux-Backends** empfangen Akkord und Arpeggio vollständig, Stärke 0 kommt als „aus“ an, Pedal wird ignoriert, kein einziger Speicherbereinigungslauf. Der Weg vom MIDI-Thread zur Anzeige über eine `ConcurrentQueue` (ohne Sperren) bleibt unter 10 ms, bestimmt vom 10-ms-Takt des Abnehmers.
    - **Anstecken:** Das eigene ALSA-Backend hört auf den Announce-Port des Systems und verbindet sich sofort mit einem neuen Port. RtMidi meldet Geräte nicht; es muss die Liste abfragen (hier jede Sekunde) und legt für jeden Port einen eigenen ALSA-Client mit eigenem Thread an. WinMM meldet ebenfalls nichts, dort fragt auch das eigene Backend jede Sekunde.
    - **Aufwand und Größe:** Das eigene P/Invoke sind rund 250 Zeilen C# für ALSA und 150 für WinMM, ohne nativen Bau. RtMidi ist 107 KB groß und braucht CMake, unter Linux die Header von ALSA (`libasound2-dev`) im Bau und unter Windows MSVC; dafür brächte es CoreMIDI für macOS mit.
    - **Offen:** echte Geräte (E-Piano und Keyboard über USB) unter Linux und Windows, Anstecken und Abziehen von Hand, unter Windows die Frage, ob ein zweites Programm das Gerät gleichzeitig öffnen kann.

    **Ergebnis (Debian und Windows 11, Dezember 2026): bestanden.** Mit einem E-Piano (USB-MIDI) und einem Korg microKEY-25, beide über USB, zugleich angesteckt; die Protokolle landen in `midicheck-out/` (von git ignoriert):
    - **Noten:** Unter allen drei Backends kommen Einzeltöne, Akkorde und schnelle Wiederholungen vollständig mit Anschlagstärke an, aus beiden Geräten gleichzeitig; Pedal und Controller werden ignoriert. Die Töne eines gegriffenen Akkords kommen 2 bis 12 ms auseinander an.
    - **Weg zur Anzeige:** ALSA Median 5,1 ms, RtMidi 4,9 ms, WinMM 8,2 ms; Maximum 10,3 ms unter Linux, 16,2 ms unter Windows. Für die Übungen reicht das weit.
    - **Speicher:** unter Linux mit beiden Backends kein Speicherbereinigungslauf. Unter Windows 14 (2 davon Gen2) in 218 s, vermutlich aus der Geräteabfrage jede Sekunde (Liste und Namen neu) und der Konsolenausgabe; nicht im Weg der Noten. In der App fragt die Abfrage ohne neue Objekte, wenn sich nichts geändert hat.
    - **Anstecken und Abziehen:** funktioniert unter Linux sofort (Announce-Port) und mit RtMidi, unter Windows nach höchstens einer Sekunde. WinMM zählt Geräte nur durch: Steckt man eines an, verschieben sich die Nummern, und das Backend öffnet die anderen neu. Nach dem Abziehen zeigt WinMM bis zum Wiederanstecken einen Eintrag ohne Treiber (`MMSYSERR_NODRIVER`); die App behandelt ihn als nicht da.
    - **Taste beim Abziehen gehalten:** Es kommt kein Note-off, unter keinem Backend. Die App muss beim Abziehen alle gehaltenen Tasten dieses Geräts als losgelassen werten.
    - **Gleichzeitig mit anderen Programmen (Windows):** Zwei Programme können dasselbe Gerät zugleich öffnen, beide bekommen die Noten (Windows 11 mit dem neuen MIDI-Dienst). Das exklusive Öffnen von früher tritt hier nicht auf; meldet ein älteres Windows `MMSYSERR_ALLOCATED`, zeigt die App, dass ein anderes Programm das Gerät belegt.
    - **Ausgang:** `--out` listet die Geräte, die MIDI annehmen, `--out N` spielt C4, G4 und beide zusammen darauf, wie der Grundton der Intervallübung. Ob ein Gerät klingt, verrät MIDI nicht; ALSA nennt nur, ob ein Port beschreibbar ist (selten „Klangerzeuger“), WinMM immerhin die Art (Hardware-Port, Software-Synthesizer). Deshalb wählt man das Gerät für die Töne selbst und probiert es aus. Unter Linux gegen `aseqdump` geprüft, danach vom Nutzer mit dem E-Piano: Es spielt die Töne mit seinem eingestellten Klang.
    - **Entscheidung: eigenes P/Invoke** auf den ALSA-Sequencer und WinMM (mit dem Nutzer, Dezember 2026). Es leistet dasselbe wie RtMidi, meldet unter Linux neue Geräte sofort und braucht keinen nativen Bau in der CI. CoreMIDI für macOS bleibt der Community überlassen, wie macOS insgesamt.

12. **Tonart und Tempo erkennen (für den Player):** Wie oft liegen Tonart und Tempo aus der Aufnahme richtig? Geprüft mit einem kleinen Programm unter `prototypes/KeyTempoCheck` an echten Stücken aus der Bibliothek des Nutzers (Jazz, Pop, Klassik, Playalongs), verglichen mit den Angaben in Dateinamen und Noten:
    - **Verfahren, selbst in C#:** Tonart über ein Chromagramm (Stärke der zwölf Töne über das ganze Stück, aus einer FFT mit Ausgleich der Stimmung) und den Vergleich mit Dur- und Moll-Profilen (Krumhansl-Kessler, Temperley); Tempo über die Einsätze (spektraler Fluss) und deren Autokorrelation. Fertige Bibliotheken passen nicht zur Lizenz der App (aubio GPL, Essentia AGPL).
    - **Kriterien:** Trefferquote für Tonart (genau, Paralleltonart, Quinte) und Tempo (genau, halb oder doppelt); Rechenzeit pro Stück neben dem Decodieren; Speicher (die Analyse läuft auf den decodierten Blöcken, ohne große neue Arrays).
    - **Stimmung:** Abweichung der Aufnahme vom Kammerton in Cent, als Nebenprodukt des Chromagramms.

    **Ergebnis (Debian, Dezember 2026):** gemessen an 175 Dateien mit Tonart oder Tempo im Namen und 14 Jazzstücken, deren Tonart der Nutzer in den Noten nachgesehen hat.
    - **Tonart (59 Stücke: 45 meist kurze klassische Klavierstücke, 14 Jazzstandards):** Die Mischung aus den Profilen von Temperley und von Albrecht und Shanahan, je zur Hälfte, trifft 85 % genau, im Jazz 12 von 14. Einzeln liegen sie bei 78 % und 81 %, Krumhansl-Kessler bei 63 %. Die Fehler sind meist Quinten (10 %), selten die Paralleltonart oder Dur statt Moll. Unter den ersten beiden Vorschlägen ist die richtige in 93 %. Ausgewählt wurde die Mischung an denselben Stücken; bei anderen kann die Quote etwas niedriger liegen.
    - **Allein reicht kein Profil:** Albrecht nennt im Jazz oft die parallele Molltonart (9 von 14 richtig), Temperley liegt in der Klassik öfter eine Quinte daneben. Zusätzliches Gewicht für den Bass schadet, für den Schluss des Stücks bringt es höchstens zwei Treffer mehr; beides bleibt weg.
    - **Sicherheit der Tonart:** Der Abstand zum zweiten Vorschlag trennt richtig und falsch kaum. „G-Dur (oder e-Moll)“ lässt sich damit nur grob steuern.
    - **Tempo (130 Dateien, aber nur rund zehn verschiedene Stücke in mehreren Tempi und Fassungen):** 82 % genau, 14 % halb oder doppelt, 3 % falsch. Falsch ist ein einziges, ruhiges Stück in vier Fassungen. Dort wiederholen sich die Anschläge auffallend schwach (Klarheit unter 0,1, bei allen richtigen mindestens 0,15); in solchen Fällen zeigt die App besser kein Tempo.
    - **Rechenzeit:** für gut 2 min Musik im Mittel 0,1 s für die Tonart und 0,4 s für das Tempo, neben 0,15 s Decodieren.
    - **In der App** steht das Verfahren in `src/JustPractise.Audio/Analysis`. Es liest die decodierten Blöcke Stück für Stück, nach der Wellenform und im selben Task, und bricht ab, sobald ein anderes Stück gewählt wird.

## Offene Punkte

Vorschläge für später, noch nicht entschieden:

- **Audio-Thread unter Windows bei MMCSS anmelden:** SoundFlow reicht die WASAPI-Einstellung `Usage` von miniaudio durch (`Default`, `Games`, `ProAudio`). Bisher nutzt die App `Default`, der Audio-Thread läuft mit normaler Priorität. Mit `ProAudio` teilt Windows ihm bevorzugt Rechenzeit zu, auch unter Last, wie bei DAWs. Am Klang, an der Latenz und an den Audioverbesserungen ändert das nichts. Vor dem Umstellen unter Windows mit dem Zähler für verspätete Callbacks (Entwickler-Modus) messen, ob es unter Last etwas bringt (siehe Prüfpunkte 1 und 2), und im Quelltext von miniaudio nachsehen, wann es den Thread anmeldet.
