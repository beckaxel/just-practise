# Roadmap zum Release Candidate

Ziel ist, schnell eine erste Version zu veröffentlichen und sie danach schrittweise auszubauen. Die erste Version enthält deshalb nur einen kleinen Teil des [Funktionskonzepts](funktionen.md).

## Stand (Dezember 2026)

- **Erste Version umgesetzt:** Alle Meilensteine sind erledigt, die Release Candidates 0.1.0-rc.1 bis rc.11 sind veröffentlicht. rc.6 brachte M4A/AAC, rc.7 im Player Wellenform, Übeabschnitte und Loop sowie ein ausgebautes Metronom. Seitdem steht auf der Website eine Bedienungsanleitung mit kurzen Videos.
- **rc.8: Werkzeugkarten und Grundton-Generator** (veröffentlicht, damals als „Tonart der Woche“). Die Werkzeuge stehen als gleich große Karten über dem Player, lassen sich ein- und ausschalten und umsortieren (siehe [Aufbau der Oberfläche](funktionen.md#aufbau-der-oberfläche)). Dazu kommt als neues Werkzeug für Anfänger der [Grundton-Generator](funktionen.md#schritt-5-grundton-generator), und das Stimmgerät grenzt den grünen Bereich mit zwei Strichen ein. Website, Anleitung und Videos zeigen das.
- **Prüfpunkte 1 bis 10 abgeschlossen:** Die [Prüfpunkte 1 bis 10](technologie.md#prüfpunkte-für-den-prototyp) sind unter Debian und Windows geprüft. Mangels Gerät ungeprüft und der Community überlassen bleiben: macOS, ein Stift unter Linux und der Start auf einem ARM-Gerät.
- **Übungen umgesetzt.** Ein neuer Reiter „Übungen“ neben der Bibliothek mit drei Übungen, die den Player im Übungsbereich ersetzen: Tonleitern in wechselnden Rhythmen, ausgeschrieben in Noten, Intervalle und Akkorde mit Kontrolle über MIDI oder das Mikrofon (siehe [Schritt 6: Übungen](funktionen.md#schritt-6-übungen)). Zuerst kamen der Reiter und die Tonleitern, die ohne Kontrolle auskommen. Die Intervalle mit Mikrofon, Klaviertastatur und MIDI sind in rc.10 enthalten, die Akkorde in rc.11.

## Vor dem Release 0.1.0: Tonart und Tempo

Der Player zeigt zu jedem Stück Tonart und Tempo, erkannt aus der Aufnahme, wenn sie nicht im Dateinamen stehen (siehe [Tonart und Tempo](funktionen.md#tonart-und-tempo)). Das ist eingebaut. Vorher hat [Prüfpunkt 12](technologie.md#prüfpunkte-für-den-prototyp) mit echten Stücken geklärt, wie oft die Erkennung richtig liegt.

## Vor dem Release 0.1.0: Transponieren

**Umgesetzt, noch nicht veröffentlicht;** Website und Videos folgen vor dem nächsten Release. Der Player verschiebt ein Stück in Halbtönen, ohne das Tempo zu ändern, aufbauend auf der erkannten Tonart. Dazu kommt eine Feinstimmung, die eine Abweichung der Aufnahme vom Kammerton ausgleicht.

## Vor dem Release 0.1.0: Neue Oberfläche

Für die Release Candidates reichen Oberfläche und Bedienung, wie sie sind. Bevor aus einem Release Candidate das richtige Release 0.1.0 wird, entsteht die Oberfläche neu: Ein leeres Fenster wird Stück für Stück mit den vorhandenen Funktionen gefüllt, und bei jedem Schritt geht es genau um die Details, z. B. Aufteilung und Benennung der Einstellungen, Abstände, Größen und Bedienung per Touch. Ohne diese Runde gibt es kein Release 0.1.0.

- **Vorher, erledigt:** den Code aufräumen, wo es der neuen Oberfläche hilft (Modularität, Wiederverwendbarkeit).
- **Mit der Oberfläche kommen:** Suche, Gruppierung von Hand korrigieren und Markierung nicht erreichbarer Ordner in der Bibliothek, Namen für Übeabschnitte, die größere Ansicht und eigene Instrumente im Stimmgerät, benannte Einstellungen und die Betonung pro Schlag im Metronom.
- **Neues Werkzeug Quintenzirkel:** Er löst Grundton-Generator und Tonleiterübung ab, die in der neuen Oberfläche ausgeblendet sind: Tonart wählen, passende Tonleiter und wichtige Akkorde sehen, dazu ein Tonleitertrainer, auf Wunsch mit erzeugtem Rhythmus. Beschreibung und offene Punkte stehen im [Konzept](funktionen.md#geplantes-werkzeug-quintenzirkel); sie werden vor dem Bauen besprochen.
- **Noch zu besprechen:** ob es die Überwachung der Ordner (Prüfpunkt 8) wirklich braucht oder ob es einfacher geht.

## Nach der neuen Oberfläche: Weitere Übungen

Ist die neue Oberfläche fertig, kommen weitere Übungen dazu, unter anderem zu Rhythmus und Notenlesen sowie eine zur Intonation, die hilft, die Tonhöhe genau mit anderen zusammen zu treffen: Die App spielt einen lange gehaltenen Ton vor, und der Übende spielt ihn exakt in derselben Tonhöhe mit. Welche es werden und wie sie ablaufen, wird dann gemeinsam überlegt; ob sie schon zu 0.1.0 gehören, ist noch offen. Ideen stehen im [Konzept](funktionen.md#später).

## Umfang der ersten Version

- **Dateibrowser:** einen oder mehrere Musikordner wählen und frei durch die Unterordner navigieren. Die Stücke werden automatisch gruppiert. Die App liest einen Ordner beim Öffnen neu ein, dazu gibt es einen Knopf zum Aktualisieren.
- **Sidecar-Dateien `.jps`:** Tempo und Lautstärke pro Audiodatei, nach den Regeln aus der [Datenhaltung](technologie.md#datenhaltung). Unbekannte Felder bleiben also erhalten, und die Datei entsteht erst bei der ersten Änderung.
- **Player:**
  - Dateiformate MP3, WAV, FLAC, OGG und M4A/AAC (AAC und ALAC über ein mitgeliefertes, schlankes FFmpeg, Prüfpunkt 4)
  - Abspielen und Pause
  - Fortschrittsbalken mit Zeitangabe, ein Klick springt an die Stelle
  - Knopf und Taste „zum Anfang“, am Ende hält die Wiedergabe an
  - Tempo 50 % bis 150 % mit signalsmith-stretch
  - Lautstärke
- **Metronom:**
  - Tempo 30 bis 250 BPM
  - Schläge pro Takt 1 bis 16, der erste betont
  - Tempo-Voreinstellungen 60, 90, 120 BPM
  - Schlaganzeige
  - eigene Lautstärke, unabhängig vom Player
  - Die letzte Einstellung wird gemerkt.
- **Übetimer:** Countdown von 1 bis 60 Minuten mit Voreinstellungen, Zustände über Farben, auf Wunsch ein Klang am Ende, im Werkzeugbereich
- **Stimmgerät:** chromatisch, Balken für die Abweichung im Werkzeugbereich, Stimmung C/B/Es/F/A, Kammerton, Eingabegerät, Vorzeichen; Mikrofon nur offen, wenn eingeschaltet
- **Rahmen:**
  - Oberfläche auf Deutsch und Englisch
  - Tastenkürzel für Player und Metronom nach der [Standardbelegung](funktionen.md#standardbelegung), noch nicht änderbar
  - Zähler für verspätete Callbacks (siehe Prüfpunkt 1), nur im Entwickler-Modus
- **Pakete:** Windows und Linux, jeweils x64

Über den ursprünglichen Umfang hinaus sind dazugekommen: die Bibliothek als Baum (Ordner entfernen, wahlweise samt Sidecar-Dateien), das Layout mit Pfadzeile, einklappbarer Bibliothek, Werkzeugbereich und Übungsbereich, Bedienung per Touch, Vollbild, gemerkte Fensterlage, kein Bildschirmschoner bei maximiertem Fenster, nur eine laufende Instanz, Desktop-Eintrag unter Linux, Updates über Velopack und „Über just practise“ mit den Lizenzen. Im Player kamen Wellenform, Übeabschnitte und Loop dazu, beim Metronom Tap-Tempo, Unterteilungen, Swing, die Betonung der Eins zum Ausschalten, Lautstärken für Betonung, Schlag und Unterteilung, die italienische Tempobezeichnung, ein Tempotrainer sowie sieben Klangsets und eigene Klangdateien. Auf der Website steht eine Bedienungsanleitung mit Schnellstart, How-tos, Tastenkürzeln und kurzen Videos. Mit rc.8 kommen die Werkzeugkarten (ein- und ausschalten, umsortieren, `Strg+1` bis `Strg+5`) und der Grundton-Generator dazu.

## Später

- Das eigene Spiel aufzeichnen und anhören; wie genau (allein oder zur Wiedergabe, wo die Aufnahmen liegen), wird vorher besprochen
- Player, zuschaltbar: Übemarker an Anschlägen einrasten
- [Begleitung](funktionen.md#zukünftige-funktion-begleitung): Akkordfolge eingeben, Stil wählen, die App spielt Schlagzeug, Bass und Klavier dazu
- [Melodie heraushören](funktionen.md#zukünftige-funktion-melodie-heraushören): die Melodie eines Themas aus der Aufnahme als Entwurf in Noten
- Bedienungsanleitung: Die Videos (`site/videos/`) nach jeder Änderung der Oberfläche mit `tools/guide.cs` neu aufnehmen; Schnellstart, How-tos und Tastenkürzel stehen auf der Website (`site/guide.html`, deutsch `site/de/guide.html`).
- Grundton-Generator: Expertenmodus für Profis
- Tastenkürzel änderbar, eigener Speicherort sowie Export und Import der Einstellungen
- Stimmgerät: freie Halbtonverschiebung, Verlauf der Lautstärke (der Balken für den aktuellen Pegel ist schon da); Tonbezeichnung unabhängig von der Sprache, auch Solmisation
- Pakete für arm64 und macOS: Die CI baut und testet die nativen Bibliotheken dort schon (Prüfpunkt 10); ob die App startet und spielt, prüft mangels Gerät die Community.
- Schnellerer Start unter Windows: das Audiogerät im Hintergrund öffnen. WASAPI braucht dafür rund 400 ms auf dem UI-Thread, unter Linux sind es 80 ms (Prüfpunkt 9).
- Audio-Thread unter Windows bei MMCSS anmelden, erst nach einer Messung (siehe [Offene Punkte](technologie.md#offene-punkte))

Touch ist mit der ersten Version erledigt (Prüfpunkt 6). Der Stift wird erst mit der [Notenanzeige](funktionen.md#zukünftige-funktion-notenanzeige) gebraucht, für Anmerkungen.

## Meilensteine

Alle fünf Meilensteine der ersten Version sind erledigt.

1. **Core:** Gruppierungslogik, Modelle für Sidecar, Einstellungen und das gerätespezifische Gedächtnis, Taktlogik des Metronoms. Alles mit Tests.
2. **Storage:** Ordner durchlaufen sowie Sidecar-Dateien und Einstellungen atomar lesen und schreiben.
3. **Audio:** Engine und Player bauen auf den Prototypen auf. Der Player decodiert ganz in Blöcke aus einem Pool, dazu kommen Tempo, Lautstärke und Springen. Außerdem der Metronom-Klick und der Zähler für verspätete Callbacks.
4. **Oberfläche:** Dateibrowser, Player und Metronom, Sprachdateien Deutsch und Englisch, Tastenkürzel.
5. **Release Candidate:**
   - Die CI baut die native Bibliothek und führt die Tests aus.
   - Prüfpunkt 9 (Startzeit und Paketgröße mit ReadyToRun)
   - Pakete mit Velopack für Windows und Linux x64, Windows unsigniert, Linux mit SHA-256
   - Tag für den Release Candidate
