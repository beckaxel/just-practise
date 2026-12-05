# Funktionskonzept

> Arbeitsstand, noch nicht versioniert. Technische Aspekte stehen in [technologie.md](technologie.md).

## Vision

**just practise** unterstützt Menschen, die ein Musikinstrument spielen, beim Üben. Die App ist ein Open-Source-Projekt: Jeder darf sie verwenden, und jeder kann mitwirken.

**Ohne Geld:** Die App ist kostenlos und verursacht keine Kosten. Es gibt keine Werbung, keine Spenden und keine kostenpflichtigen Dienste. Niemand muss jemals Geld für das Projekt verwalten.

## Leitprinzip: schnell und einfach

Wer übt, soll sofort loslegen können. Alle Hürden müssen minimal sein.

- Kein Konto, keine Anmeldung
- Komplett offline lauffähig. Die App nimmt von sich aus keinen Kontakt nach außen auf. Nach Updates sucht sie nur auf Knopfdruck.
- Einfach zu installieren, ohne weitere Voraussetzungen. Es gibt auch eine portable Variante ohne Installation.
- Schneller Start ohne Ladebildschirm oder Onboarding
- Die wichtigste Funktion ist mit einem Klick erreichbar
- Sinnvolle Standardwerte; Einstellungen sind optional

## Bedienung

Die App ist mit Maus und Tastatur bedienbar. Wenn ein Touch-Display vorhanden ist, lässt sie sich grundsätzlich auch per Touch bedienen. Bedienelemente müssen dafür groß genug sein, und keine Funktion darf nur per Hover oder Rechtsklick erreichbar sein.

## Tastenkürzel

Alle wichtigen Funktionen sind über Tastenkürzel erreichbar.

- **Immer gleich:** Ein Kürzel wirkt immer gleich, egal welche Komponente gerade den Fokus hat.
- **Ausnahme Texteingabe:** Solange man in ein Textfeld schreibt (z. B. Suche, BPM-Eingabe, Name einer Einstellung), gehen die Tasten in das Feld. Kürzel ohne `Strg` wirken dann nicht. `Esc` verlässt das Feld.
- **Eigene Belegung:** Jedes Kürzel lässt sich in den Einstellungen ändern. Die App warnt, wenn eine Taste schon belegt ist. Man kann jederzeit zur Standardbelegung zurückkehren. Die Belegung liegt in den [App-Einstellungen](#app-einstellungen) und wird mit exportiert.

### Standardbelegung

**Global**

| Taste | Aktion |
|---|---|
| `1` bis `4` | Audioplayer, Übetimer, Metronom, Stimmgerät zeigen: scrollt den Arbeitsbereich hin und schaltet das Werkzeug an, falls es aus ist |
| `Strg+2` bis `Strg+4` | Einstellungen von Übetimer, Metronom, Stimmgerät öffnen oder schließen (der Player hat keine) |
| `Strg+F` | Suche im Dateibrowser |
| `Strg+,` | Einstellungen |
| `F11` | Vollbild an/aus (`Esc` verlässt es ebenfalls) |

**Audioplayer**

| Taste | Aktion |
|---|---|
| `Leertaste` | Abspielen/Pause |
| `Pos1` | zum Anfang der Auswahl (Übeabschnitt oder ganzes Stück) |
| `←` / `→` | 5 Sekunden zurück/vor |
| `Einfg` | Übemarker an der aktuellen Stelle setzen |
| `Entf` | gewählten Übemarker löschen |
| `Bild↑` / `Bild↓` | vorherigen/nächsten Übeabschnitt wählen, „ganzes Stück“ steht vor dem ersten |
| `L` | Loop an/aus |
| `[` / `]` | Tempo −/+ 5 % (gilt über das Zeichen, auf der deutschen Tastatur also AltGr+8/9) |
| `↑` / `↓` | Lautstärke +/− 1 dB |

**Übetimer**

| Taste | Aktion |
|---|---|
| `T` | Start/Pause |
| `Umschalt+T` | Reset |
| `Umschalt+↑` / `Umschalt+↓` | Dauer +/− 1 Minute |

**Metronom**

| Taste | Aktion |
|---|---|
| `M` | Start/Stopp |
| `+` / `−` | Tempo +/− 1 BPM |
| `Umschalt++` / `Umschalt+−` | Tempo +/− 10 BPM |
| `Enter` | Tap-Tempo |

**Stimmgerät**

| Taste | Aktion |
|---|---|
| `S` | an/aus |
| `I` | nächstes Instrument |

## Sprache und Musiknotation

Sprache der Oberfläche, Tonbezeichnungen und Akkordsymbole sind drei getrennte Einstellungen. Wer z. B. eine englische Oberfläche nutzt, kann trotzdem deutsche Tonnamen mit H wählen. Alle drei liegen in den [App-Einstellungen](#app-einstellungen) und werden mit exportiert.

### Sprache der Oberfläche

- **Zum Start:** Deutsch und Englisch
- **Erweiterbar:** Weitere Sprachen kommen über Übersetzungsdateien hinzu, z. B. als Beitrag aus der Community. Eine eigene Übersetzungsdatei kann man in einen Ordner der App legen und sofort ausprobieren.
- **Erster Start:** Die App übernimmt die Sprache des Betriebssystems. Gibt es diese nicht, nimmt sie Englisch.
- **Umstellen:** jederzeit in den Einstellungen

### Tonbezeichnungen

- **Deutsch:** C D E F G A H, B für das englische B♭, Vorzeichen in Kurzform wie C♯ und E♭ (nicht Cis und Es)
- **Englisch:** C D E F G A B, mit C♯ und B♭
- **Solmisation mit festem Do:** Do Re Mi Fa Sol La Si
- **Vorzeichen:** wahlweise Kreuz oder b. Das betrifft z. B. das Stimmgerät: C♯ oder D♭. Standard ist Kreuz, wie in der MIDI-Spezifikation; umstellen lässt es sich in den Einstellungen des Stimmgeräts.
- **Standard:** passend zur Sprache der Oberfläche, also Deutsch oder Englisch. Später lässt es sich unabhängig davon umstellen.
- Tonbezeichnungen, die von der Tonart abhängen (bewegtes Do, Nashville Number System), gibt es nicht. Sie passen nicht zu einem chromatischen Stimmgerät.

### Akkordsymbole

Noch zeigt keine Komponente Akkorde an. Die App wird aber jetzt schon darauf vorbereitet, damit spätere Funktionen (z. B. Akkorde als Notizen über den Noten) die Einstellung nutzen können.

- **Schreibweisen:** einstellbar, z. B. Cmaj7 / CΔ7 / Cj7, Cm7 / C-7 / Cmi7, Cø / Cm7♭5 oder C° / Cdim
- **Grundtöne:** folgen der gewählten Tonbezeichnung

## Aufbau der Oberfläche

Die Grundidee: Man hat verschiedene Werkzeuge zum Üben: den Player für Playalongs, das Metronom, das Stimmgerät und den Übetimer. Mit der Bibliothek setzt man den Fokus auf eine Übung bzw. ein Stück; dazu startet man nach Bedarf den Timer, schaltet das Metronom an oder das Stimmgerät ein. Welche Werkzeuge man braucht und wie sie angeordnet sind, entscheidet jeder selbst: Die App startet mit einem Grundlayout, das man frei anpasst. Die Oberfläche ist für ein maximiertes Fenster oder das Vollbild ausgelegt: Wer übt, sitzt nicht direkt vor dem Bildschirm, dazwischen ist das Instrument. Alles muss deshalb aus Abstand lesbar und mit dem Finger bedienbar sein, ohne Ablenkung.

- **Pfadzeile:** die oberste Zeile über die ganze Breite. Sie zeigt, wo die gewählte Stelle in der Bibliothek liegt, z. B. `Musik › Jazz › Standards › Autumn Leaves - Playalong 80.mp3`; liegt die gewählte Datei im Ordner, steht sie am Ende. Ein Tipp auf ein Glied wechselt links zum Tab „Bibliothek“, klappt den Weg dorthin auf, scrollt hin und klappt die Seitenleiste aus, falls sie eingeklappt ist.
- **Seitenleiste:** darunter links, mit zwei Tabs: „Bibliothek“ (siehe [Dateibrowser](#dateibrowser)) und „Werkzeuge“ (siehe unten). Ihre Breite lässt sich am Trenner zum Arbeitsbereich ziehen; der Trenner hat einen sichtbaren Griff und ist breit genug für den Finger. Ein Knopf neben den Tabs klappt die Seitenleiste auf eine schmale Leiste ein, ein Knopf oben in der Leiste klappt sie mit der letzten Breite wieder aus. Breite, Zustand und der gewählte Tab gelten pro Rechner.
- **Arbeitsbereich:** rechts neben der Seitenleiste, der Rest des Fensters. Hier stehen die eingeschalteten Werkzeuge als Kacheln in einem Raster (siehe [Arbeitsbereich und Werkzeuge](#arbeitsbereich-und-werkzeuge)). Eine eigene Werkzeugleiste gibt es nicht.
- **Statusleiste:** unten: links das Ausgabegerät und im Entwickler-Modus die verspäteten Audio-Callbacks, rechts die Knöpfe für Info (ⓘ), Vollbild und Einstellungen.
- **Über just practise:** über ⓘ in der Statusleiste oder aus den Einstellungen. Das Fenster zeigt Version, wofür die App da ist und dass sie frei und quelloffen unter der MIT-Lizenz steht, den Link zum Quellcode, eine Einladung zum Mitmachen (Issues, Beiträge, auch Übersetzungen; bewusst ohne Spenden-Link) und die verwendeten Open-Source-Bausteine mit Zweck, Lizenz und Link. „Lizenzen anzeigen“ zeigt die vollständigen Lizenztexte; dieselben Texte liegen als `THIRD-PARTY-NOTICES.txt` und `LICENSE.txt` neben der App.

### Arbeitsbereich und Werkzeuge

- **Werkzeuge:** Player, Übetimer, Metronom und Stimmgerät. Später kommen weitere dazu, z. B. die [Notenanzeige](#zukünftige-funktion-notenanzeige). Der Player ist immer an; die anderen lassen sich an- und ausschalten. Jedes Werkzeug gibt es höchstens einmal.
- **Raster:** sechs Spalten gleicher Breite über die Breite des Arbeitsbereichs. So gehen Hälften, Drittel und die ganze Breite, und drei Werkzeuge passen nebeneinander. Eine Zeile ist im goldenen Schnitt niedriger als eine Spalte breit (Zeilenhöhe = Spaltenbreite ÷ φ, etwa 0,618 × Spaltenbreite). Es gibt beliebig viele Zeilen; reichen sie über das Fenster hinaus, scrollt der Arbeitsbereich senkrecht. Waagerecht wird nie gescrollt. Ist der Arbeitsbereich zu schmal für sechs Spalten von mindestens 120 Einheiten, gibt es drei (im Notfall eine). Die Kacheln werden dann im selben Verhältnis schmaler (aufgerundet) und behalten ihre Zeilen; weil die Spalten breiter sind, sind auch die Zeilen höher.
- **Kacheln:** Jedes eingeschaltete Werkzeug ist eine Kachel, 1 bis 6 Spalten breit und 1 oder mehr Zeilen hoch. Jedes Werkzeug gibt eine Mindestgröße vor: der Player für Wellenform und Knöpfe 4 × 3, Metronom und Stimmgerät 2 × 2, der Übetimer 2 × 1 (dann steht sein Knopf neben dem Balken).
- **Anordnung:** Die Kacheln fließen in ihrer Reihenfolge lückenlos ins Raster, zeilenweise von links nach rechts. Passt eine Kachel nicht mehr in die Zeile, beginnt sie in der nächsten, und eine spätere, schmale Kachel rückt in die frei gebliebene Stelle nach. Verschieben ändert also nur die Reihenfolge; leere Stellen entstehen nicht.
- **Adaptives Layout:** Jedes Werkzeug passt seinen Inhalt an die Breite und Höhe seiner Kachel an: Metronom, Stimmgerät und Übetimer wachsen mit der Kachel, und ist die Kachel mindestens 2,2-mal so breit wie hoch, stehen ihre Knöpfe neben der Anzeige statt darunter. Nichts wird abgeschnitten, und nichts erfordert waagerechtes Scrollen. Ist eine Kachel niedriger, als ein Werkzeug mindestens braucht (der Player), scrollt sie senkrecht.
- **Einstellungen:** Ein Zahnrad oben in der Kachel blendet die Einstellungen des Werkzeugs anstelle seiner Anzeige ein, angepasst an die Größe der Kachel; reicht der Platz nicht, scrollt man darin senkrecht. Die Kachel behält ihre Größe. Das Zahnrad, `Esc` oder `Strg+2` bis `Strg+4` schalten zurück zur Anzeige. Jede Änderung gilt sofort.
- **Tab „Werkzeuge“:** listet alle Werkzeuge mit Symbol, Namen und einem Schalter zum An- und Ausschalten; beim Player ist der Schalter immer an und gesperrt. Ein eingeschaltetes Werkzeug kommt ans Ende des Arbeitsbereichs, in seiner zuletzt benutzten Größe. Man kann ein Werkzeug auch aus der Liste an eine bestimmte Stelle im Arbeitsbereich ziehen; damit ist es an. Darunter steht der Knopf „Grundlayout wiederherstellen“.
- **Bearbeitungsmodus:** Beim Üben ist das Layout gesperrt, damit man per Touch nichts aus Versehen verschiebt. Ein Knopf „Anordnen“ im Tab „Werkzeuge“ schaltet den Bearbeitungsmodus ein; Ziehen aus der Liste (an den Punkten links in jeder Zeile oder irgendwo außer am Schalter) schaltet ihn ebenfalls ein. Im Bearbeitungsmodus liegt über jeder Kachel eine Ebene mit Name und Größe („3 × 2“): Ziehen irgendwo darauf verschiebt die Kachel, der Griff unten rechts ändert ihre Größe in ganzen Rasterschritten, das ✕ entfernt sie (nicht beim Player). Entfernen schaltet das Werkzeug aus. Beim Ziehen rücken die anderen Kacheln sofort nach, so sieht man das Ergebnis vorher; am oberen und unteren Rand scrollt der Arbeitsbereich mit. Oben im Arbeitsbereich stehen ein kurzer Hinweis und „Fertig“, auch bei eingeklappter Seitenleiste; „Fertig“ oder `Esc` beendet den Bearbeitungsmodus. Die Werkzeuge laufen dabei weiter, offene Einstellungen schließen sich.
- **Ausgeschaltete Werkzeuge:** verschwinden aus dem Arbeitsbereich. Das Metronom hört auf zu spielen, der Timer hält an, das Stimmgerät schließt das Mikrofon. Ihre Tastenkürzel wirken nicht, mit Ausnahme von `1` bis `4`. Ihre Einstellungen bleiben erhalten.
- **Grundlayout:** oben Stimmgerät, Metronom und Übetimer nebeneinander, je 2 × 2, darunter der Player über alle sechs Spalten und vier Zeilen hoch. Alle Werkzeuge sind an. Ein Werkzeug, das man zum ersten Mal wieder einschaltet, kommt in seiner Größe aus dem Grundlayout.
- **Gespeichert:** Welche Werkzeuge an sind, ihre Reihenfolge und Größen gelten pro Rechner, im [gerätespezifischen Gedächtnis](#app-einstellungen), weil Bildschirme verschieden sind.

## Fenster

- **Erster Start:** Das Hauptfenster erscheint mittig auf dem Hauptmonitor und ist immer vollständig sichtbar. Ist der Bildschirm kleiner als die Standardgröße, wird das Fenster passend verkleinert. Danach startet es immer so, wie es beim letzten Beenden war (siehe „Merken“).
- **Merken:** Größe, Position und ob das Fenster maximiert war, merkt sich die App pro Rechner im gerätespezifischen Gedächtnis. War es maximiert, gelten Größe und Position von davor; dorthin kehrt das Fenster zurück, wenn man die Maximierung aufhebt.
- **Immer sichtbar:** Die gemerkte Lage gilt nur, wenn das Fenster damit ganz auf einem Monitor liegt. Haben sich die Monitore seit dem letzten Lauf geändert, wird es auf den Monitor geschoben, auf dem es noch teilweise liegt, und bei Bedarf verkleinert. Liegt es auf keinem Monitor mehr, erscheint es mittig auf dem Hauptmonitor.
- **Nur eine Instanz:** Die App läuft nur einmal. Startet man sie ein zweites Mal, holt das das vorhandene Fenster nach vorn, auch wenn es minimiert war, und es öffnet sich kein zweites.
- **Vollbild:** `F11` oder der Knopf in der Statusleiste schaltet ins Vollbild, `F11`, `Esc` oder der Knopf zurück in den Zustand davor (normal oder maximiert). War die App beim Beenden im Vollbild, startet sie wieder so. Der Bildschirmschoner bleibt im Vollbild aus.

## Bildschirmschoner

Beim Üben gibt es oft lange keine Eingabe, obwohl man auf die App schaut, z. B. auf den Fortschrittsbalken oder die Schlaganzeige. Solange das Hauptfenster maximiert oder im Vollbild ist, gehen deshalb Bildschirmschoner, Abschalten des Bildschirms und automatische Sperre nicht an. In normaler Größe oder minimiert gelten wieder die Einstellungen des Systems.

## Zielplattformen

- **Desktop:** Linux, Windows und macOS als native App. Die Begründung steht in [technologie.md](technologie.md).
- **Nicht geplant:** Mobile (Android/iOS). Der Dateibrowser setzt freien Zugriff auf Ordner voraus, den es dort nicht gibt.

## Roadmap

1. Audioplayer
2. Übetimer
3. Metronom
4. Stimmgerät

Welche Teile davon in die erste Version kommen, steht in der [Roadmap zum Release Candidate](roadmap.md).

## Schritt 1: Audioplayer

### Funktionsumfang

- **Dateiformate:** MP3, WAV, FLAC, OGG, M4A/AAC
- **Visualisierung:** Wellenform des ganzen Stücks über die ganze Breite, eingefärbt nach Übeabschnitten
- **Wiedergabe:** Abspielen, Pause, Positionieren in der Wellenform. Eine gewählte Datei lädt angehalten am Anfang. Am Ende hält die Wiedergabe an; Abspielen fängt dann von vorn an.
- **Übeabschnitte:** Ein Stück lässt sich mit Übemarkern in kleinere Abschnitte teilen, auf die man den Übefokus legt (siehe [Übeabschnitte](#übeabschnitte)).
- **Loop:** Ein Knopf neben Abspielen (`L`) wiederholt die Auswahl, also den gewählten Übeabschnitt oder das ganze Stück; solange er an ist, ist er hervorgehoben. Der Übergang ist nahtlos: Am Ende geht es ohne Pause am Anfang weiter, damit der Groove beim Wiederholen weiterläuft. Dafür liest der Player die Datei im Kreis, und das Time-Stretching rechnet ohne Unterbrechung über die Nahtstelle hinweg, auch bei verändertem Tempo. Wechselt man den Abschnitt, gilt der Loop für den neuen. Ob er an ist, steht pro Datei in der Sidecar-Datei.
- **Tempo:** 50 % bis 150 % in ganzen Prozent, ohne Änderung der Tonhöhe
- **Lautstärke:** individuell pro Audiodatei und gespeichert, −20 bis +10 dB in Schritten von 0,5 dB. Unterschiedlich ausgesteuerte Aufnahmen muss man so nicht jedes Mal neu anpassen.
- **Zurücksetzen:** Ein Klick auf den angezeigten Wert von Tempo oder Lautstärke setzt ihn auf 100 % bzw. 0 dB zurück.
- **Bedienung:** Die Wellenform geht über die ganze Breite, darunter die Abschnittsleiste, darunter Position und Länge. Darunter stehen „zum Anfang“ und Abspielen/Pause, im halben goldenen Schnitt (19,1 % : 80,9 %), daneben der Loop und der Knopf für Übemarker: Er zeigt ein Fähnchen und setzt einen Marker; ist ein Marker gewählt, zeigt er das Fähnchen mit ✕ und löscht ihn. Links vor Wellenform und Abschnittsleiste steht über beide ein schmaler, eckiger Knopf ohne Beschriftung, der das ganze Stück wählt. Springen um 5 Sekunden geht mit den Pfeiltasten. Darunter stehen Tempo und Lautstärke untereinander, beschriftet, je mit einem Regler mit Knöpfen − und + (1 % bzw. 0,5 dB pro Tipp, gehalten wiederholt sich der Schritt) und dem Wert daneben.
- **Später, zuschaltbar:** Übemarker rasten beim Setzen und Ziehen an einem nahen Anschlag ein (Transienten). Das ist eine bequeme Option, die man in den Einstellungen einschaltet; sie ist nicht Standard, weil die Erkennung an dichten Stellen mit viel Schlagzeug, Bass und Begleitung oft danebenliegt.
- **Als Kachel:** Der Player ist ein Werkzeug wie die anderen, aber immer an (siehe [Arbeitsbereich und Werkzeuge](#arbeitsbereich-und-werkzeuge)). Die Wellenform füllt die Breite der Kachel und wächst mit ihrer Höhe; ist die Kachel niedrig, rücken Tempo und Lautstärke neben die Knöpfe, statt darunter zu stehen.
- **Touch und Lesbarkeit:** Alle Knöpfe sind mindestens 44 Einheiten groß, Werte und Zeiten groß genug, um sie aus etwas Abstand zu lesen.
- **Ohne Ausgabegerät:** Die App startet trotzdem und läuft ohne Ton; die Statusleiste weist darauf hin. Die Statusleiste zeigt sonst das Ausgabegerät und, nur im Entwickler-Modus und nur wenn es welche gab, die Zahl der verspäteten Audio-Callbacks.

### Übeabschnitte

Wer übt, nimmt sich selten das ganze Stück auf einmal vor, sondern einzelne Stellen: einen Chorus, einen Turnaround, eine schwierige Passage. Dafür teilt man das Stück mit Übemarkern in Übeabschnitte, wie mit Lesezeichen. Das ist bewusst keine Schnittansicht wie in einer DAW: Es geht nur darum, den Übefokus auf einen Abschnitt zu legen.

- **Marker setzen:** Ein Knopf (`Einfg`) setzt einen Übemarker an der Stelle, die gerade zu hören ist, beim Abspielen ebenso wie angehalten. Ein Doppelklick oder Doppeltipp in die Wellenform setzt einen genau an dieser Stelle. Ein Marker teilt das Stück in zwei Abschnitte (Anfang → Marker → Ende), jeder weitere Marker teilt den Abschnitt, in dem er liegt.
- **Abschnittsleiste:** Unter der Wellenform liegt eine Leiste genau so breit wie sie, damit Griffe und Markerstriche übereinander stehen, und mindestens so hoch wie ein Knopf. Sie zeigt die Abschnitte in verschiedenen Farben, reihum aus der Palette von Okabe und Ito, die auch bei Farbenblindheit gut zu unterscheiden ist. Die Reihenfolge wechselt zwischen kühlen und warmen Tönen, damit benachbarte Abschnitte möglichst weit auseinanderliegen. Die Griffe der Marker sitzen in dieser Leiste. So kommen sich die Gesten nicht in die Quere: Ein Tipp in die Wellenform springt an die Stelle, in der Leiste wählt und verschiebt man. Die Leiste ist zweigeteilt: In der oberen Hälfte wählt ein Tipp immer den Abschnitt genau an dieser Stelle, auch wenn er nur wenige Takte lang ist; gerade am Anfang der Arbeit an einem Stück sind solche kurzen Abschnitte wichtig. Die Griffe sitzen in der unteren Hälfte und lassen sich nur dort greifen, dafür großzügig.
- **Auswählen:** Ein Tipp auf einen Abschnitt in der Leiste wählt ihn aus. Der schmale Knopf links vor Wellenform und Leiste wählt wieder das ganze Stück (hervorgehoben, solange es gewählt ist; ohne Beschriftung, erklärt in der Bedienungsanleitung), ebenso ein zweiter Tipp auf den schon gewählten Abschnitt. `Bild↑` und `Bild↓` gehen die Abschnitte durch, „ganzes Stück“ steht dabei vor dem ersten.
- **Darstellung:** Die Wellenform zeigt immer das ganze Stück, eingefärbt wie die Abschnitte. Der gewählte Abschnitt ist voll zu sehen, die anderen sind gedimmt. So sieht man immer, wo im Stück man gerade übt.
- **Steuerung bezieht sich auf die Auswahl:** Ist ein Abschnitt gewählt, beginnt Abspielen an seinem Anfang, wenn die Position außerhalb liegt. Wählt man einen Abschnitt, während die Position außerhalb liegt, springt sie an seinen Anfang, beim Abspielen ebenso wie angehalten. Tippt man beim Abspielen in die Wellenform außerhalb der Auswahl, geht es an ihrem Anfang weiter; angehalten springt die Position dorthin, wo man tippt. An seinem Ende hält die Wiedergabe an, mit Loop geht es nahtlos an seinem Anfang weiter. „Zum Anfang“ (`Pos1`) springt an den Anfang der Auswahl, die Pfeiltasten springen nur innerhalb der Auswahl.
- **Zeiten:** Position und Länge beziehen sich immer auf das ganze Stück, auch wenn ein Abschnitt gewählt ist.
- **Marker verschieben:** Man zieht den Griff mit Maus oder Finger. Dabei wird die Wellenform automatisch zur Lupe: Sie zeigt einen festen Ausschnitt von 3 s um den Marker, in dem Anschläge einzeln zu sehen sind, alle Abschnitte in voller Farbe, auch die nicht gewählten. Der Marker steht darin an derselben Stelle wie im ganzen Stück, also direkt unter Maus oder Finger, und wandert beim Ziehen mit; am Anfang und Ende des Stücks rückt der Ausschnitt entsprechend zur Seite. Solange sie offen ist, wirkt die Bewegung fein: Die ganze Breite der Leiste entspricht der Breite der Lupe, ein Pixel also wenigen Millisekunden statt fast einer Zehntelsekunde, und der Marker in der Lupe bleibt unter dem Finger. Zieht man über den Rand der Leiste hinaus, wandert der Marker weiter und die Lupe scrollt mit, je weiter draußen, desto schneller (höchstens 3 s pro Sekunde). Die Lupe zeigt die Stelle des Markers auf die Millisekunde. Beim Loslassen schließt sich die Lupe.
- **Marker löschen:** Ein Tipp auf einen Griff wählt den Marker und dazu den Abschnitt, der an ihm beginnt (ein Marker ist immer der Anfang eines Abschnitts, der am nächsten Marker oder am Ende des Stücks endet). Ebenso beim Verschieben. Solange der Marker gewählt ist, wird aus dem Knopf „Übemarker setzen“ der Knopf „Marker löschen“, ein Fähnchen mit ✕ (`Entf`). Ein zweiter Tipp auf den Griff hebt die Wahl wieder auf. Die beiden Abschnitte daneben werden zu einem.
- **Gespeichert:** Marker, gewählter Abschnitt und Loop stehen pro Audiodatei in der Sidecar-Datei. Öffnet man die Datei wieder, ist alles wie beim letzten Mal.
- **Später: Namen für Abschnitte,** z. B. „Intro“ oder „Chorus“, damit man sie besser unterscheidet. Beim Löschen eines Markers fragt die App dann, ob der verschmolzene Abschnitt den Namen von links, von rechts oder einen neuen bekommt.

### Dateibrowser

Die App funktioniert wie ein Dateibrowser: Man klappt Ordner auf und öffnet Stücke direkt. Es gibt keinen Import und keine Datenbank; die Überschrift „Bibliothek“ meint nur den Baum aus den eigenen Musikordnern.

- **Musikordner:** Beim ersten Start wählt man einen Ordner, z. B. den Musik-Ordner. Weitere Ordner lassen sich jederzeit hinzufügen, z. B. einen Ordner auf einer zweiten Platte. Innerhalb der Musikordner navigiert man frei durch alle Unterordner.
- **Startzustand:** wie beim letzten Beenden: Aufgeklappte Ordner und Stücke sind wieder aufgeklappt, die zuletzt gewählte Datei ist markiert, sichtbar und im Player geladen (angehalten). Gibt es sie nicht mehr, ist nichts gewählt.
- **Ordner nicht erreichbar:** Ist ein Musikordner nicht erreichbar (z. B. externe Platte nicht angeschlossen), zeigt die App ihn weiter an, markiert ihn und greift wieder darauf zu, sobald er da ist.
- **Anzeige:** Ordner und Stücke (siehe unten). Andere Dateien und die Sidecar-Dateien sind ausgeblendet.
- **Aufbau:** Der Browser ist ein Baum. Oben stehen die Musikordner, darunter klappt man Unterordner und Stücke an Ort und Stelle auf; jede Ebene ist ein wenig eingerückt. Ein Chevron vor dem Eintrag zeigt, dass es etwas zum Aufklappen gibt; leere Ordner haben keinen. In jedem Ordner stehen erst die Unterordner, dann die Stücke.
- **Stücke:** Ordner tragen ein Ordnersymbol, Stücke ein Notensymbol (zwei Achtelnoten). Ein Stück mit mehreren Audiodateien ist „virtuell“: Es fasst die Dateien zusammen, lässt sich aufklappen, aber nicht abspielen. Aufgeklappt stehen darunter die vollen Dateinamen mit Endung, z. B. `Autumn Leaves - Playalong 80.mp3`. Ein Stück mit nur einer Datei ist „echt“: Es steht mit seinem Titel da und lässt sich direkt abspielen, ebenso jede Datei unter einem virtuellen Stück. Ein Tipp auf einen Ordner oder ein virtuelles Stück klappt auf oder zu, ein Tipp auf ein echtes Stück lädt es in den Player.
- **Farben:** Ordnername und -symbol in der Textfarbe des Schemas (weiß im dunklen, schwarz im hellen Schema), virtuelle Stücke leicht bläulich, echte Stücke leicht grünlich.
- **Pfadzeile:** Die oberste Zeile des Fensters zeigt, wo die gewählte Stelle liegt (siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche)).
- **Bedienung:** Der Browser lässt sich mit dem Finger bedienen und ist aus etwas Abstand lesbar: Zeilen mindestens 44 Einheiten hoch, Schrift 16.
- **Musikordner verwalten:** Oben im Tab „Bibliothek“ gibt es Knöpfe, um einen Musikordner hinzuzufügen und den Baum neu einzulesen. Ein neuer Musikordner erscheint gleich aufgeklappt. Beim ersten Start steht dort stattdessen ein Hinweis mit dem Knopf „Musikordner wählen“. Entfernen lassen sich Musikordner über einen Knopf an ihrer Zeile im Baum und in den Einstellungen.
- **Musikordner entfernen:** Vorher fragt die App nach. Die Musikdateien bleiben immer, wo sie sind. Liegen im Ordner Sidecar-Dateien (`.jps`), bietet die Rückfrage an, sie mitzulöschen, mit der Warnung, dass sich Tempo und Lautstärke dann nicht wiederherstellen lassen; standardmäßig bleiben sie. Sidecar-Dateien in einem anderen Musikordner, der darin liegt, bleiben in jedem Fall. Ist eine Datei aus dem Ordner im Player geladen, schließt der Player sie vorher.

### Stücke und Gruppierung

Ein **Stück** fasst alle Dateien zusammen, die dazugehören. Beispiele:

- mehrere Audiodateien, z. B. Demo, Playalong oder Aufnahmen in verschiedenen Tempi
- künftig Noten als PDF oder Bild

Im Dateibrowser erscheinen die Dateien eines Stücks immer gruppiert als ein Eintrag.

Feste Benennungsregeln gibt es bewusst nicht. Eine Erkennungslogik ordnet die Dateien den Stücken zu. Ausgangsidee: Dateien, deren Name gleich beginnt, gehören zusammen. Die Logik muss aber verschiedene Titel sicher unterscheiden können, damit nichts zusammengefasst wird, was nicht zusammengehört.

Beispiel:

| Datei                               | Stück             |
|-------------------------------------|-------------------|
| `Autumn Leaves - Demo.mp3`          | Autumn Leaves     |
| `Autumn Leaves - Playalong 80.mp3`  | Autumn Leaves     |
| `Autumn Leaves.pdf`                 | Autumn Leaves     |
| `Blues.mp3`                         | Blues             |
| `Blues in F.mp3`                    | **Blues in F**, nicht „Blues“ |

Regeln der Erkennung (abgeleitet aus einer echten Sammlung von rund 2500 Dateien):

- **Vergleich:** Groß- und Kleinschreibung zählen nicht, Apostrophe (`'`, `’`, `´`) werden ignoriert, Unicode wird vereinheitlicht. `Aint no Sunshine` und `Ain't No Sunshine` sind also gleich.
- **Nummern am Anfang** werden für den Vergleich abgetrennt, z. B. `01 `, `001 - `, `01_`, `1-01 `, `45. `, `Track 01 `, `Titel 01 `.
- **Zusätze am Ende** werden abgetrennt, solange sie bekannt sind. Ein Leerzeichen reicht als Trennung (`August Song Play-Along`), Zahlen dürfen angeklebt sein (`Blue Bossa100`, `60bpm`). Bekannt sind:
  - Playalong und Begleitung, z. B. Play-Along, Playback, PB, Bck, bckgr, (Rhythm Section Only), (ohne Sax), no piano, only bs and drums
  - Demo und Vollversion, z. B. Demo, Instr, (mit Sax), full version, complete, orig
  - Tempo: eine Zahl von 30 bis 400, `80 bpm`, `Tempo 66`, fast, slow. Eine Zahl, die schon in der Nummer am Anfang steht, ist kein Tempo (`30 Titel 30`).
  - Metronom und Klick
  - Stimmung und Instrument als nacktes Kürzel: Bb, Eb, Es, C, Ces, Alto, Alt, Tenor, höchstens eines pro Name (in `Skalen Akk C Eb` ist das C die Tonleiter). Nach „in“ bleibt die Tonart Teil des Titels (`Blues in F`), ebenso Angaben wie `G-Dur`.
  - Kleine Zahlen unter 30 bleiben Teil des Titels (`Impro 4`, `Trommlermarsch 01`). Bleibt nach dem Abtrennen nichts übrig (`Titel 01 click 48`), gilt der ganze Name.
- **Verschiedene Nummern:** Dateien mit verschiedenen Nummern gehören nur zusammen, wenn sie sich durch Zusätze unterscheiden (`02 August Song` und `03 August Song Play-Along`). Gleiche Namen mit verschiedenen Nummern sind verschiedene Stücke (`003 - Bourrée` und `006 - Bourrée`, `001 PianoFitness` bis `111 PianoFitness`).
- **Harte Trennzeichen** (` - `, `_`, `(`, `[`): Danach darf beliebiger Text folgen, aber nur, wenn es eine Datei gibt, die genau wie der Teil davor heißt. `Hot Cross Buns - 01 - Metronom` gehört so zu `Hot Cross Buns`, aus `Franz Titscher - Kinderlieder` und `Franz Titscher - Weihnachtslieder` wird aber kein Stück „Franz Titscher“.
- **Titel:** Der Titel eines Stücks ist der Name seiner Grunddatei (der Datei ohne Zusätze) bis zum Ende des erkannten Titels, mit der Nummer am Anfang, z. B. `02 August Song`. So bleiben die Titel im Ordner eindeutig und passen zur Nummerierung im Heft.
- Vorerst werden nur Audiodateien gruppiert. Noten und andere Dateien kommen mit der Notenanzeige dazu.
- Die Listen der Zusätze werden bei Bedarf ergänzt.

**Korrektur von Hand:** Der Nutzer kann eine falsche Gruppierung korrigieren. Die Sidecar-Datei hält dann fest, welche Dateien zum Stück gehören, und hat Vorrang vor der automatischen Erkennung. Ohne Sidecar wird automatisch gruppiert.

### Sidecar-Dateien

Pro Stück gibt es eine Sidecar-Datei. Sie liegt neben den Dateien des Stücks. So bleiben die Daten beim Stück, auch wenn man den Ordner kopiert oder auf einen anderen Rechner mitnimmt. Eine zentrale Datenbank gibt es nicht.

- **Name:** der erkannte Titel des Stücks, z. B. `Autumn Leaves.jps`
- **Dateiendung:** `.jps`, der Inhalt ist JSON
- **Inhalt:**
  - Einstellungen pro Audiodatei des Stücks: Übeabschnitte, gewählter Abschnitt, Loop, Tempo, Lautstärke
  - falls von Hand korrigiert: die Liste der Dateien, die zum Stück gehören
  - künftig: Notizen zu den Noten
- **Anlage:** erst bei der ersten Änderung, nicht schon beim Öffnen. Ordner mit Stücken, die man nur angehört hat, bleiben sauber.

### App-Einstellungen

Die App speichert zwei Arten von Daten getrennt:

- **Einstellungen:** alles, was der Nutzer einstellt, z. B. Timerdauer, letzte und benannte Metronom-Einstellungen, Kammerton
- **Gerätespezifisches Gedächtnis:** was nur auf diesem Rechner Sinn ergibt, z. B. die Musikordner, was in der Bibliothek aufgeklappt und gewählt war, Breite der Seitenleiste, Lage des Fensters, das Layout des Arbeitsbereichs, das Eingabegerät des Stimmgeräts und der gewählte Speicherort

#### Entwickler-Modus

Ein Schalter in den Einstellungen blendet Angaben für die Fehlersuche ein, bisher die Zahl der verspäteten Audio-Callbacks in der Statusleiste. Er ist standardmäßig aus und gilt pro Rechner (gerätespezifisches Gedächtnis), wandert also nicht mit den Einstellungen mit. Weitere Hilfen für die Fehlersuche kommen ebenfalls hierher statt in die normale Oberfläche.

#### Speicherort

- **Standard:** Beide liegen als Dateien im Ordner für App-Daten des Betriebssystems. Der Nutzer muss nichts einrichten.
- **Eigener Speicherort:** Für die Einstellungen kann man einen eigenen Ordner wählen, z. B. einen Cloud-Ordner, damit mehrere Rechner dieselben Einstellungen nutzen. Sie liegen dort als Datei. Das gerätespezifische Gedächtnis bleibt im Ordner für App-Daten und merkt sich, wo die Einstellungen liegen.
- **Wechsel:** Beim Wechsel des Speicherorts fragt die App, ob die bisherigen Einstellungen mitgenommen werden oder ob am neuen Ort neu begonnen wird. Liegen dort schon Einstellungen, werden diese verwendet.
- **Nicht erreichbar:** Ist der gewählte Ordner nicht erreichbar (z. B. USB-Stick nicht eingesteckt oder Cloud-Laufwerk nicht eingebunden), startet die App trotzdem mit Standardwerten, zeigt einen Hinweis und überschreibt nichts.

So funktioniert die App ohne Einrichtung und auf mehreren Rechnern mit denselben Einstellungen.

#### Export und Import

- **Export:** schreibt alle Einstellungen in eine einzelne Datei mit der Endung `.jpsettings`. Es wird immer alles exportiert, das gerätespezifische Gedächtnis aber nicht.
- **Import:** ersetzt alle aktuellen Einstellungen durch die importierte Datei. Vorher fragt die App nach. Das gerätespezifische Gedächtnis bleibt unverändert.
- Die Sidecar-Dateien der Stücke sind nicht betroffen. Sie liegen ohnehin bei den Stücken.

## Zukünftige Funktion: Notenanzeige

Noch nicht in die Roadmap eingeordnet. Muss aber schon beim Dateibrowser und bei den Sidecar-Dateien berücksichtigt werden.

- Noten eines Stücks anzeigen, abgelegt als PDF oder Bild
- Notizen in einem Overlay über den Noten, gespeichert in einer Sidecar-Datei
- **Handschriftliche Notizen:** Wenn das Gerät Touch oder Stifteingabe unterstützt, kann man Notizen direkt mit dem Finger oder Stift auf die Noten schreiben. Mit der Maus kann man ebenfalls zeichnen.
- **Textnotizen:** Notizen lassen sich auch über die Tastatur als Text auf die Noten setzen.
- **Werkzeuge:** Stift, Radierer und Textmarker. Es gibt drei Strichstärken und eine Auswahl an Farben.
- Die Notendatei heißt genauso wie die zugehörige Audiodatei, z. B. `Stück.mp3` und `Stück.pdf`.

## Schritt 2: Übetimer

Ein einfacher Countdown-Timer. Er ist komplett unabhängig vom Audioplayer und wird nur von Hand bedient.

### Leitgedanke: kein Stress

Der Timer soll beim Üben begleiten, nicht antreiben.

- Es gibt keine Sekunden, weder beim Einstellen noch in der Anzeige. Ausnahme sind die letzten 30 Sekunden.
- Der Timer macht **niemals Geräusche**. Er zeigt seinen Zustand nur über Farben.

### Funktionsumfang

- **Einstellen:** die Dauer in ganzen Minuten, von 1 bis 60
- **Standarddauer:** beim ersten Start 10 Minuten, danach die zuletzt gesetzten Minuten. Sie wird in den App-Einstellungen gespeichert.
- **Voreinstellungen:** 5, 10, 15, 20 und 30 Minuten als Knöpfe über dem Regler (− und +, 1 Minute pro Tipp).
- **Dauer ändern:** jederzeit, auch während der Timer läuft. Der Regler in den Einstellungen zeigt die aktuellen Minuten (wie der Balken, aufgerundet); eine Änderung gilt sofort, ohne Rückfrage. Der Timer läuft von dort aus weiter, ein pausierter bleibt pausiert, ein abgelaufener steht wieder bereit. So lässt er sich beliebig verkürzen oder verlängern. Die gesetzten Minuten gelten auch für den nächsten Start und werden gespeichert. `Umschalt+↑/↓` ändert um eine Minute, genauso.
- **Ablauf:** Der Balken leert sich stufenlos, ohne sichtbare Sprünge, wie der Sand einer Sanduhr.
- **Bedienung:** ein Knopf mit Symbol: ▶ startet den Timer oder setzt ihn nach einer Pause fort, ⏸ hält ihn an. Ist er abgelaufen, zeigt der Knopf ↻ und startet ihn mit der zuletzt eingestellten Dauer neu.
- **Anzeige:** die verbleibenden Minuten, immer aufgerundet. Direkt nach dem Start von 25 Minuten steht also weiter „25“. In den letzten 30 Sekunden wird in 10-Sekunden-Schritten angezeigt: 30, 20, 10.
- **Ende:** Wie bei einer Sanduhr ist der Timer bei 0 abgelaufen und bleibt stehen, bis man ihn neu startet. Es gibt kein Weiterzählen.
- **Tastenkürzel:** siehe [Tastenkürzel](#tastenkürzel)

### Zustände

Jeder Zustand hat eine eigene Farbe. Keine Farbe soll alarmieren, und nichts blinkt.

| Zustand            | Darstellung                      |
|--------------------|----------------------------------|
| bereit             | neutral grau                     |
| läuft              | ruhiges Türkis                   |
| pausiert           | gedämpftes Grau                  |
| letzte 30 Sekunden | sanftes Bernstein                |
| abgelaufen         | kräftiges Grün als „geschafft“, voller Balken, bleibt bis zum Neustart (↻) oder Reset (`Umschalt+T`) |

### Im Arbeitsbereich

Siehe [Arbeitsbereich und Werkzeuge](#arbeitsbereich-und-werkzeuge). Der Timer zeigt eine Sanduhr als Symbol, ein Balken in der Farbe des Zustands, der sich wie eine Sanduhr leert, mit den verbleibenden Minuten darin (in den letzten 30 Sekunden „30 s“, „20 s“, „10 s“), und daneben ▶/⏸ (abgelaufen ↻). Ist die Kachel größer, wachsen Balken und Schrift mit. In den Einstellungen gibt es die Minuten (Voreinstellungen und Regler).

## Schritt 3: Metronom

### Funktionsumfang

- **Tempo:** 30 bis 250 BPM, einstellbar per Regler, per direkter Eingabe und per Tap-Tempo
- **Tap-Tempo:** Man tippt im Takt auf einen großen Knopf ganz unten in den Einstellungen oder drückt `Enter`, auch wenn die Einstellungen nicht offen sind. Ab dem zweiten Tipp gilt das Tempo: der Mittelwert der Abstände der letzten bis zu 6 Tipps, auf ganze BPM gerundet. Nach mehr als 2,5 s Pause beginnt das Tippen von vorn (etwas länger als der Abstand bei 30 BPM). Läuft das Metronom, gilt das neue Tempo wie jede Tempoänderung ab dem letzten Schlag; die Eins wird nicht auf den Tipp gelegt.
- **Italienische Tempobezeichnung:** Zu den BPM steht die passende Bezeichnung, in der Werkzeugleiste klein unter den BPM, in den Einstellungen neben der Überschrift „Tempo“. Die Grenzen schwanken zwischen Quellen; die App nimmt eine gängige Einteilung ohne Überschneidungen: Grave unter 40, Largo ab 40, Larghetto ab 60, Adagio ab 66, Andante ab 76, Moderato ab 108, Allegro ab 120, Vivace ab 156, Presto ab 176, Prestissimo ab 200 BPM. Die Namen sind in jeder Sprache italienisch.
- **Tempotrainer:** Ein Automatikmodus erhöht das Tempo schrittweise, standardmäßig alle 4 Takte um 4 BPM. Unter „Erweitert“ schaltet „Tempotrainer“ ihn ein, darunter steht „alle [−] 4 [+] Takte um [−] 4 [+] BPM schneller“ (1 bis 32 Takte, 1 bis 20 BPM). Solange das Metronom läuft, steigt das Tempo nach jeweils so vielen vollen Takten auf der Eins, höchstens bis 250 BPM. Start und Einschalten beginnen die Zählung neu. Das erreichte Tempo bleibt stehen, so sieht man, wie weit man gekommen ist. Ein- und Ausschalten und beide Werte werden gespeichert.
- **Schläge pro Takt:** 1 bis 16, einstellbar mit − und +; der erste Schlag ist betont. Daneben schaltet „Ersten Schlag betonen“ die Betonung ab und wieder an (Standard an); ohne sie klingt die Eins wie die anderen Schläge, und die Schlaganzeige hebt sie nicht hervor.
- **Betonung:** Jeder Schlag ist entweder betont, normal oder stumm. Antippen schaltet um. Standardmäßig ist die Eins betont.
- **Unterteilungen:** ein Regler unter den Schlägen pro Takt, wie Tempo und Lautstärke mit − und +, von 1 bis 6 Klicks pro Schlag: 1 ohne Unterteilung, 2 Achtel, 3 Triolen, 4 Sechzehntel, 5 Quintolen, 6 Sextolen. Daneben steht der Name, z. B. „Triolen“. Die Unterteilung hat einen eigenen Klick, höher, kürzer und leiser als der Schlag. Die Klicks liegen gleichmäßig zwischen den Schlägen, gerechnet vom letzten Schlag aus; ändert sich das Tempo, folgen sie ab da dem neuen Abstand. Die Schlaganzeige zeigt nur die Schläge.
- **Swing:** Unter „Erweitert“ steht ein Schalter „Swing“ mit einem Regler darunter; er wirkt nur bei Achteln oder Sechzehnteln, sonst steht dort ein Hinweis. Ist er aus, sind die Unterteilungen gerade. Ist er an, verschiebt der Regler die Offbeats, von 50 % (gerade) über 67 % (triolisch) bis 75 % (punktiert): bei Achteln die zweite Achtel jedes Schlags, bei Sechzehnteln die zweite Sechzehntel jeder Achtel. Beim ersten Einschalten steht er auf 60 %, etwas weniger als triolisch: ein sanfter Swing wie bei Duke Ellington oder Count Basie. Ein Tipp auf den Wert setzt ihn auf 60 % zurück. Schalter und Stärke werden gespeichert.
- **Klänge:** sieben mitgelieferte Klangsets, jedes mit einem Klang für Betonung, Schlag und Unterteilung: Klick (elektronisch, wie bisher), Holzblock (trocken und warm, setzt sich gut gegen Bläser durch), Claves (hell und sehr präzise), Cowbell (metallisch, durchdringend, mit langem Nachklang), Hi-Hat (geschlossen, die Betonung etwas offener), Piep (ein reiner Ton) und Mechanisch (das klappernde Tick-Tack eines Pendelmetronoms, die Eins mit Glöckchen). Lange Klänge klingen unter dem nächsten Klick aus, statt abgeschnitten zu werden; Stopp blendet in 5 ms aus. Alle sind in der App synthetisiert, ohne Dateien und ohne Lizenzfragen, und gleich laut angelegt, sodass der Lautstärkeregler bei jedem Set gleich wirkt. Gewählt wird unter „Erweitert“ mit einem Regler, daneben steht der Name; beim Wechsel spielt ein Probeklick (Betonung, Unterteilung, Schlag), solange das Metronom steht. Zusätzlich gibt es an achter Stelle „Eigene“: Darunter wählt man je eine Audiodatei für Betonung, Schlag und Unterteilung, in allen Formaten, die der Player kann. Die App mischt sie zu Mono, nimmt höchstens die ersten 2 Sekunden und gleicht die Lautstärke wie bei den mitgelieferten Klängen an. Wo keine Datei gewählt ist oder sie sich nicht lesen lässt (z. B. auf einem anderen Rechner), klingt der Klick; die App sagt das dazu. ✕ nimmt eine Datei wieder heraus.
- **Lautstärke:** Betonte Schläge, normale Schläge und Unterteilungen haben je eine eigene Lautstärke, eingestellt in einem Regler mit drei Knöpfen auf einer gemeinsamen Skala von −30 bis +10 dB: hellgrau die Unterteilung, in Textfarbe die Schläge, in Akzentfarbe die Betonung; die Größe unterscheidet sich nur leicht. Die drei Klänge sind gleich laut angelegt, sodass die Lage der Knöpfe zeigt, wie laut die Klicks wirklich sind. Ab Werk: Betonung +4 dB, Schläge 0 dB, Unterteilung −6 dB. Die Knöpfe überholen sich nicht (Unterteilung ≤ Schlag ≤ Betonung); liegen sie aufeinander, entscheidet die Zugrichtung, welcher sich bewegt. Ohne Unterteilung bzw. ohne Betonung ist der zugehörige Knopf blass. Darunter stehen die drei Werte, daneben setzt „Standard“ alle drei zurück. Alle drei sind unabhängig von der Lautstärke des Audioplayers.
- **Unabhängig vom Player:** Das Metronom hat ein eigenes Tempo und einen eigenen Start/Stopp. Es läuft nicht synchron zum Stück. Eine Kopplung kann später kommen.
- **Ändern während des Laufs:** Ein neues Tempo gilt ab dem letzten Schlag, der nächste kommt also im neuen Abstand. Liegt dieser Zeitpunkt schon zurück, kommt er sofort. Die Zählung im Takt läuft weiter. Werden die Schläge pro Takt weniger und passt der nächste Schlag nicht mehr hinein, beginnt ein neuer Takt mit der Eins. Start beginnt immer mit der Eins.
- **Bezug der BPM:** Jeder Schlag ist ein Klick; das Tempo zählt die Schläge pro Minute. Eingestellt werden nur die Schläge pro Takt (1 bis 16), der erste ist automatisch betont. Einen Nenner wie in 6/8 gibt es nicht; die Schlaganzeige zeigt, wie viele Schläge ein Takt hat. Eine Zählung in Gruppen (z. B. 6/8 in zwei) kann später mit den Unterteilungen kommen.
- **Tempo-Voreinstellungen:** 40 bis 200 BPM in Zwanzigern (40, 60, 80 … 200) als Knöpfe über dem Tempo-Regler, gleichmäßig über die ganze Breite verteilt; die gewählte ist markiert. − und + am Tempo-Regler gehen in Schritten von 4 BPM (im Raster 32, 36 … 120, 124 …); Ziehen und das Eingabefeld bleiben auf 1 BPM genau.
- **Einstellungen:** in einer breiten Kachel zweispaltig, in einer schmalen untereinander, mit sanften Trennstrichen. Oben das Wichtigste: links Schläge pro Takt (− und +, daneben „Ersten Schlag betonen“), Unterteilung und Lautstärke (der Regler mit drei Knöpfen); rechts das Tempo (die italienische Bezeichnung, die Voreinstellungen, darunter der Regler mit − und + wie im Player, 4 BPM pro Tipp, und daneben ein Feld zur direkten Eingabe) und darunter der große Knopf für Tap-Tempo. Darunter klappt „Erweitert“ den Rest auf: links Swing (nur bei Achteln und Sechzehnteln, sonst ein Hinweis) und Tempotrainer, rechts Klang mit den eigenen Dateien. Ob „Erweitert“ offen ist, merkt sich die App.

### Speichern

- **Letzte Einstellung:** Tempo, Schläge pro Takt, Betonung (vorerst: ob die Eins betont ist), Unterteilung, Klang und die drei Lautstärken werden in den [App-Einstellungen](#app-einstellungen) gespeichert. Beim nächsten Start sind sie wieder da. Ob das Metronom lief, wird nicht gemerkt; nach dem Start der App steht es.
- **Benannte Einstellungen:** Zusätzlich kann man Einstellungen unter einem Namen speichern, z. B. „Etüde 7/8, 92 BPM“, und später wieder aufrufen. Auch sie liegen in den App-Einstellungen, weil sie nicht an ein Stück gebunden sind.

### Schlaganzeige

Eine Reihe Punkte zeigt die Schläge des Takts, ein Punkt pro Schlag. Der aktuelle Schlag leuchtet auf. Betonte, normale und stumme Schläge sehen unterschiedlich aus. Über die Punkte stellt man auch die Betonung ein.

### Im Arbeitsbereich

Siehe [Arbeitsbereich und Werkzeuge](#arbeitsbereich-und-werkzeuge). Das Metronom zeigt das Tempo in BPM groß, darunter die italienische Tempobezeichnung und die Schlaganzeige, dazu − und + (4 BPM pro Tipp, gehalten wiederholt), Start/Stopp und Tap. Wirkt Swing, steht wie in Noten der Zusatz dabei („Allegro · Swing“). Ist der Tempotrainer an, tragen Start und Pause einen kleinen Pfeil nach oben, so sieht man auch beim Spielen, dass das Tempo steigt.

## Schritt 4: Stimmgerät

### Funktionsumfang

- **Modus:** rein chromatisch. Das Stimmgerät erkennt jeden Ton, Voreinstellungen für Instrumente gibt es nicht.
- **Kammerton:** frei wählbar in Hz, Standard 440 Hz. Er gilt global und wird in den [App-Einstellungen](#app-einstellungen) gespeichert.
- **Eingabegerät:** wählbar, z. B. eingebautes Mikrofon oder Audio-Interface. Die Auswahl gehört zum gerätespezifischen Gedächtnis, weil jeder Rechner andere Geräte hat.
- **Kein Referenzton:** Das Stimmgerät spielt keine Töne ab, es hört nur zu.
- **Lautstärke:** Das Stimmgerät zeigt zusätzlich die Lautstärke des gespielten Tons. So lässt sich Dynamik üben, z. B. ein gleichmäßiges Piano oder ein kontrolliertes Crescendo (siehe [Lautstärkeanzeige](#lautstärkeanzeige)).

### Transponierende Instrumente

- **Stimmung:** Gängige Stimmungen gibt es als Schnellauswahl: C (klingend, Standard), B (z. B. Trompete, Klarinette, Tenorsax), Es (z. B. Altsax, Baritonsax), F (z. B. Horn, Englischhorn) und A (z. B. A-Klarinette). Zusätzlich kann man eine beliebige Verschiebung in Halbtönen eingeben.
- **Eigene Instrumente:** Wer mehrere Instrumente spielt, legt sie mit Namen und Stimmung an, z. B. „Tenorsax (B)“ oder „Altsax (Es)“. Im Stimmgerät wechselt man mit einem Klick oder Tipp zwischen ihnen. Die Liste und das zuletzt gewählte Instrument liegen in den [App-Einstellungen](#app-einstellungen).
- **Angezeigter Ton:** groß der Ton, wie er in den Noten des Instruments steht. Klein und unauffällig darunter der klingende Ton.
- **Hinweis:** Bei einer transponierenden Stimmung zeigt ein kleiner Hinweis wie „in B“, dass transponiert wird, auch in der kleinsten Kachel.
- **Nadel und Cent:** Sie bleiben gleich, die Transposition ändert nur den Tonnamen.
- **Kein Wechsel pro Stück:** Das Instrument wechselt vorerst nicht automatisch mit dem Stück. Es bleibt das zuletzt gewählte, bis man es selbst umstellt. Eine Kopplung an das Stück über die Sidecar-Datei kann später kommen.

### Anzeige

- **Nadel:** Sie zeigt die Abweichung vom erkannten Ton. In der Mitte ist der Ton sauber.
- **Ton und Abweichung:** Tonname und Abweichung in Cent werden als Text angezeigt.
- Weitere Anzeigearten, z. B. Balken oder Strobe, können später dazukommen.

### Lautstärkeanzeige

Die Anzeige hilft beim Üben von Dynamik. Sie zeigt, wie laut man gerade spielt.

- **Skala:** relativer Pegel in dB. Ein absoluter Wert wäre nicht sinnvoll, weil er von Mikrofon, Abstand und Raum abhängt.
- **Aktueller Pegel und Verlauf:** Neben dem aktuellen Pegel zeigt ein Verlauf der letzten Sekunden, wie sich die Lautstärke entwickelt. Daran erkennt man Crescendi, Decrescendi und gleichmäßig gehaltene Töne.
- **Im Stimmgerät:** ein einfacher Balken für den aktuellen Pegel
- **Eigene Komponente oder Teil des Stimmgeräts:** Das entscheidet sich beim Entwurf der Oberfläche. Lassen sich Tonhöhe, Pegel und Verlauf nicht leicht erfassbar gemeinsam darstellen, wird die Lautstärkeanzeige eine eigene Komponente. Sie wird dann ein eigenes Werkzeug mit Kachel, Einstellungen und eigenen Tastenkürzeln. Das Eingabegerät teilt sie sich mit dem Stimmgerät.

### Im Arbeitsbereich

Siehe [Arbeitsbereich und Werkzeuge](#arbeitsbereich-und-werkzeuge). In einer kleinen Kachel zeigt das Stimmgerät eine Stimmgabel als Symbol, ein Balken mit dem Ton darin, wie er in den Noten des Instruments steht (bei transponierender Stimmung mit dem Hinweis, z. B. „in E♭“), und ein Knopf mit Mikrofon zum Ein- und Ausschalten (Taste `S`). Der Balken wächst von der Mitte nach rechts, wenn der Ton zu hoch ist, und nach links, wenn er zu tief ist; 50 Cent füllen eine Hälfte. Bis 5 Cent Abweichung ist er grün, sonst ruhiges Bernstein. Die Anzeige ist geglättet, damit sie ruhig steht. Liegt ein Ton nahe der Grenze zwischen zwei Halbtönen, springt sie nicht hin und her: Ein anderer Ton gilt erst, wenn die Messung mehr als 65 Cent vom angezeigten entfernt ist oder zweimal hintereinander kommt; ein deutlich gespielter neuer Ton erscheint sofort. Bricht der Ton kurz ab (Atem, Zungenstoß), bleibt der letzte noch 0,4 s stehen. Unter dem Balken zeigt ein schmaler Balken den Pegel am Eingang (−60 dBFS bis voll); er steigt sofort und fällt langsam.

- **Mikrofon:** nur offen, solange das Stimmgerät eingeschaltet ist; beim Start der App ist es aus. Lässt sich kein Eingabegerät öffnen, sagt das ein Hinweis.
- **Größere Kachel:** Balken, Ton und Pegel wachsen mit.
- **Einstellungen:** Stimmung (C, B, E♭, F, A), Kammerton (415 bis 466 Hz mit − und +, ein Tipp auf den Wert setzt auf 440 Hz zurück), Eingabegerät (Standardgerät oder ein bestimmtes) und Vorzeichen (♯ oder ♭). Jede Änderung gilt sofort.
- **Erste Version:** chromatisch mit Balken, Stimmung als Schnellauswahl, Kammerton, Eingabegerät, Vorzeichen. Später: Nadel und Cent als Text in einer größeren Ansicht, eigene Instrumente mit Namen, freie Verschiebung in Halbtönen, Lautstärkeanzeige, Tonbezeichnung unabhängig von der Sprache.
