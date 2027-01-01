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
| `1` bis `4` | Audioplayer, Übetimer, Metronom, Stimmgerät öffnen oder schließen |
| `Strg+1` bis `Strg+5` | Einstellungen des ersten bis fünften Werkzeugs im Werkzeugbereich auf- oder zuklappen |
| `Strg+F` | Suche im Dateibrowser |
| `Strg+,` | Einstellungen |
| `F11` | Vollbild an/aus (`Esc` verlässt es ebenfalls) |
| `F1` | Bedienungsanleitung im Browser |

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

**Grundton-Generator**

| Taste | Aktion |
|---|---|
| `K` | nächste Karte ziehen |

**Übungen**

| Taste | Aktion |
|---|---|
| `N` | nächste Aufgabe (beim ersten Mal: Start) |
| `Umschalt+N` | Lösung zeigen (Akkorde) |
| `R` | Grundton spielen (Intervalle und Akkorde) |
| `Umschalt+R` | Zielton spielen (Intervalle) bzw. Akkord spielen (Akkorde) |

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
- **Vorzeichen:** wahlweise Kreuz, b oder beides. Das betrifft z. B. das Stimmgerät: C♯, D♭ oder C♯/D♭. Standard ist Kreuz, wie in der MIDI-Spezifikation; umstellen lässt es sich in den Einstellungen des Stimmgeräts.
- **Standard:** passend zur Sprache der Oberfläche, also Deutsch oder Englisch. Später lässt es sich unabhängig davon umstellen.
- Tonbezeichnungen, die von der Tonart abhängen (bewegtes Do, Nashville Number System), gibt es nicht. Sie passen nicht zu einem chromatischen Stimmgerät.

### Akkordsymbole

Die [Akkordübung](#akkorde) zeigt Akkorde in einer festen Schreibweise: C, Cm, Cdim, Caug, Csus4, Cmaj7, C7, Cm7, Cm7♭5, Cdim7, Cm(maj7), C6, Cm6. Die Wahl der Schreibweise kommt später; dann nutzen sie auch weitere Funktionen (z. B. Akkorde als Notizen über den Noten).

- **Schreibweisen:** einstellbar, z. B. Cmaj7 / CΔ7 / Cj7, Cm7 / C-7 / Cmi7, Cø / Cm7♭5 oder C° / Cdim
- **Grundtöne:** folgen der gewählten Tonbezeichnung

## Aufbau der Oberfläche

Die Grundidee: Man hat verschiedene Werkzeuge zum Üben (Grundton-Generator, Stimmgerät, Metronom, Übetimer), einen Player für Playalongs und [Übungen](#schritt-6-übungen) für einzelne Aufgaben. Mit der Bibliothek oder einer Übung setzt man den Fokus auf ein Stück bzw. eine Aufgabe; dazu startet man nach Bedarf den Timer, schaltet das Metronom an oder das Stimmgerät ein. Die Oberfläche ist für ein maximiertes Fenster oder das Vollbild ausgelegt: Wer übt, sitzt nicht direkt vor dem Bildschirm, dazwischen ist das Instrument. Alles muss deshalb aus Abstand lesbar und mit dem Finger bedienbar sein, ohne Ablenkung.

- **Pfadzeile:** die oberste Zeile über die ganze Breite. Sie zeigt, wo die gewählte Stelle in der Bibliothek liegt, z. B. `Musik › Jazz › Standards › Autumn Leaves - Playalong 80.mp3`; liegt die gewählte Datei im Ordner, steht sie am Ende. Ein Tipp auf ein Glied klappt den Weg dorthin auf, scrollt hin und öffnet die Bibliothek, falls sie eingeklappt ist. Ist eine Übung gewählt, steht sie dort, z. B. `Übungen › Intervalle`; ein Tipp auf „Übungen“ öffnet die Liste der Übungen.
- **Linke Seite:** darunter links, mit zwei Reitern oben: **Bibliothek** (siehe [Dateibrowser](#dateibrowser)) und **Übungen** (die Liste der [Übungen](#schritt-6-übungen)). Der gewählte Reiter bleibt pro Rechner gemerkt. Ihre Breite lässt sich am Trenner zum rechten Bereich ziehen; der Trenner hat einen sichtbaren Griff und ist breit genug für den Finger. Ein Knopf neben den Reitern klappt die linke Seite auf eine schmale Leiste ein, ein Knopf oben in der Leiste klappt sie mit der letzten Breite wieder aus. Breite und Zustand merkt sich die App pro Rechner.
- **Werkzeugbereich:** rechts oben, eine Reihe Karten über dem Übungsbereich, eine Karte pro eingeschaltetem Werkzeug. Hier stehen die Werkzeuge, die nicht vom Stück abhängen.
  - **Gleich groß, ohne Lücken:** Die Karten sind gleich hoch und teilen sich die Breite gleichmäßig. Schaltet man ein Werkzeug aus, teilen die übrigen die frei gewordene Breite unter sich auf. Größen stellt man nicht ein. Würde eine Karte zu schmal, bricht die Reihe in zwei Zeilen um, die sich die Breite ebenfalls gleichmäßig teilen; waagerecht scrollen muss man nie.
  - **Ist kein Werkzeug an,** nimmt der Werkzeugbereich keine Höhe ein, und der Übungsbereich bekommt das ganze Fenster.
  - **Auf der Karte:** oben klein Symbol und Name, darunter groß das Nötigste, beim Metronom z. B. Tempo, Schlaganzeige und ▶/⏸. Aus Abstand lesbar und mit dem Finger bedienbar.
  - **Einstellungen:** Ein Tipp auf die Anzeige oder das Zahnrad klappt unter der Karte die Einstellungen auf. Ein Chevron oben rechts, `Esc` oder ein Tipp daneben klappt sie wieder zu. Jede Änderung gilt sofort.
  - **Ein- und ausschalten:** über den Knopf „Werkzeuge“ in der Statusleiste. Er zeigt alle Werkzeuge mit einem Schalter; dort ändert man durch Ziehen auch die Reihenfolge. Ein ausgeschaltetes Werkzeug läuft nicht weiter (Metronom gestoppt, Timer pausiert, Mikrofon zu).
  - **Grundanordnung:** Grundton-Generator, Stimmgerät, Metronom, Übetimer, alle eingeschaltet. Welche Werkzeuge an sind und ihre Reihenfolge merkt sich die App pro Rechner.
- **Übungsbereich:** rechts unter den Werkzeugen, der Rest des Fensters. Dort steht der Player, oder, wenn eine Übung gewählt ist, die Übung. Die Werkzeuge bleiben dabei, wie sie sind. Später kommt die Notenanzeige dazu (wenn es Noten gibt).
- **Statusleiste:** unten: links das Ausgabegerät und im Entwickler-Modus die verspäteten Audio-Callbacks, rechts die Knöpfe für Info (ⓘ), Vollbild und Einstellungen.
- **Hilfe:** Der Knopf mit dem Fragezeichen in der Statusleiste öffnet ein kleines Menü: Bedienungsanleitung (auch `F1`) und Tastenkürzel zum Drucken. Beides steht auf der Website und öffnet sich im Browser, in der Sprache der Oberfläche (deutsch oder sonst englisch). Die Tastenkürzel passen auf ein A4-Blatt.
- **Über just practise:** über ⓘ in der Statusleiste oder aus den Einstellungen. Das Fenster zeigt Version, wofür die App da ist und dass sie frei und quelloffen unter der MIT-Lizenz steht, die Links zur Website, zur Bedienungsanleitung und zum Quellcode, eine Einladung zum Mitmachen (Issues, Beiträge, auch Übersetzungen; bewusst ohne Spenden-Link) und die verwendeten Open-Source-Bausteine mit Zweck, Lizenz und Link. „Lizenzen anzeigen“ zeigt die vollständigen Lizenztexte; dieselben Texte liegen als `THIRD-PARTY-NOTICES.txt` und `LICENSE.txt` neben der App.

## Neue Oberfläche (im Aufbau)

Sie ersetzt vor 0.1.0 den [bisherigen Aufbau](#aufbau-der-oberfläche) und entsteht Stück für Stück; bis dahin startet sie nur mit `--new-ui`.

**Leitlinie:** einfach, intuitiv und nie überladen. Der Blick liegt auf dem Wesentlichen, nach dem Start kann man sofort loslegen, und das Gesamtkonzept ist schnell gelernt. Es gibt keine getrennte Ansicht für Experten: Elemente und Einstellungen blendet man einzeln ein und aus oder klappt sie unter „Erweitert“ auf.

Die **Kopfzeile** ist immer zu sehen. Der Modus steht ganz links, weil sich der Bereich darunter direkt auf ihn bezieht, das Instrument genau in der Mitte des Fensters, der Übetimer rechts neben dem Menü. Wird es eng, werden zuerst Instrument und Übetimer schmaler. Über jedem Element steht eine kleine Überschrift:

- **Modus** (links): Reiter **Mitspielen** (Bibliothek und Player) und **Üben** (die Übungen). Die Namen bleiben vorerst so.
- **Instrument**: die Auswahl unter den eigenen Instrumenten. Man fügt beliebig viele aus Vorlagen hinzu oder legt eigene an. Name, Stimmung und Tonumfang lassen sich bei allen ändern; zur Wahl stehen alle zwölf Stimmungen, auch seltene wie C♭ bei Spielmannsflöten. Die Vorlagen stehen nach Instrumentengruppen (Holzblas-, Blechblas-, Streich-, Zupf-, Tasten-, Schlaginstrumente, Gesang), von denen immer nur eine aufgeklappt ist, darin nach Familien alphabetisch und in der Familie von hoch nach tief. Ein Schlagzeug hat weder Stimmung noch Tonumfang. Das gewählte Instrument gibt den Rahmen der ganzen App vor: Stimmung in Stimmgerät, Übungen und Player, Musikordner samt zuletzt gewähltem Stück, Einstellungen der Stücke, Metronom und Übungen (samt Klang und Lage ihrer Töne). Gemeinsam bleiben Kammerton, Grundton-Generator und die Dauer des Übetimers; sein Klang gilt wahlweise für alle oder pro Instrument.
  - **Stücke:** Tempo, Lautstärke, Transponieren mit Feinstimmung, Übemarker und Loop gelten pro Instrument. Korrekturen an Tonart und BPM gelten für alle, weil sie die Aufnahme beschreiben.
  - **Vorhandene Daten:** Was es vor den Instrumenten schon gab, gehört dem ersten Instrument bzw. dem, das gerade gewählt ist. Weitere Instrumente starten leer.
  - **Wechsel:** Der Player schließt sein Stück, das Metronom hält an, und die Bibliothek zeigt die Ordner des neuen Instruments mit dem zuletzt gewählten Stück.
  - **Entfernen:** nach Rückfrage; Ordnerliste und Einstellungen von Metronom, Übungen und Klang des Übetimers gehen verloren, Musik- und Sidecar-Dateien bleiben.
  - **Geteilte Ordner:** Nutzt ein anderes Instrument einen Musikordner auch, bietet die App beim Entfernen des Ordners nicht an, die Sidecar-Dateien zu löschen.
- **Grundton-Generator:** vorerst nicht zu sehen, auch nicht im Menü und in den Einstellungen, und die Taste `K` wirkt nicht. In der Kopfzeile passt er nicht recht; er soll mit den Tonleitern im Werkzeug [Quintenzirkel](#geplantes-werkzeug-quintenzirkel) aufgehen. Sein Stapel bleibt gespeichert. Die Wahl F♯ oder G♭ steht so lange in den Einstellungen bei den Übungen.
- **Übetimer** (rechts): der Balken wie eine Sanduhr mit der verbleibenden Zeit, daneben Start und Pause. Start öffnet eine Auswahl: 2, 5, 10, 15 Minuten oder „Eigene Dauer …“ mit Regler und Textfeld; nach einer Pause steht „Weiter“ obenan, ganz unten führt „Einstellungen“ direkt zur Gruppe Übetimer. Ist die Zeit um, steht „fertig“ im Balken.
- **Menü** (⋮, ganz rechts): Einstellungen, Instrumente, Design (wie das System, hell oder dunkel; gilt sofort), Vollbild, Hilfe und „Über just practise“. Ein eigener Bereich blendet Stimmgerät, Metronom und Übetimer mit je einem Häkchen ein und aus (im Modus „Üben“ nur den Übetimer), so ist alles Ausgeblendete leicht wiederzufinden; das Menü bleibt dabei offen. In Menüs und Auswahlen stehen Symbole, wo es passende gibt.
- **Ausblenden:** Stimmgerät, Metronom und Übetimer sind ab Werk zu sehen und lassen sich im Menü ausblenden, der Übetimer auch in den Einstellungen; gemerkt pro Rechner. Ausgeblendet läuft ein Werkzeug nicht weiter (Metronom gestoppt, Mikrofon zu, Übetimer pausiert), und seine Tastenkürzel wirken nicht.

Der Modus **Mitspielen** zeigt links die **Bibliothek** wie [bisher](#dateibrowser): der Baum der Musikordner des gewählten Instruments, am Trenner in der Breite verstellbar und auf eine schmale Leiste einklappbar; beides bleibt pro Rechner gemerkt. Reiter braucht sie nicht mehr, weil die Kopfzeile zwischen Mitspielen und Üben wechselt. Rechts daneben steht der [Player](#schritt-1-audioplayer), vorerst wie bisher.

Der Modus **Üben** zeigt links an derselben Stelle die Liste der Übungen (gleiche Breite, ebenso einklappbar) und rechts die gewählte. Die [bisherigen Übungen](#schritt-6-übungen) werden nicht unverändert übernommen, sondern einzeln neu erarbeitet, damit sich alle gleich bedienen; bisher gibt es hier die Intervalle und die Akkorde; die Tonleitern sind ausgeblendet. Sie stellen keine Aufgaben und sind deshalb keine Übung in diesem Sinn; sie kommen ins Werkzeug [Quintenzirkel](#geplantes-werkzeug-quintenzirkel). Welche Übung zuletzt gewählt war, bleibt pro Rechner gemerkt.

- **Ablauf aller Übungen:** Wählt man eine Übung, steht zuerst eine Seite mit ihren Einstellungen da, belegt mit der letzten Wahl (gemerkt pro Instrument). „Los“ startet sie. Darüber steht der Name der Übung mit dem Untertitel „Übung einrichten“, damit man die Einstellungen nicht für die Übung hält. Während der Übung steht oben in der Mitte, was eingestellt ist. Unten stehen, beim Scrollen immer sichtbar, in der Mitte die Zahl der Aufgaben und darunter „Los“; während der Übung stehen dort links „Beenden“, das zurück zu den Einstellungen führt (der Durchlauf lässt sich später fortsetzen), und daneben der Fortschritt. Einstellungen wie Aufgabe und Eingabe liegen auf einer Karte über die ganze Breite. In der Übung steht darauf oben die Aufgabe, direkt darunter ihr Vorspielen, in der Mitte die Aufforderung oder das Ergebnis und am unteren Rand die Eingabe. Lange Seiten sind in Gruppen geteilt, die sich auf- und zuklappen lassen: Ab Werk ist nur die einfachste offen, danach bleibt es pro Rechner gemerkt. Zugeklappt sagt eine Gruppe, was darin gewählt ist. Wechselt man das Instrument, stehen wieder die Einstellungen da.
- **Durchlauf:** Jede Aufgabe kommt einmal dran, in zufälliger Reihenfolge. Über „Los“ steht schon, wie viele es mit der jetzigen Wahl werden, während der Übung unter der Karte, die wievielte zu sehen ist. Bei der letzten heißt der Knopf „Fertig“. Danach sagt ein Hinweis, dass der Durchlauf zu Ende ist, und bietet an, nochmal von vorne zu beginnen (neu gemischt) oder zu den Einstellungen zurückzugehen.
- **Unterbrechen und fortsetzen:** Verlässt man einen Durchlauf, auch durch Schließen der App, stehen beim nächsten Mal „Fortsetzen“ (bei derselben Aufgabe) und „Neu starten“ (alles neu gemischt) zur Wahl, pro Instrument und Übung. Ohne laufenden Durchlauf steht dort nur „Los“, ebenso, solange noch keine Aufgabe erledigt ist. Fortsetzen geht auch, wenn man inzwischen andere Grundtöne, Intervalle oder Akkorde gewählt hat: Dann gilt wieder die Auswahl, mit der der Durchlauf begonnen hat, und die Änderung ist verworfen. „Neu starten“ nimmt dagegen die neue. Über den Knöpfen steht, wenn sich die Auswahl geändert hat. Alles, wovon die Aufgaben nicht abhängen, z. B. das Vorspielen oder die Eingabe, bleibt so, wie es zuletzt eingestellt ist.
- **Karteikarten:** Übungen, die das Ergebnis prüfen können, legen falsch Gelöstes noch einmal vor. Waren von 12 Aufgaben 3 falsch, werden diese 3 neu gemischt und wieder gefragt, so lange, bis alle gelöst sind; erst dann ist die Übung zu Ende. So übt man öfter, was man noch nicht kann. Als nicht gelöst zählt auch, was man ohne Antwort überspringt. Unter der Karte steht dann z. B. „Wiederholung: Aufgabe 1 von 3“, und der Hinweis am Ende sagt, wie viele Aufgaben gleich beim ersten Mal gelöst waren. Fortsetzen geht auch mitten in einer Wiederholung. Für Tonleitern gilt das alles nicht, sie werden nicht geprüft.
- **Überall gleich:** Vorspielen, Weiter, Zurück, Überspringen, Wiedervorlage, Ergebnis und das Weitergehen von selbst funktionieren bei allen Übungen, die prüfen, genau gleich, auch bei künftigen; beschrieben sind sie bei den Intervallen. Tonleitern prüfen nichts, dort gibt es nur „Weiter“.
- **Navigation:** Neben der Aufgabe, auf ihrer Höhe und so groß wie ihr Text, liegen am linken und rechten Rand der Karte zwei Pfeile ohne Text: links zurück, rechts weiter (Taste `N`); im Folgenden heißen sie „Zurück“ und „Weiter“. Unter der Karte steht zwischen „Beenden“ und „Überspringen“ fast über die ganze Breite „Aufgabe x von y“, ein Fortschrittsbalken und das Ergebnis. Der Balken hat ein Feld je Aufgabe der Runde, grün, bernsteinfarben oder grau, je nachdem, wie sie ausging; die, die dran ist, ist blau (Akzentfarbe) und etwas größer, ein Dreieck zeigt, welche zu sehen ist. Ein Tipp auf ein Feld zeigt diese Aufgabe, bis zu der, die dran ist. Zurück geht es durch alle Aufgaben der Runde, auch übersprungene: Die lassen sich noch beantworten und zählen dann sofort als richtig oder falsch. Beantwortete lassen sich nicht mehr ändern. Bei einer früheren Aufgabe steht dort „Rückblick: Aufgabe x von y“, und nur dann steht ganz unten rechts statt „Überspringen“ der Knopf „Aktuelle“, unauffällig grau und ohne Hintergrund; er springt zur Aufgabe, die dran ist. Nach einer Unterbrechung ist bei beantworteten noch zu sehen, ob sie richtig waren und was richtig ist, aber nicht mehr, was gespielt wurde.
- **Ergebnis:** Übungen, die prüfen, zeigen unter dem Fortschrittsbalken, wie viele Aufgaben dieser Runde richtig, falsch und übersprungen sind. Ist die Runde um und nicht alles gelöst, steht ein Hinweis mit diesen Zahlen da und sagt, wie viele Aufgaben noch einmal kommen; „Weiter“ beginnt die Wiederholung, von selbst geht es hier nicht weiter. Die Wiederholung zählt neu ab 0. Die Zahlen bleiben beim Unterbrechen erhalten.
- **Zuhören:** Übungen, die prüfen, hören auf MIDI, solange sie laufen und zu sehen sind. Das Mikrofon geht nur auf Knopfdruck an und schließt, wenn man die Übung verlässt. Am Ende eines Durchlaufs bleibt es an, falls man gleich nochmal beginnt.
- **Tabs:** Damit nicht alles auf einmal dasteht, verteilen sich die Einstellungen auf Seiten: erst der Grundton, dann was geübt wird, bei den Tonleitern zuletzt die Bewegung mit Umfang und Rhythmus. Sie stehen oben auf der Karte als Tabs mit Namen, bei den Intervallen „Grundton“ und „Intervalle“, bei den Akkorden „Grundton“ und „Akkorde“; Pfeile am linken und rechten Rand der Karte blättern. Man wechselt jederzeit, auch wenn auf einer Seite noch etwas fehlt; „Los“, „Fortsetzen“ und „Neu starten“ gehen von jeder Seite aus.
- **Grundton:** Bei allen Übungen ist er die erste Seite: einer oder mehrere, im Quintenzirkel gewählt, mit den Schnellwahlen bis 1 und bis 3 Vorzeichen, alle, keine. Beim ersten Mal sind alle zwölf gewählt, danach die letzte Wahl. Ohne Grundton lässt sich nicht starten, und ein Hinweis sagt, was fehlt.
- **Tonleitern** (ausgeblendet, Vorlage für den [Tonleitertrainer](#geplantes-werkzeug-quintenzirkel)): Was sie zeigen, ist [unten](#tonleitern) beschrieben. Eingestellt wird:
  - **Seite 1, Grundton,** wie oben.
  - **Seite 2, Tonleiter:** eine oder mehrere, in zwei Modi, gemerkt pro Instrument. **Einfach** (ab Werk) stehen nur Dur, die drei Moll, die beiden Pentatoniken und Blues da. Was nur Experten sehen, zählt dort nicht mit, bleibt aber gemerkt; wäre dann nichts gewählt, sind es Dur und die drei Moll. Schnellwahlen: alle, keine. Für **Experten** stehen alle in vier Gruppen zum Auf- und Zuklappen: Dur und Moll, Pentatonik und Blues, Kirchentonleitern (Modi), Jazz und symmetrische (alteriert, Mixolydisch ♯11, Bebop dominant, Phrygisch-Dominant, Ganztonleiter, chromatisch, Halbton-Ganzton, Ganzton-Halbton). Ionisch ist dasselbe wie Dur und Äolisch dasselbe wie Moll (natürlich): Sie stehen auch bei den Modi, sind aber gekoppelt und zählen nur einmal. Jeder Grundton mit jeder gewählten Tonleiter ist eine Aufgabe und bekommt einen neuen zufälligen Rhythmus. Ohne Grundton oder Tonleiter geht es nicht weiter, und ein Hinweis sagt, was fehlt.
  - **Seite 3, Bewegung, Umfang und Rhythmus.**
  - **Bewegung**, genau eine, immer auf und ab bis zum Grundton: **schrittweise**, jeder Ton viermal (C C C C D D D D), zweimal (C C D D) oder einmal (C D E F), **in Terzen** (C E D F), **in Quarten** (C F D G), **in Vierergruppen** (C D E F, D E F G), **in Dreiklängen** (C E G, D F A) oder **in Vierklängen** (C E G H, D F A C). Sie stehen von leicht nach schwer in drei Gruppen: schrittweise, Intervalle und Vierergruppen, Drei- und Vierklänge. Terzen und Quarten reichen oben und unten über den Grundton hinaus, Akkorde nur oben; abwärts kommen die Akkorde in umgekehrter Reihenfolge. Gezählt wird immer in Tönen der Tonleiter; hat sie nicht sieben, weist ein Hinweis auf die anderen Intervalle hin.
  - **Schreibweise:** Die Vorzeichen stehen immer als Vorzeichnung am Zeilenanfang, wo es eine gibt. Ganzton-, Halbton-Ganzton-, Ganzton-Halbton- und chromatische Tonleiter haben keine Vorzeichnung; die chromatische steht aufwärts mit ♯ und abwärts mit ♭. Bei ihnen und der alterierten ersetzt der einfachere Ton ein Doppelvorzeichen (A statt B♭♭).
  - **Umfang:** eine oder zwei Oktaven. Zwei stehen nur zur Wahl, wenn wenigstens eine der gewählten Tonleitern mit der gewählten Bewegung so in den Tonumfang des Instruments passt; die übrigen kommen dann über eine Oktave, und ein Hinweis sagt das. Die Noten stehen in einer Lage, die das Instrument spielen kann. Nur für tiefe Instrumente stehen sie höher, weil es bisher nur den Violinschlüssel gibt.
  - **Rhythmus** in fünf Stufen mit Namen und Erklärung: gleichmäßig (nur Viertel, das Tempo gibt das Metronom vor); ein Takt, der sich wiederholt; jeder Takt anders; mit einzelnen Synkopen; mit vielen Synkopen. Einzelne Notenwerte und Pausen wählt man nicht mehr.
  - **Moll melodisch abwärts:** natürlich oder wie aufwärts; steht auf Seite 2 und nur da, wenn Moll melodisch gewählt ist.
- **Intervalle:** Aufgabe, Bewertung und Töne sind wie [unten](#intervalle) beschrieben. Eingestellt wird:
  - **Seite 1, Grundton,** wie oben.
  - **Automatisch vorspielen,** ebenfalls auf Seite 1 unter dem Quintenzirkel: ein Häkchen (ab Werk aus), ob zu Beginn jeder Aufgabe etwas von selbst klingt, daneben als Dropdown, was: nur Grundton, nur Zielton, Grund- und Zielton nacheinander (ab Werk; der zweite, wenn der erste ausklingt) oder gleichzeitig. Gemerkt pro Instrument. Auf der Einstellungsseite und beim Start der App klingt nie etwas von selbst.
  - **Vorspielen in der Übung:** direkt unter der Aufgabe ein Abspielknopf und daneben ein Dropdown mit denselben vier Möglichkeiten; es ist dieselbe Wahl wie in den Einstellungen. Umschalten allein klingt nicht. Der Knopf geht jederzeit, auch vor der Antwort; `R` spielt immer den Grundton, `Umschalt+R` immer den Zielton. Geht es vorher zur nächsten Aufgabe oder klingt etwas anderes, entfällt der zweite Ton. Das Mikrofon hört weg, bis alles verklungen ist.
  - **Gleiche Tonhöhe:** Vorgespieltes klingt so hoch wie die Eingabe: der Grundton wie seine Taste in der unteren Oktave der Klaviatur, auch bei transponierenden Instrumenten. Tonnamen haben keine Oktave; sie klingen über dem Grundton in der Oktave des Zieltons, der richtige also genau wie vorgespielt.
  - **Seite 2, Intervalle:** eines oder mehrere, gemerkt pro Instrument: die großen, kleinen und reinen von der Prime bis zur Oktave. Sie stehen quer, eine Spalte je Stufe von der Prime links bis zur Oktave rechts mit ihrem Namen darüber, darin oben groß und darunter klein; rein (1, 4, 5, 8) füllt beide Zeilen. Auf jedem Knopf stehen das Zeichen und die Art, z. B. „♭3 klein“, der volle Name im Tooltip. Jeder Grundton mit jedem gewählten Intervall ist eine Aufgabe.
  - **Vorlagen:** ein Dropdown links über den Intervallen; es zeigt den Namen der Vorlage, die gerade gewählt ist, sonst „Eigene Auswahl“. Mitgeliefert und unveränderlich sind, in dieser Reihenfolge: Keine, Dreiklangstöne (♭3, 3, 5), Akkordtöne (dazu ♭7, 7, mit „Mehr“ auch ♭9, 9, 11, ♭13, 13) und Alle. Darunter stehen die eigenen: Im Dropdown lässt sich die jetzige Auswahl unter einem Namen speichern; gibt es ihn schon, wird sie ersetzt. Löschen fragt mit einem zweiten Tipp nach, die Auswahl bleibt dabei stehen. Eigene Vorlagen gelten für alle Instrumente. Enthält eine Intervalle unter „Mehr“, klappt es beim Wählen auf, damit alles davon zu sehen ist.
  - **Mehr:** Der Knopf rechts in derselben Zeile klappt weitere dazu auf, „Weniger“ wieder zu; gemerkt pro Rechner. Dazu kommen die übermäßigen (♯, in einer Zeile über groß) und verminderten (♭♭, bei reinen Stufen ♭, in einer Zeile unter klein) und darunter ein zweiter Block genauso von der Oktave bis zur Quartdezime (8 bis 14), jede Stufe unter ihrer einfachen; die Oktave wandert dafür von rechts oben nach links unter die Prime. Eine verminderte Prime gibt es nicht. Gewählt ist nur, was blau zu sehen ist: Zugeklappt zählen die weiteren nicht und kommen in der Übung nicht dran. Welche es waren, merkt sich die App still, beim Aufklappen sind sie wieder gewählt. Die Seite ist so kompakt, dass man möglichst wenig scrollt: Bei 1280 × 900 passt sie auch aufgeklappt ganz ins Fenster. „Alle“ meint, was gerade zu sehen ist; jede Vorlage ersetzt die sichtbare Auswahl.
  - **Seltene Intervalle:** Hat der Zielton zwei oder mehr Vorzeichen, steht dabei, welcher Ton das ist, z. B. „H♭♭ (= A)“. Verminderte Sekunde und None sowie übermäßige Septime und Quartdezime klingen wie der Grundton, ebenso Prime und Oktave; nur bei ihnen ist er die richtige Antwort.
  - Lautstärke und Lage der Töne stehen nur noch im Einstellungsfenster.
  - **Eingabe:** ein Dropdown mit „Eingabe:“ davor rechts über der Eingabe selbst (beim Mikrofon über der Zeile, die sagt, ob es zuhört), immer genau eines: **Mikrofon**, **Bildschirmklaviatur** (ab Werk), **Tonnamen** oder **Noten**, jede mit einem Symbol davor; gemerkt pro Übung und Instrument. MIDI hört immer mit. Das Mikrofon ist nur offen, wenn es gewählt ist und die Übung läuft; ein Hinweis darüber sagt, ob es zuhört, stumm ist oder fehlt.
    - **Tonnamen:** drei Reihen mit je sieben Knöpfen, in der Mitte die Stammtöne C D E F G A H (englisch B), darüber dieselben mit ♯, darunter mit ♭; auch E♯, H♯, C♭ und F♭. Deutsch heißt H♭ wie überall B.
    - **Noten:** ein leeres Notensystem im Violin-, Bass-, Alt- oder Tenorschlüssel mit Hilfslinien oben und unten. Darunter stehen auf runden Knöpfen drei Noten: eine mit ♭, eine ohne Vorzeichen und eine mit ♯. **Mit Maus, Touchpad oder Stift** wählt man eine davon (ab Werk die ohne Vorzeichen) und klickt im Notensystem auf die Linie oder den Zwischenraum. **Mit dem Finger** zieht man sie ins Notensystem und lässt sie dort los; ein Tipp ins Notensystem setzt nichts, weil man eine Stufe so nicht genau genug trifft. Ziehen geht auch mit Maus und Stift. Beim Ziehen zählt nur die Höhe, wie weit links oder rechts, ist egal. Über oder unter dem Notensystem losgelassen, wird nichts gesetzt. In beiden Fällen zeigt vorher eine Note in der Akzentfarbe, wohin sie kommt, auf einem Streifen über die ganze Breite, damit man die Stufe auch neben dem Finger sieht; gesetzt wird genau, was zuletzt zu sehen war. Danach ist wieder die Note ohne Vorzeichen gewählt. Ist viel Höhe da, wird das Notensystem größer; ist wenig da, stehen die drei Noten rechts daneben.
    - **Schlüssel:** Der Schlüssel im Notensystem ist ein Knopf, ohne Rahmen und Pfeil; unter der Maus wird er hinterlegt. Er öffnet die Liste der Schlüssel, jeder mit seinem Zeichen auf den Linien, jederzeit, auch mitten in einer Aufgabe; schon gesetzte Noten bleiben dieselben Töne und rücken an die passende Stelle. Dieselbe Wahl steht im Einstellungsfenster bei den Übungen. Sie gilt für alle Übungen und ist pro Instrument gemerkt; ohne eigene Wahl beginnen tiefe Instrumente (z. B. Cello, Posaune, Fagott, Kontrabass) im Bassschlüssel, Bratsche und Tenorgambe im Altschlüssel, alle anderen im Violinschlüssel. Damit Eingabe und Vorgespieltes gleich hoch klingen, klingt das C3 im Bass- und Tenorschlüssel wie das C4 im Violin- und Altschlüssel, je nach „Lage der Töne“ als C4 (hoch) oder C3 (tief).
    - **Nichts springt:** Klaviatur, Tonnamen und Notensystem bleiben immer an ihrer Stelle. Was nur zeitweise zu sehen ist (Ergebnis, Countdown), hat seinen Platz von Anfang an.
    - **Auch der Grundton zählt:** Anders als in der bisherigen Oberfläche ist er eine Antwort wie jede andere und damit falsch, außer er ist selbst der Zielton (Prime, Oktave und was gleich klingt).
    - **Überall dieselbe Antwort:** Klaviatur, Tonnamen und Noten zeigen die Antwort und den richtigen Ton auch dann, wenn man anders geantwortet hat, z. B. nach dem Umschalten der Eingabe. Was es dort in der gespielten Oktave nicht gibt, steht in der nächsten passenden; ein Tonname hat keine Oktave und steht auf den anderen in mittlerer Lage. Der Grundton heißt in der Meldung wie in der Aufgabe.
    - **Weiter ohne Antwort** überspringt die Aufgabe; der Pfeil sieht immer gleich aus. Dasselbe tut der Knopf „Überspringen“ unten rechts, gestaltet wie „Beenden“; nach der Antwort ist er bis zur nächsten Aufgabe nicht wählbar. Sie kommt dann am Ende noch einmal, so oft, bis sie richtig beantwortet ist.
    - **Von selbst weiter:** 3 Sekunden (ab Werk) nach der Antwort kommt die nächste Aufgabe, bei den Akkorden, sobald alle Töne da sind oder einer falsch war. Im Einstellungsfenster stehen bei den Übungen 1,5, 2, 2,5, 3, 4 und 5 Sekunden zur Wahl, gemeinsam für alle Übungen und Instrumente. Klingt dann noch etwas, wartet die nächste Aufgabe, bis es verklungen ist. „Weiter“ (`N`) geht sofort. Ohne Antwort geht nichts von selbst weiter. Links neben dem Dropdown „Automatisch weiter“ läuft in dieser Zeit eine dünne Linie leer und zeigt so, wann es weitergeht; bei „Aus“ und beim Zurückblättern ist sie nicht zu sehen.
    - **Automatisch weiter:** Rechts unten auf der Karte steht in der Übung ein Dropdown „Automatisch weiter:“ mit „Aus“ und denselben Sekunden wie im Einstellungsfenster; eine Änderung gilt sofort, und eine laufende Wartezeit beginnt neu. Im Einstellungsfenster steht bei der Wartezeit ein Häkchen, das das Weitergehen von selbst ein- und ausschaltet (ab Werk an), gemeinsam für alle Übungen und Instrumente. Ausgeschaltet bleibt die Antwort stehen, bis man „Weiter“ drückt.
    - **Zurück:** geht durch die Aufgaben der Runde, siehe „Navigation“ oben. Dabei geht nichts von selbst weiter; „Weiter“ geht wieder eine Aufgabe vor.
    - **Aufforderung:** passend zur Eingabe: „Spiel den Ton.“ (Mikrofon und Klaviatur), „Wähle den Ton.“ (Tonnamen) oder „Zeichne die Note.“ (Noten); bei den Akkorden entsprechend für alle Töne.
    - **Schreibweise zählt:** Bei Tonnamen und Noten muss der Zielton richtig geschrieben sein: ♯4 von C ist F♯, G♭ ist falsch, und das Ergebnis sagt „G♭ klingt gleich, richtig ist F♯“. Für Zieltöne mit Doppelvorzeichen gibt es keine Knöpfe; dort zählt jeder Ton, der gleich klingt (H♭♭ = A). Die Oktave zählt nicht.
    - **Nach der Antwort:** Grün oder bernsteinfarben leuchtet nur der gewählte Ton, auf der Klaviatur also nur die eine Taste. War er falsch, leuchten dazu alle richtigen grün, auf der Klaviatur in jeder Oktave; im Notensystem steht die gesetzte Note in diesen Farben, bei einer falschen daneben die richtige. Wie die Klaviatur spielt jeder Tipp seinen Ton (Noten in ihrer Lage), auch nach der Antwort zum Ausprobieren; der Lautsprecher-Knopf der Klaviatur schaltet alle drei stumm.
- **Akkorde:** Die Aufgabe ist ein Akkordsymbol, man spielt alle seine Töne, zusammen oder nacheinander, in jeder Reihenfolge, Lage und Oktave, auch den Grundton. Eingestellt wird:
  - **Seite 1, Grundton:** genau wie bei den Intervallen, für sich gemerkt.
  - **Seite 2, Akkorde:** einer oder mehrere, in zwei Gruppen: Dreiklänge (Dur, Moll, vermindert, übermäßig, sus4) und Vierklänge (maj7, 7, m7, m7♭5, dim7, m(maj7), 6, m6). Jeder Knopf zeigt das Symbol mit C und darunter klein den Namen; alle sind gleich hoch. Akkordsymbole stehen wie in Noten üblich: Grundton und „m“ groß, alles Weitere (maj7, 7♭5, sus4 …) klein und hochgestellt. Schnellwahlen: Dur und Moll, Septakkorde (maj7, 7, m7), alle, keine. Jeder Grundton mit jedem gewählten Akkord ist eine Aufgabe.
  - **Vorspielen:** wie bei den Intervallen, auf Seite 1 das Häkchen „Automatisch vorspielen“ (ab Werk aus) mit Dropdown, in der Übung der Abspielknopf mit demselben Dropdown. Zur Wahl stehen: nur Grundton, Akkordtöne nacheinander (ab Werk, von unten nach oben, zügiger als die zwei Töne eines Intervalls) oder gleichzeitig. `R` spielt immer den Grundton, `Umschalt+R` immer den ganzen Akkord gleichzeitig.
  - **In der Übung:** groß das Symbol, darunter der Name. Welche und wie viele Töne gesucht sind, zeigt die Übung nicht; das soll man selbst wissen. Richtige Töne leuchten in der gewählten Eingabe grün, sobald sie da sind. Eingabe wie bei den Intervallen: Mikrofon (nacheinander), MIDI, Klaviatur, Tonnamen oder Noten; bei Tonnamen und Noten zählt die Schreibweise (bei Cm ist D♯ falsch), Doppelvorzeichen wie bei den Intervallen.
  - **Überall dieselbe Antwort:** Wie bei den Intervallen zeigen Klaviatur, Tonnamen und Noten alles, was schon da ist, gleich womit es kam. Was nicht als Note gesetzt wurde, steht im System in mittlerer Lage über dem Grundton.
  - **Ein falscher Ton beendet die Aufgabe.** Er steht bernsteinfarben da, und das Ergebnis nennt die richtige Antwort, z. B. „E gehört nicht dazu · richtig ist C E♭ G“. Klaviatur und Tonnamen zeigen alle richtigen Töne grün, das Notensystem links die eigenen Noten und rechts daneben den ganzen Akkord; bei einer Sekunde steht die obere Note rechts neben der unteren. Danach geht es wie nach jeder Antwort von selbst weiter.
  - **Gelöst** ist der Akkord, wenn alle Töne da sind („Richtig: C E♭ G“). War einer falsch, kommt er wie bei den Karteikarten am Ende noch einmal. „Weiter“ vor dem letzten Ton überspringt ihn. „Lösung zeigen“ gibt es nicht mehr.

#### Anzeigegröße

Die App richtet sich nach der Skalierung des Systems. Weil die sehr verschieden sein kann (Windows stellt Laptops oft auf 150 %, Linux auf 100 %), lässt sich die Größe in den Einstellungen unter „Allgemein“ zusätzlich anpassen: 70 bis 130 % in Zehnerschritten, ab Werk 100 %. Sie gilt sofort für alle Fenster, Menüs und Auswahllisten und nur auf diesem Gerät.

**Kleinste Zielgröße:** Maximiert auf einem Laptop mit 1920 × 1200 Pixeln und 150 % bleiben rund 1280 × 720 Einheiten. Dort passt bei 100 % Anzeigegröße alles ohne Scrollen, außer dem aufgeklappten Werkzeug, das innerhalb seiner Karte scrollt. Bei wenig Höhe wird die Oberfläche dafür sparsamer:

- **Player:** niedrigere Knöpfe, darüber die Zeiten, daneben Tempo und Lautstärke. Ganz niedrig ist auch der Titel klein und ohne Dateiname. Ist ein Werkzeug aufgeklappt, bleiben dann nur Titel, Knöpfe und daneben der Fortschrittsbalken; Tempo und Lautstärke gibt es wieder, wenn man den Player aufklappt, und über die Tastenkürzel.
- **Üben:** was geübt wird, steht neben dem Namen statt darunter; Ränder, Aufgabe, Klaviatur und Quintenzirkel sind etwas kleiner. Knöpfe zum Antworten bleiben mindestens 44 Einheiten hoch.

Der rechte Bereich hat in beiden Modi einen leicht getönten Grund. Player, Übung, Stimmgerät und Metronom liegen darauf als Karten im selben Aussehen: im hellen Design weiß auf Hellgrau, im dunklen dunkelgrau auf Schwarz.

**Stimmgerät und Metronom** erscheinen als breite, niedrige Streifen über oder unter dem Player, nur beim Mitspielen. Im Modus „Üben“ gibt es sie nicht: Beim Wechsel dorthin stoppt das Metronom, das Stimmgerät geht aus, und ihre Tastenkürzel wirken nicht. Wo, steht in den Einstellungen beim jeweiligen Werkzeug; ab Werk steht das Stimmgerät über und das Metronom unter dem Player. Stehen beide am selben Platz, kommt das Stimmgerät zuerst. Von Player, Stimmgerät und Metronom ist immer genau eins aufgeklappt: Klappt man ein anderes auf, geht das vorige zu. Klappt man ein Werkzeug zu oder blendet es aus, geht der Player auf; klappt man den Player zu, das zuletzt aufgeklappte Werkzeug, das zu sehen ist. Ohne eingeblendetes Werkzeug bleibt der Player aufgeklappt und hat keinen Pfeil. Was aufgeklappt ist, bleibt pro Rechner gemerkt, ab Werk ist der Player aufgeklappt. Die aufgeklappte Karte nimmt immer die ganze Höhe, die die anderen übrig lassen: Im Player wächst die Wellenform, im Stimmgerät der Tacho; im Metronom bleibt die Schlaganzeige gleich groß und bekommt mehr Leerraum. Reicht die Höhe nicht, scrollt ihr Inhalt, in sehr kleinen Fenstern der ganze Bereich. Ein Pfeil rechts klappt jeden Streifen auf und zu und zeigt, wohin er sich bewegt: Über dem Player wächst der Streifen nach unten, unter dem Player nach oben. Aufgeklappt steht der Pfeil rechts in der Ecke am freien Rand zum Player: über dem Player unten, unter dem Player oben.

- **Player:** trägt links wie die Werkzeuge ein Symbol (eine kleine Wellenform) und rechts oben den Pfeil. Zugeklappt ist er nur reduziert: Statt Wellenform und Abschnittsleiste steht dort ein Fortschrittsbalken zwischen Zeit und Länge, der Dateiname entfällt, und die Knöpfe sind etwas niedriger. Steuerung mit Loop und Übemarker, Tempo, Lautstärke, Tonart und Transponieren bleiben. Im Balken ist Gespieltes voll, der Rest blass, Übeabschnitte stehen in ihren Farben, unter dem gewählten ein Strich. Tippen oder Ziehen springt an die Stelle.
- **Stimmgerät:** links der Ton (aufgeklappt groß über der Skala), rechts der Mikrofonknopf (aufgeklappt in der Ecke zum Player hin: über dem Player unten, unter dem Player oben, aber immer über den Einstellungen).
  - **Balken:** von −50 bis +50 Cent, darüber alle 10 Cent ein beschrifteter Strich (in schmalen Fenstern nur die wichtigsten Zahlen). Der gespielte Ton ist ein Strich im Balken. Die Fläche von 0 bis zu ihm ist grün, wenn der Ton sauber ist (±5 Cent), sonst rot. Zwei Dreiecke über dem Balken, zwischen den Strichen, begrenzen den sauberen Bereich und sind mit −5 und +5 beschriftet, wenn der Platz reicht. Vor dem ersten Ton ist der Balken grau.
  - **Aufgeklappt:** wie ein Tachometer eine Nadel über einem Kreisbogen mit einem Strich alle 10 Cent; der Bogen ist ein Ausschnitt aus einem großen Kreis und deshalb breit und flach. Der Drehpunkt der Nadel ist sein Mittelpunkt und liegt unter dem sichtbaren Bereich; so haben Striche und Nadel dieselbe Richtung. Der saubere Bereich ist grün und von zwei Strichen mit −5 und +5 begrenzt. Unten deckt ein flacher Kreisabschnitt ab, woher die Nadel kommt, wie bei einem alten Zeigerinstrument. Die Nadel hat immer die Farbe der Striche (im hellen Design schwarz) und steht vor dem ersten Ton in der Mitte. Darunter stehen in einer Zeile die klingende Frequenz und die Abweichung in Cent. Der Pegel am Eingang steht hochkant rechts neben den Anzeigen. Unter einem Trennstrich folgen nebeneinander, jeweils mit Überschrift, der Kammerton (− und +, Antippen setzt auf 440 Hz zurück) und die Vorzeichen (♯, ♭ oder beide), bei transponierenden Instrumenten der angezeigte Ton und die Knöpfe zum Aufzeichnen des Verlaufs. Sie verteilen sich gleichmäßig über die Breite und stehen in schmalen Fenstern in zwei Reihen; reicht die Höhe nicht, scrollt das Stimmgerät.
  - **Angezeigter Ton:** wie in den Noten des Instruments („in E♭“) oder „klingend“. Das merkt sich die App pro Instrument. Es gilt nur für das Stimmgerät; Übungen und Player richten sich weiter nach der Stimmung des Instruments. Neben dem Ton steht, was gerade gilt.
  - **Tonhöhenverlauf:** Ab Werk ist nur der Tacho zu sehen. Ein Knopf zeichnet den Verlauf der Tonhöhe auf (nur sie, nicht den Ton) und schaltet dafür bei Bedarf das Mikrofon ein.
    - **Anzeige:** Der Verlauf steht zwischen Tacho und Pegel, in schmalen Fenstern unter dem Tacho; der Pegel ist immer ganz rechts. Er zeigt 10 Sekunden als Linie von −50 bis +50 Cent um den jeweils gespielten Ton, das Neueste rechts, der saubere Bereich als grünes Band. Wechselt der Ton, beginnt die Linie neu, und oben steht sein Name; ohne Ton entsteht eine Lücke. Darunter steht die Länge der Aufzeichnung.
    - **Stopp und Zurückschauen:** Derselbe Knopf stoppt, das Stimmgerät läuft weiter. Dann geht es durch Ziehen oder mit dem Mausrad bis zum Anfang zurück. Ein schmaler Balken darunter zeigt die ganze Aufzeichnung, sauber und daneben in den Farben des Stimmgeräts, mit einem Rahmen um den sichtbaren Ausschnitt; Antippen oder Ziehen führt an eine andere Stelle. Einen Zoom gibt es nicht. Geht das Mikrofon aus, endet auch die Aufzeichnung.
    - **Schließen:** Ein ✕ verwirft die gestoppte Aufzeichnung; eine neue ersetzt die alte. Gespeichert wird sie nicht.
  - **Pegel:** ein Balken mit einem Verlauf von Grün über Gelb nach Rot, zugeklappt unter der Skala.
  - **Letzter Ton:** Endet der Ton, bleibt die Anzeige stehen, bis der nächste erkannt wird. Schaltet man das Mikrofon aus oder blendet das Stimmgerät aus, geht sie zurück in die Neutralstellung wie vor dem ersten Ton.
  - **Farben:** gedämpft (auf dem aufgeklappten Bogen im hellen Design etwas kräftiger) und so gewählt, dass sie sich auch bei Rot-Grün-Schwäche in Helligkeit und Ton unterscheiden. Ob der Ton sauber ist, zeigen außerdem immer Strich und Dreiecke oder Nadel und Skala, nie nur die Farbe.
- **Metronom:** Antippen eines Punkts betont diesen Schlag oder nimmt die Betonung weg. Die Punkte stehen möglichst in einer Reihe und rücken dafür zusammen; reicht das nicht, stehen acht in einer Reihe.
  - **Zugeklappt** nur das Nötigste: links das Tempo in BPM mit der italienischen Bezeichnung darunter, in der Mitte die Schlaganzeige, rechts Start und Pause. In schmalen Fenstern steht die Schlaganzeige darüber.
  - **Aufgeklappt** steht oben die Schlaganzeige, deutlich größer, mit Start und Pause rechts. Darunter folgen, jeweils mit Überschrift, gleichmäßig über die Breite verteilt und durch feine Striche getrennt:
    - „Geschwindigkeit“ mit BPM und italienischer Bezeichnung als zwei eigenen Werten (die Bezeichnung stellt ihr mittleres Tempo ein, z. B. Andante 92 BPM), „Tempotrainer“ (ein Häkchen vor „alle 4 Takte um 4 BPM schneller“ schaltet ihn ein) und „Tap Tempo“ mit einem Knopf mit tippendem Finger.
    - „Schläge“, „Unterteilung“, „Swing“ und „Zufällig stumm“, in schmalen Fenstern in zwei Reihen. Swing und „Zufällig stumm“ haben je ein Häkchen. Swing geht nur bei Achteln und Sechzehnteln; sonst ist er blass, und ein Hinweis beim Zeigen erklärt, warum.
    - „Lautstärke“ mit dem Regler über die ganze Breite, darunter die Legende und gleich daneben „Zurücksetzen“.
    - Der Klang steht nur in den Einstellungen. In kleinen Fenstern scrollt alles unter der Schlaganzeige, damit der Player sichtbar bleibt.
  - **Werte:** Jeder hat − und +, Antippen öffnet eine Schnellauswahl: Tempo 40 bis 200 BPM in Zwanzigerschritten, alle zehn Bezeichnungen, Schläge 2, 3, 4, 6, 8 und 16, alle Unterteilungen von 1 (ohne) bis 6 (Sextolen), Swing 55, 60, 67 (triolisch) und 75 % (punktiert), zufällig stumm 10, 20, 35, 50 und 75 %.

Ganz unten steht eine schmale **Statusleiste**. Sie zeigt, womit die App verbunden ist, jeweils unter einer kleinen Überschrift; lange Namen werden gekürzt und stehen beim Zeigen ganz da:

- **Ausgabe:** das Ausgabegerät, oder in Rot, dass es keines gibt. Beim Wechseln läuft weiter, was gerade spielt.
- **Mikrofon:** „aus“ oder, hervorgehoben, der Name des offenen Mikrofons. Offen ist immer höchstens eines, für Stimmgerät und Übungen gemeinsam. Das Symbol davor schaltet es stumm: Das Gerät wird wirklich geschlossen, und alles, was zuhört, pausiert. Alle Mikrofonknöpfe (Stimmgerät, Übungen) zeigen dann dasselbe rote, durchgestrichene Mikrofon. Ein Klick auf einen davon, auf das Symbol in der Statusleiste oder die Taste `S` gibt es wieder frei: Was pausiert hat, läuft weiter, und war das Werkzeug hinter dem Knopf aus, geht es gleich an.
- **MIDI-Eingang:** Die Übungen hören auf alle angeschlossenen Geräte oder nur auf ein gewähltes. Was man an- oder absteckt, erscheint oder verschwindet nach höchstens etwa einer Sekunde.
- **MIDI-Ausgang:** das Gerät, über das die Töne der Übungen klingen, oder „aus“ für die Lautsprecher (dieselbe Wahl wie „Töne über“ in den Einstellungen).
- **Wechseln:** Ein Klick auf ein Gerät klappt die Liste zur Wahl auf. Die Wahl gilt pro Rechner. Fehlt ein gewähltes MIDI-Gerät, steht dort in Rot „nicht angeschlossen“; fehlt das gewählte Ausgabegerät oder Mikrofon, gilt das Standardgerät.
- **MIDI-Panik:** beendet hängende Töne, wenn ein Note-off verloren ging, auf allen MIDI-Geräten und allen Kanälen. Auch in der App gelten danach alle Tasten als losgelassen.
- **Gesamtlautstärke:** ein Regler von −40 dB bis 0 dB (Standard 0 dB, ganz links stumm) über Player, Metronom, Töne der Übungen und Klang des Übetimers; ihr Verhältnis bleibt. Das Symbol davor schaltet stumm, der Regler behält dabei seine Stelle. Ein Tipp auf den Wert setzt ihn zurück. Sie gilt pro Rechner. Stumm gilt nur bis zum Beenden, wie beim Mikrofon. MIDI-Geräte klingen selbst und haben ihre eigene Lautstärke.
- Im Entwickler-Modus kommen die verspäteten Audio-Callbacks dazu.

Das Fenster **Einstellungen** enthält alle Einstellungen, gruppiert nach Zugehörigkeit: Allgemein (Sprache, Design, [Anzeigegröße](#anzeigegröße)), Instrumente (öffnet ihr eigenes Fenster), Musikordner, Übetimer, Metronom, Stimmgerät, Übungen (Zeit bis zur nächsten Aufgabe, Notenschlüssel, Töne, F♯ oder G♭), Updates und Entwickler-Modus.

- **Navigation:** Links stehen die Gruppen zum Hinspringen, die sichtbare ist markiert. Rechts steht alles untereinander und lässt sich von oben bis unten durchscrollen.
- **Suche:** Sie blendet aus, was nicht passt, und findet Einstellungen auch über verwandte Wörter („Hertz“ findet den Kammerton). Groß- und Kleinschreibung und Akzente zählen nicht. `Strg+F` springt in die Suche, `Esc` leert sie und schließt beim nächsten Mal das Fenster.
- **Sofort gültig:** Es gibt kein Übernehmen und kein Abbrechen.

### Geplantes Werkzeug: Quintenzirkel

Neben Stimmgerät und Metronom gibt es in der neuen Oberfläche ein drittes Werkzeug, den **Quintenzirkel**. Zirkel, Navigation, Tonleiter, Stufenakkorde, Akkorde auf dem Grundton und der Tonleitertrainer sind gebaut. Er führt zusammen, was bisher auf Grundton-Generator und Tonleiterübung verteilt war: Man wählt eine Tonart, sieht, was zu ihr gehört, und übt ihre Tonleiter. Anders als die Übungen im Modus „Üben“ stellt er keine Aufgaben und prüft nichts; er begleitet das Üben wie das Metronom.

- **Wie die anderen Werkzeuge:** Es gibt ihn nur beim Mitspielen; ab Werk ist er da, im Menü lässt er sich ausblenden, und er lässt sich auf- und zuklappen. Ab Werk steht er unter dem Player über dem Metronom; das lässt sich in den Einstellungen ändern.
- **Tonart wählen:** direkt im Quintenzirkel, außen Dur, innen Moll. Ein Tipp stellt auch die Tonleiter auf Dur oder Moll (natürlich) um. Die gewählte Tonart ist beim nächsten Start wieder da.
- **Navigation:** In den oberen Ecken des Zirkels stehen die Knöpfe zurück (links) und vorwärts (rechts), in seiner Mitte unter Grundton und Tonleiter der für eine zufällige Tonart. So sieht man, dass sie zum Zirkel gehören und nicht zum Inhalt der Tabs. Alle drei bleiben im selben Ring und behalten die Tonleiter, z. B. Dorisch. Die Taste `K` nimmt ebenfalls eine zufällige Tonart.
- **Schon dran gewesen:** Tonarten, die noch nicht dran waren, sind farbig, die übrigen grau; Dur und Moll zählen für sich. Als dran gewesen gilt jede Tonart, die einmal gewählt war, egal wie. Der Zufall nimmt nur, was noch farbig ist; ist im Ring nichts mehr übrig, beginnt er von vorn. Auch das bleibt gespeichert. Den Kartenstapel des bisherigen [Grundton-Generators](#schritt-5-grundton-generator) nutzt der Zirkel nicht.
- **Wie man liest:** Tonart, Noten und Akkorde stehen so da, wie sie für das gewählte Instrument geschrieben sind, beim Altsaxofon also transponiert. Wie es klingt, steht dann kurz in der Ecke unten links am Zirkel, z. B. „klingend E♭“; beim Zeigen darauf ausführlich.
- **Tonleiter:** Zur gewählten Tonart steht sofort die passende Tonleiter da, Dur oder natürlich Moll. Alle Arten der bisherigen [Tonleiterübung](#tonleitern) stehen in einem einzigen Dropdown in der Mitte des Zirkels, unter dem Grundton: Dur und Moll, Pentatonik und Blues, Jazz und symmetrische, ganz am Schluss alle sieben Kirchentonleitern, auch Ionisch und Äolisch. Im Zirkel steht eine Tonleiter mit kleiner Terz innen, sonst außen.
- **Drei Tabs:** Neben dem Zirkel stehen „Tonleiter“ mit den Stufenakkorden darunter, die Akkorde auf dem Grundton, z. B. „Akkorde auf E♭“, und der „Trainer“, damit nicht alles auf einmal dasteht. Der gewählte Tab ist beim nächsten Start wieder da. Zugeklappt ist nur die Navigation zu sehen: zurück, Tonart, vorwärts und etwas abgesetzt Zufall.
- **Darstellung der Tonleiter:** ein Notensystem mit Vorzeichnung im Schlüssel des Instruments, darunter die Tonnamen. Der Wiedergabeknopf daneben fragt, ob sie aufwärts oder abwärts klingen soll; abwärts kommen dieselben Töne wie in den Noten, nur Moll melodisch klingt dann klassisch wie Moll natürlich. Jeder Ton beendet den vorigen, damit sie nicht ineinander klingen. Solange sie klingt, hält der Knopf sie an; wechselt die Tonart oder der Tab, hört sie auf.
- **Stufenakkorde:** unter der Tonleiter die leitereigenen Dreiklänge auf allen sieben Stufen, zusammen in einem Notensystem mit derselben Vorzeichnung, jeder genau unter dem Ton seiner Stufe. Unter jedem steht ein Knopf zum Anhören, darüber als Text das Akkordsymbol in der üblichen Schreibweise der App und die Stufe als römische Zahl: groß bei Dur, klein bei Moll, mit ° vermindert, mit + übermäßig. Sie kommen aus der gewählten Tonleiter, z. B. bei Moll harmonisch mit Dur auf der fünften Stufe. Hat die Tonleiter nicht auf jedem Stammton genau einen Ton (Pentatonik, Blues, Bebop, symmetrische), kommen sie aus der Tonart dazu, und das steht darüber; dann stehen sie gleichmäßig verteilt.
- **Akkorde auf dem Grundton:** zwölf typische, die wichtigsten zuerst: Dur, Moll, 7, maj7, m7, 6, m6, sus4, dim, m7♭5, dim7 und aug, immer mit vier Tönen: Dreiklänge wiederholen oben den Grundton.
- **Akkorde anhören:** Jeder Akkord steht mit Symbol, Noten und darunter den Tonnamen da (C7: C E G B). Ein Wiedergabeknopf daneben fragt beim Antippen, ob er zusammen, aufwärts oder abwärts klingen soll.
- **Tonleitertrainer:** Im eigenen Tab übt man die Tonleiter der gewählten Tonart: Sie steht auf und ab in Noten da, im Schlüssel des Instruments. Solange der Tab offen ist, läuft er mit dem Metronom mit.
  - **Einstellen** lassen sich über den Noten in drei Dropdowns Bewegung (schrittweise, jeder Ton zwei- oder viermal, Terzen, Quarten, Vierergruppen, Drei- und Vierklänge), Umfang (eine oder zwei Oktaven, zwei nur, wenn sie in den Tonumfang passen) und Rhythmus in Stufen, ab Werk ohne Rhythmus, also in Vierteln. Bei Moll melodisch kommt ein viertes dazu, wie es abwärts geht: klassisch wie Moll natürlich (ab Werk) oder wie aufwärts. Umfang und Rhythmus gibt es nur bei „Schrittweise“, nicht bei Tonwiederholungen, Intervallen und Akkorden: Beides zusammen wäre zu schwer, um dabei voranzukommen. Alles bleibt gespeichert. Mit Rhythmus gibt es einen Knopf für einen neuen; auch eine andere Tonart bringt einen neuen.
  - **Mit dem Metronom:** Läuft es, läuft der Trainer im selben Tempo mit und hinterlegt in den Noten, welche gerade dran ist, auch bei Pausen; am Ende beginnt die Tonleiter von vorn. Er beginnt immer mit einer Eins, auch wenn man mittendrin die Tonart wechselt. Die Rhythmen stehen im 4/4-Takt; bei einem anderen Takt läuft er nach den Zählzeiten weiter. Fällt beim Metronom ein Schlag aus, ist auch hier nichts hinterlegt. Passt nicht alles ins Bild, scrollen nur die Noten, und die Zeile kommt herein, die dran ist; Zirkel und Einstellungen bleiben stehen. Ein Knopf vergrößert die Noten auf die ganze Karte: Zirkel und Tabs sind dann ausgeblendet, die Einstellungen bleiben, und davor steht die Navigation wie im zugeklappten Werkzeug: zurück, Tonart, vorwärts, Zufall. Die Noten stehen immer in höchstens zwei Zeilen, eine aufwärts und eine abwärts, und sind bei jeder Tonleiter gleich groß. Lange Tonleitern rücken enger zusammen; wo die Noten sich sonst berührten, scrollen sie seitlich mit. Ohne Metronom stehen die Noten einfach da, und man spielt frei. Einen eigenen Startknopf hat er nicht.
  - **Tonart wechseln:** nur von Hand, im Zirkel oder über die Knöpfe. Von selbst wechselt sie nie.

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
5. Grundton-Generator
6. Übungen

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
- **Bedienung:** Die Wellenform geht über die ganze Breite, darunter die Abschnittsleiste, darunter Position und Länge. Darunter stehen links „zum Anfang“ und Abspielen/Pause, daneben der Loop und der Knopf für Übemarker: Er zeigt ein Fähnchen und setzt einen Marker; ist ein Marker gewählt, zeigt er das Fähnchen mit ✕ und löscht ihn. Links vor Wellenform und Abschnittsleiste steht über beide ein schmaler, eckiger Knopf ohne Beschriftung, der das ganze Stück wählt. Springen um 5 Sekunden geht mit den Pfeiltasten. Rechts neben den Knöpfen, in schmalen Fenstern darunter, stehen Tempo und Lautstärke untereinander, beschriftet, je mit einem Regler mit Knöpfen − und + (1 % bzw. 0,5 dB pro Tipp, gehalten wiederholt sich der Schritt) und dem Wert daneben.
- **Später, zuschaltbar:** Übemarker rasten beim Setzen und Ziehen an einem nahen Anschlag ein (Transienten). Das ist eine bequeme Option, die man in den Einstellungen einschaltet; sie ist nicht Standard, weil die Erkennung an dichten Stellen mit viel Schlagzeug, Bass und Begleitung oft danebenliegt.
- **Touch und Lesbarkeit:** Alle Knöpfe sind mindestens 44 Einheiten groß, Werte und Zeiten groß genug, um sie aus etwas Abstand zu lesen.
- **Ohne Ausgabegerät:** Die App startet trotzdem und läuft ohne Ton; die Statusleiste weist darauf hin. Die Statusleiste zeigt sonst das Ausgabegerät und, nur im Entwickler-Modus und nur wenn es welche gab, die Zahl der verspäteten Audio-Callbacks.

### Übeabschnitte

Wer übt, nimmt sich selten das ganze Stück auf einmal vor, sondern einzelne Stellen: einen Chorus, einen Turnaround, eine schwierige Passage. Dafür teilt man das Stück mit Übemarkern in Übeabschnitte, wie mit Lesezeichen. Das ist bewusst keine Schnittansicht wie in einer DAW: Es geht nur darum, den Übefokus auf einen Abschnitt zu legen.

- **Marker setzen:** Ein Knopf (`Einfg`) setzt einen Übemarker an der Stelle, die gerade zu hören ist, beim Abspielen ebenso wie angehalten. Ein Doppelklick oder Doppeltipp in die Wellenform setzt einen genau an dieser Stelle. Ein Marker teilt das Stück in zwei Abschnitte (Anfang → Marker → Ende), jeder weitere Marker teilt den Abschnitt, in dem er liegt.
- **Abschnittsleiste:** Unter der Wellenform liegt eine Leiste genau so breit wie sie, damit Griffe und Markerstriche übereinander stehen, und mindestens so hoch wie ein Knopf. Sie zeigt die Abschnitte in verschiedenen Farben, reihum aus der Palette von Okabe und Ito, die auch bei Farbenblindheit gut zu unterscheiden ist. Die Reihenfolge wechselt zwischen kühlen und warmen Tönen, damit benachbarte Abschnitte möglichst weit auseinanderliegen. Die Griffe der Marker sitzen in dieser Leiste. Der gewählte Griff ist größer, aber nicht anders gefärbt, denn jede Farbe könnte auch die eines Abschnitts sein. So kommen sich die Gesten nicht in die Quere: Ein Tipp in die Wellenform springt an die Stelle, in der Leiste wählt und verschiebt man. Die Leiste ist zweigeteilt: In der oberen Hälfte wählt ein Tipp immer den Abschnitt genau an dieser Stelle, auch wenn er nur wenige Takte lang ist; gerade am Anfang der Arbeit an einem Stück sind solche kurzen Abschnitte wichtig. Die Griffe sitzen in der unteren Hälfte und lassen sich nur dort greifen, dafür großzügig.
- **Auswählen:** Ein Tipp auf einen Abschnitt in der Leiste wählt ihn aus. Der schmale Knopf links vor Wellenform und Leiste wählt wieder das ganze Stück (hervorgehoben, solange es gewählt ist; ohne Beschriftung, erklärt in der Bedienungsanleitung), ebenso ein zweiter Tipp auf den schon gewählten Abschnitt. `Bild↑` und `Bild↓` gehen die Abschnitte durch, „ganzes Stück“ steht dabei vor dem ersten.
- **Darstellung:** Die Wellenform zeigt immer das ganze Stück, eingefärbt wie die Abschnitte. Der gewählte Abschnitt ist voll zu sehen, die anderen sind gedimmt. So sieht man immer, wo im Stück man gerade übt.
- **Steuerung bezieht sich auf die Auswahl:** Ist ein Abschnitt gewählt, beginnt Abspielen an seinem Anfang, wenn die Position außerhalb liegt. Wählt man einen Abschnitt, während die Position außerhalb liegt, springt sie an seinen Anfang, beim Abspielen ebenso wie angehalten. Tippt man beim Abspielen in die Wellenform außerhalb der Auswahl, geht es an ihrem Anfang weiter; angehalten springt die Position dorthin, wo man tippt. An seinem Ende hält die Wiedergabe an, mit Loop geht es nahtlos an seinem Anfang weiter. „Zum Anfang“ (`Pos1`) springt an den Anfang der Auswahl, die Pfeiltasten springen nur innerhalb der Auswahl.
- **Zeiten:** Position und Länge beziehen sich immer auf das ganze Stück, auch wenn ein Abschnitt gewählt ist.
- **Marker verschieben:** Man zieht den Griff mit Maus oder Finger. Dabei wird die Wellenform automatisch zur Lupe: Sie zeigt einen festen Ausschnitt von 3 s um den Marker, in dem Anschläge einzeln zu sehen sind, alle Abschnitte in voller Farbe, auch die nicht gewählten. Der Marker steht darin an derselben Stelle wie im ganzen Stück, also direkt unter Maus oder Finger, und wandert beim Ziehen mit; am Anfang und Ende des Stücks rückt der Ausschnitt entsprechend zur Seite. Solange sie offen ist, wirkt die Bewegung fein: Die ganze Breite der Leiste entspricht der Breite der Lupe, ein Pixel also wenigen Millisekunden statt fast einer Zehntelsekunde, und der Marker in der Lupe bleibt unter dem Finger. Zieht man über den Rand der Leiste hinaus, wandert der Marker weiter und die Lupe scrollt mit, je weiter draußen, desto schneller (höchstens 3 s pro Sekunde). Die Lupe zeigt die Stelle des Markers auf die Millisekunde. Beim Loslassen schließt sich die Lupe.
- **Marker löschen:** Ein Tipp auf einen Griff wählt den Marker und dazu den Abschnitt, der an ihm beginnt (ein Marker ist immer der Anfang eines Abschnitts, der am nächsten Marker oder am Ende des Stücks endet). Ebenso beim Verschieben. Solange der Marker gewählt ist, wird aus dem Knopf „Übemarker setzen“ der Knopf „Marker löschen“, ein Fähnchen mit ✕ (`Entf`). Ein zweiter Tipp auf den Griff hebt die Wahl wieder auf. Die beiden Abschnitte daneben werden zu einem.
- **Gespeichert:** Marker, gewählter Abschnitt und Loop stehen pro Audiodatei in der Sidecar-Datei. Öffnet man die Datei wieder, ist alles wie beim letzten Mal.
- **Später: Namen für Abschnitte,** z. B. „Intro“ oder „Chorus“, damit man sie besser unterscheidet. Beim Löschen eines Markers fragt die App dann, ob der verschmolzene Abschnitt den Namen von links, von rechts oder einen neuen bekommt.

### Tonart und Tempo

Zu jedem Stück zeigt der Player Tonart und Tempo, z. B. „G-Dur · 132 BPM“. Wer mitspielen will, weiß so sofort, worauf er sich einstellt; das [Transponieren](#transponieren) baut darauf auf.

- **Woher:** Stehen Tonart oder Tempo im Dateinamen (`in Eb`, `100bpm`, siehe [Stücke und Gruppierung](#stücke-und-gruppierung)), gilt das. Sonst bestimmt die App beides aus der Aufnahme, im Hintergrund, sobald man das Stück öffnet; die Wiedergabe wartet nicht darauf.
  - Nennt der Name eine Tonart und dahinter eine Stimmung (`C Dur 100 Eb`), ist die Tonart für Instrumente in Es geschrieben; der Player zeigt die klingende, hier Es-Dur. Bei `Alto` oder `Tenor` ist das nicht eindeutig, dann gilt die Erkennung, ebenso bei `in B` (deutsch B♭, englisch H).
- **Tonart:** Die App misst über das ganze Stück, wie stark jeder der zwölf Töne vorkommt, und vergleicht das mit typischen Verteilungen für Dur und Moll. Die häufigsten Verwechslungen sind die Paralleltonart (G-Dur und e-Moll) und die Quinte. Wie sicher sie ist, kann die App schlecht einschätzen; deshalb steht immer nur eine Tonart da, und die zweite Möglichkeit in der Auswahl gleich neben dem Quintenzirkel. So ist die richtige meist mit zwei Tipps gesetzt. Stücke mit vielen Tonartwechseln, etwa im Jazz, bekommen die Tonart, die am meisten Zeit hat.
- **Tempo:** aus dem Abstand der Anschläge, als ganze BPM. Typischer Fehler ist das halbe oder doppelte Tempo; deshalb stehen das halbe und das doppelte direkt in der Auswahl. Für frei gespielte Stücke ohne festen Puls zeigt die App kein Tempo.
- **Stimmung:** Liegt die ganze Aufnahme merklich neben dem Kammerton (ab etwa 10 Cent), steht das dabei, z. B. „+20 Cent“. Bezugspunkt ist der Kammerton, der am Stimmgerät eingestellt ist. Dann weiß man, warum das eigene Instrument nicht passt, und kann es danach stimmen oder die Aufnahme [ausgleichen](#transponieren).
- **Transponierende Instrumente:** Ist am [Stimmgerät](#transponierende-instrumente) eine transponierende Stimmung gewählt, steht zuerst die Tonart, wie das Instrument sie liest, dahinter die klingende: „A-Dur · klingend C-Dur“.
- **Korrigieren:** Ein Tipp auf Tonart oder Tempo öffnet eine kleine Auswahl (Tonart unter „Tonart korrigieren“ im [Quintenzirkel](#transponieren) mit der zweiten Möglichkeit daneben; gemeint ist die klingende Tonart der Aufnahme, Tempo per Eingabe, ± oder Tap-Tempo wie beim Metronom). Die Korrektur steht in der Sidecar-Datei und gilt dann statt der Erkennung.
- **Gespeichert:** Was die App erkannt hat, liegt im Cache, nicht in der Sidecar-Datei; so entsteht durch bloßes Öffnen keine Datei. Nur eine Korrektur von Hand landet in der Sidecar-Datei.
- **Ehrlich als Vorschlag:** Erkanntes ist etwas blasser dargestellt als Angaben aus dem Namen oder von Hand; so sieht man, worauf man sich verlassen kann.

### Transponieren

Der Player verschiebt ein Stück in eine andere Tonart, ohne das Tempo zu ändern, z. B. damit es zum eigenen Instrument oder zur eigenen Stimmlage passt.

- **In eine Tonart:** Ein Tipp auf die Tonart öffnet unter „Spielen in …“ den Quintenzirkel: außen Dur mit der Zahl der Vorzeichen, innen die Paralleltonarten in Moll, in der Mitte die gewählte Tonart. Zur Wahl steht nur das Tongeschlecht des Stücks, das andere ist blass. Bei transponierenden Instrumenten wählt man die Tonart, die man liest; die klingende steht in der Mitte dabei. Die App nimmt den kürzeren Weg, höchstens sechs Halbtöne, beim Tritonus nach unten.
- **Zurück:** Solange transponiert ist, ist die Tonart der Aufnahme im Quintenzirkel umrandet, und „Wie aufgenommen“ führt zu ihr zurück.
- **Anzeige:** Neben dem Dateinamen steht die Tonart, in der das Stück gerade spielt.
- **Ohne Tonart:** Hat die App keine erkannt, wählt man sie zuerst unter „Tonart korrigieren“; danach lässt sich das Stück transponieren.
- **Feinstimmung:** Liegt die Aufnahme neben dem Kammerton, ist die Anzeige „+20 Cent“ zugleich ein Schalter: Er gleicht die Abweichung aus, zusätzlich zum Transponieren, und ist hervorgehoben, solange er an ist.
- **Gespeichert:** pro Audiodatei in der Sidecar-Datei.
- **Grenze:** Je weiter man verschiebt, desto mehr verändert sich der Klang, vor allem bei Stimmen.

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
- **Musikordner verwalten:** Am Ende der Liste steht eine Zeile „Musikordner hinzufügen“, daneben ein Knopf, der den Baum neu einliest. So stehen beide bei der Bibliothek und nicht in der Reiterzeile. Ein neuer Musikordner erscheint gleich aufgeklappt. Beim ersten Start steht dort stattdessen ein Hinweis mit dem Knopf „Musikordner wählen“. Entfernen lassen sich Musikordner über einen Knopf an ihrer Zeile im Baum und in den Einstellungen.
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
  - falls von Hand korrigiert: die Liste der Dateien, die zum Stück gehören, sowie Tonart und Tempo
  - künftig: Notizen zu den Noten
- **Anlage:** erst bei der ersten Änderung, nicht schon beim Öffnen. Ordner mit Stücken, die man nur angehört hat, bleiben sauber.

### App-Einstellungen

Die App speichert zwei Arten von Daten getrennt:

- **Einstellungen:** alles, was der Nutzer einstellt, z. B. Timerdauer, letzte und benannte Metronom-Einstellungen, Kammerton
- **Gerätespezifisches Gedächtnis:** was nur auf diesem Rechner Sinn ergibt, z. B. die Musikordner, was in der Bibliothek aufgeklappt und gewählt war, Breite der Bibliothek, Lage des Fensters, das Eingabegerät des Stimmgeräts und der gewählte Speicherort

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

## Zukünftige Funktion: Begleitung

Für nach 0.1.0. Man gibt die Akkordfolge eines Stücks ein, wählt einen Stil, und die App spielt eine Rhythmusgruppe dazu: Schlagzeug, Bass und Klavier. So kann man auch Stücke üben, zu denen es kein Playalong gibt, in jedem Tempo und jeder Tonart.

- **Akkordfolge:** Takte mit Akkordsymbolen in der eingestellten [Schreibweise](#akkordsymbole), ein oder zwei Akkorde pro Takt, auch mehr. Dazu die Form: Teile wie A und B, Wiederholungen, Schlusstakte (Volta), Coda. Die Eingabe soll schnell gehen: tippen wie „Gm7 C7 | Fmaj7 |“, mit Vorschlägen beim Schreiben.
- **Darstellung:** die Akkordfolge als übersichtliches Blatt mit vier Takten pro Zeile. Beim Spielen läuft eine Markierung mit; ein Tipp auf einen Takt springt dorthin.
- **Stile:** z. B. Swing, Ballade, Bossa Nova, Latin, Funk, Rock, Pop, Walzer. Jeder Stil legt fest, wie Schlagzeug, Bass und Klavier spielen: Muster fürs Schlagzeug, für den Bass eine Linie aus Akkord- und Durchgangstönen (beim Swing ein Walking Bass), fürs Klavier Voicings im Rhythmus des Stils. Kleine Abweichungen in Timing und Stärke, damit es nicht mechanisch klingt.
- **Üben damit:** Tempo, Tonart (transponieren in alle zwölf), Wiederholungen der ganzen Form, Einzählen, einzelne Instrumente stumm oder leiser (z. B. ohne Klavier, wenn man selbst Klavier spielt). Übeabschnitte und Loop wie im Player.
- **Klang:** über die eigene Audio-Engine mit frei lizenzierten Klängen, wahlweise über MIDI an ein angeschlossenes E-Piano oder Keyboard.
- **Gespeichert:** eine Datei pro Stück im Musikordner, als JSON wie die Sidecar-Dateien, damit man sie mitnehmen und weitergeben kann. Mitgeliefert werden keine Stücke; die Akkordfolgen gibt man selbst ein.
- **Zusammen mit den Übungen:** Die Akkordfolge eines Stücks kann später auch Aufgaben liefern, z. B. die Akkordtöne der Reihe nach.
- **Zu klären:** der Klangerzeuger (z. B. ein SoundFont-Synthesizer in C#, ohne Speicheranlage auf dem Audio-Thread) und frei lizenzierte Klänge für Schlagzeug, Bass und Klavier, in einem eigenen Prüfpunkt.

## Zukünftige Funktion: Melodie heraushören

Für nach 0.1.0. Die App schreibt die Melodie eines Themas aus einer Aufnahme in Noten, als Entwurf zum Lernen und Korrigieren. Heraushören bleibt eine wichtige Übung; die App hilft, wenn man nicht weiterkommt oder schnell an ein Thema will, zu dem es keine Noten gibt.

- **Welche Stelle:** Man wählt das Thema als [Übeabschnitt](#übeabschnitte) und tippt auf „Melodie heraushören“. Analysiert wird nur dieser Abschnitt, im Hintergrund; das Üben geht währenddessen weiter.
- **Ergebnis:** die Melodie in Noten, mit derselben Notendarstellung wie bei den Tonleitern, transponiert für das gewählte Instrument ([Stimmgerät](#transponierende-instrumente)). Takt und Tempo kommen aus der [Erkennung](#tonart-und-tempo), die Schreibweise der Vorzeichen aus der Tonart (B♭ statt A♯).
- **Ehrlich als Entwurf:** Unsichere Noten sind blasser dargestellt. Am besten klappt es mit einer Melodie, die klar vorne liegt (Gesang, Saxofon, Trompete); bei dichten Arrangements oder Klavier solo wird es ungenau.
- **Korrigieren:** Ein Tipp auf eine Note spielt sie und die Aufnahme an dieser Stelle; Tonhöhe und Länge lassen sich ändern, Noten löschen und einfügen. Ein Notensatzprogramm wird es nicht: nur so viel, wie man für ein Thema braucht.
- **Üben damit:** Die Aufnahme läuft mit, die gerade klingende Note ist markiert; mit dem Tempo des Players lässt sich das Thema langsam mitlesen.
- **Gespeichert:** in der Sidecar-Datei des Stücks, beim Übeabschnitt. Weitergabe als MusicXML, damit man das Thema in anderen Programmen weiterverwenden kann.
- **Zu klären** in einem eigenen Prüfpunkt mit echten Stücken: ein selbst gebautes, klassisches Verfahren (die stärkste Tonhöhe samt Obertönen in jedem Moment suchen und über die Zeit verfolgen) gegen ein trainiertes Modell zur Notenerkennung über ONNX Runtime, wahlweise mit vorheriger Trennung der Instrumente. Kriterien: Trefferquote, Rechenzeit auf einem normalen Rechner, Größe des Pakets und Lizenz (nur freie, mit MIT verträgliche Lizenzen).

## Schritt 2: Übetimer

Ein einfacher Countdown-Timer. Er ist komplett unabhängig vom Audioplayer und wird nur von Hand bedient.

### Leitgedanke: kein Stress

Der Timer soll beim Üben begleiten, nicht antreiben.

- Es gibt keine Sekunden, weder beim Einstellen noch in der Anzeige. Ausnahme sind die letzten 30 Sekunden.
- Der Timer ist **ab Werk still** und zeigt seinen Zustand nur über Farben. Wer möchte, schaltet in den Einstellungen einen Klang für das Ende ein.

### Funktionsumfang

- **Einstellen:** die Dauer in ganzen Minuten, von 1 bis 60
- **Standarddauer:** beim ersten Start 10 Minuten, danach die zuletzt gesetzten Minuten. Sie wird in den App-Einstellungen gespeichert.
- **Voreinstellungen:** 5, 10, 15, 20 und 30 Minuten als Knöpfe über dem Regler (− und +, 1 Minute pro Tipp).
- **Dauer ändern:** jederzeit, auch während der Timer läuft. Der Regler in den aufgeklappten Einstellungen zeigt die aktuellen Minuten (wie der Balken, aufgerundet); eine Änderung gilt sofort, ohne Rückfrage. Der Timer läuft von dort aus weiter, ein pausierter bleibt pausiert, ein abgelaufener steht wieder bereit. So lässt er sich beliebig verkürzen oder verlängern. Die gesetzten Minuten gelten auch für den nächsten Start und werden gespeichert. `Umschalt+↑/↓` ändert um eine Minute, genauso.
- **Ablauf:** Der Balken leert sich stufenlos, ohne sichtbare Sprünge, wie der Sand einer Sanduhr.
- **Bedienung:** ein Knopf mit Symbol: ▶ startet den Timer oder setzt ihn nach einer Pause fort, ⏸ hält ihn an. Ist er abgelaufen, zeigt der Knopf ↻ und startet ihn mit der zuletzt eingestellten Dauer neu.
- **Anzeige:** die verbleibenden Minuten, immer aufgerundet. Direkt nach dem Start von 25 Minuten steht also weiter „25“. In den letzten 30 Sekunden wird in 10-Sekunden-Schritten angezeigt: 30, 20, 10.
- **Ende:** Wie bei einer Sanduhr ist der Timer bei 0 abgelaufen und bleibt stehen, bis man ihn neu startet. Es gibt kein Weiterzählen. Im Balken steht dann „fertig“.
- **Klang am Ende:** abschaltbar, ab Werk aus. Zur Wahl stehen Wecker, Gong (ein Türgong, „Bim, bam“ in fallender Quinte), Glocke oder eine eigene Audiodatei (höchstens 30 Sekunden davon), dazu eine eigene Lautstärke und ein Knopf zum Anhören. Er klingt einmal und verstummt, sobald man den Timer neu startet. Lässt sich die eigene Datei nicht lesen, klingt der Gong. Das Mikrofon der Übungen hört weg, solange er klingt.
- **Klang pro Instrument:** Ein Häkchen ganz oben in der Gruppe legt fest, ob die Einstellungen des Klangs für alle Instrumente gelten (ab Werk) oder jedes seine eigenen hat. Beim Umschalten geht nichts verloren: Die gemeinsamen und die eigenen Einstellungen bleiben nebeneinander gespeichert. Ein Instrument ohne eigene übernimmt zunächst die gemeinsamen.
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

### Im Werkzeugbereich

Siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche). Auf seiner Karte (Symbol: Sanduhr) zeigt der Timer einen Balken über die Breite der Karte in der Farbe des Zustands, der sich wie eine Sanduhr leert, mit den verbleibenden Minuten darin (in den letzten 30 Sekunden „30 s“, „20 s“, „10 s“), und daneben ▶/⏸ (abgelaufen ↻). Ein Tipp auf den Balken klappt die Einstellungen auf; dort gibt es die Minuten (Voreinstellungen und Regler).

## Schritt 3: Metronom

### Funktionsumfang

- **Tempo:** 30 bis 250 BPM, einstellbar per Regler, per direkter Eingabe und per Tap-Tempo
- **Tap-Tempo:** Man tippt im Takt auf einen großen Knopf ganz unten in den Einstellungen oder drückt `Enter`, auch bei zugeklappten Einstellungen. Ab dem zweiten Tipp gilt das Tempo: der Mittelwert der Abstände der letzten bis zu 6 Tipps, auf ganze BPM gerundet. Nach mehr als 2,5 s Pause beginnt das Tippen von vorn (etwas länger als der Abstand bei 30 BPM). Läuft das Metronom, gilt das neue Tempo wie jede Tempoänderung ab dem letzten Schlag; die Eins wird nicht auf den Tipp gelegt.
- **Italienische Tempobezeichnung:** Zu den BPM steht die passende Bezeichnung, in der Werkzeugleiste klein unter den BPM, in den Einstellungen neben der Überschrift „Tempo“. Die Grenzen schwanken zwischen Quellen; die App nimmt eine gängige Einteilung ohne Überschneidungen: Grave unter 40, Largo ab 40, Larghetto ab 60, Adagio ab 66, Andante ab 76, Moderato ab 108, Allegro ab 120, Vivace ab 156, Presto ab 176, Prestissimo ab 200 BPM. Die Namen sind in jeder Sprache italienisch.
- **Tempotrainer:** Ein Automatikmodus erhöht das Tempo schrittweise, standardmäßig alle 4 Takte um 4 BPM. Unter „Erweitert“ schaltet „Tempotrainer“ ihn ein, darunter steht „alle [−] 4 [+] Takte um [−] 4 [+] BPM schneller“ (1 bis 32 Takte, 1 bis 20 BPM). Solange das Metronom läuft, steigt das Tempo nach jeweils so vielen vollen Takten auf der Eins, höchstens bis 250 BPM. Start und Einschalten beginnen die Zählung neu. Das erreichte Tempo bleibt stehen, so sieht man, wie weit man gekommen ist. Ein- und Ausschalten und beide Werte werden gespeichert.
- **Schläge pro Takt:** 1 bis 16, einstellbar mit − und +; der erste Schlag ist betont. Daneben schaltet „Ersten Schlag betonen“ die Betonung ab und wieder an (Standard an); ohne sie klingt die Eins wie die anderen Schläge, und die Schlaganzeige hebt sie nicht hervor.
- **Betonung:** Jeder Schlag ist entweder betont, normal oder stumm. Antippen schaltet um. Standardmäßig ist die Eins betont.
- **Unterteilungen:** ein Regler unter den Schlägen pro Takt, wie Tempo und Lautstärke mit − und +, von 1 bis 6 Klicks pro Schlag: 1 ohne Unterteilung, 2 Achtel, 3 Triolen, 4 Sechzehntel, 5 Quintolen, 6 Sextolen. Daneben steht der Name, z. B. „Triolen“. Die Unterteilung hat einen eigenen Klick, höher, kürzer und leiser als der Schlag. Die Klicks liegen gleichmäßig zwischen den Schlägen, gerechnet vom letzten Schlag aus; ändert sich das Tempo, folgen sie ab da dem neuen Abstand. Die Schlaganzeige zeigt nur die Schläge.
- **Swing:** Unter „Erweitert“ steht ein Schalter „Swing“ mit einem Regler darunter; er wirkt nur bei Achteln oder Sechzehnteln, sonst steht dort ein Hinweis. Ist er aus, sind die Unterteilungen gerade. Ist er an, verschiebt der Regler die Offbeats, von 50 % (gerade) über 67 % (triolisch) bis 75 % (punktiert): bei Achteln die zweite Achtel jedes Schlags, bei Sechzehnteln die zweite Sechzehntel jeder Achtel. Beim ersten Einschalten steht er auf 60 %, etwas weniger als triolisch: ein sanfter Swing wie bei Duke Ellington oder Count Basie. Ein Tipp auf den Wert setzt ihn auf 60 % zurück. Schalter und Stärke werden gespeichert.
- **Zufällig stumm** (englisch „Random mute“, wie in anderen Metronomen): Auf Wunsch schaltet das Metronom zufällig Schläge stumm, damit man den Takt selbst hält und merkt, ob man beim nächsten Klick noch richtig liegt. Ein Häkchen schaltet es ein, daneben steht, wie viele Schläge im Schnitt ausfallen: 5 bis 90 % in Schritten von 5, ab Werk 20 %.
  - **Was ausfällt:** immer der ganze Schlag samt Unterteilung, sonst hielte die den Takt. Jeder Schlag wird für sich ausgelost, auch die betonte Eins; bei hohen Werten entstehen so auch längere Pausen.
  - **Anfang:** Der erste Takt nach dem Start ist immer vollständig (mindestens zwei Schläge), damit man das Tempo hat.
  - **Schlaganzeige:** Ein ausgefallener Schlag leuchtet nicht auf. Die Zählung läuft weiter, auch die des Tempotrainers.
  - **Gespeichert** werden Häkchen und Wert, pro Instrument wie die übrigen Einstellungen.
- **Klänge:** sieben mitgelieferte Klangsets, jedes mit einem Klang für Betonung, Schlag und Unterteilung: Klick (elektronisch, wie bisher), Holzblock (trocken und warm, setzt sich gut gegen Bläser durch), Claves (hell und sehr präzise), Cowbell (metallisch, durchdringend, mit langem Nachklang), Hi-Hat (geschlossen, die Betonung etwas offener), Piep (ein reiner Ton) und Mechanisch (das klappernde Tick-Tack eines Pendelmetronoms, die Eins mit Glöckchen). Lange Klänge klingen unter dem nächsten Klick aus, statt abgeschnitten zu werden; Stopp blendet in 5 ms aus. Alle sind in der App synthetisiert, ohne Dateien und ohne Lizenzfragen, und gleich laut angelegt, sodass der Lautstärkeregler bei jedem Set gleich wirkt. Gewählt wird unter „Erweitert“ mit einem Regler, daneben steht der Name; beim Wechsel spielt ein Probeklick (Betonung, Unterteilung, Schlag), solange das Metronom steht. Zusätzlich gibt es an achter Stelle „Eigene“: Darunter wählt man je eine Audiodatei für Betonung, Schlag und Unterteilung, in allen Formaten, die der Player kann. Die App mischt sie zu Mono, nimmt höchstens die ersten 2 Sekunden und gleicht die Lautstärke wie bei den mitgelieferten Klängen an. Wo keine Datei gewählt ist oder sie sich nicht lesen lässt (z. B. auf einem anderen Rechner), klingt der Klick; die App sagt das dazu. ✕ nimmt eine Datei wieder heraus.
- **Lautstärke:** Betonte Schläge, normale Schläge und Unterteilungen haben je eine eigene Lautstärke, eingestellt in einem Regler mit drei Knöpfen auf einer gemeinsamen Skala von −30 bis +10 dB: hellgrau die Unterteilung, in Textfarbe die Schläge, in Akzentfarbe die Betonung; die Größe unterscheidet sich nur leicht. Die drei Klänge sind gleich laut angelegt, sodass die Lage der Knöpfe zeigt, wie laut die Klicks wirklich sind. Ab Werk: Betonung +4 dB, Schläge 0 dB, Unterteilung −6 dB. Die Knöpfe überholen sich nicht (Unterteilung ≤ Schlag ≤ Betonung); liegen sie aufeinander, entscheidet die Zugrichtung, welcher sich bewegt. Ohne Unterteilung bzw. ohne Betonung ist der zugehörige Knopf blass. Darunter stehen die drei Werte, daneben setzt „Standard“ alle drei zurück. Alle drei sind unabhängig von der Lautstärke des Audioplayers.
- **Unabhängig vom Player:** Das Metronom hat ein eigenes Tempo und einen eigenen Start/Stopp. Es läuft nicht synchron zum Stück. Eine Kopplung kann später kommen.
- **Ändern während des Laufs:** Ein neues Tempo gilt ab dem letzten Schlag, der nächste kommt also im neuen Abstand. Liegt dieser Zeitpunkt schon zurück, kommt er sofort. Die Zählung im Takt läuft weiter. Werden die Schläge pro Takt weniger und passt der nächste Schlag nicht mehr hinein, beginnt ein neuer Takt mit der Eins. Start beginnt immer mit der Eins.
- **Bezug der BPM:** Jeder Schlag ist ein Klick; das Tempo zählt die Schläge pro Minute. Eingestellt werden nur die Schläge pro Takt (1 bis 16), der erste ist automatisch betont. Einen Nenner wie in 6/8 gibt es nicht; die Schlaganzeige zeigt, wie viele Schläge ein Takt hat. Eine Zählung in Gruppen (z. B. 6/8 in zwei) kann später mit den Unterteilungen kommen.
- **Tempo-Voreinstellungen:** 40 bis 200 BPM in Zwanzigern (40, 60, 80 … 200) als Knöpfe über dem Tempo-Regler, gleichmäßig über die ganze Breite verteilt; die gewählte ist markiert. − und + am Tempo-Regler gehen in Schritten von 4 BPM (im Raster 32, 36 … 120, 124 …); Ziehen und das Eingabefeld bleiben auf 1 BPM genau.
- **Einstellungen:** zweispaltig, damit sie ohne Scrollen auf den Bildschirm passen, mit sanften Trennstrichen. Oben das Wichtigste: links Schläge pro Takt (− und +, daneben „Ersten Schlag betonen“), Unterteilung und Lautstärke (der Regler mit drei Knöpfen); rechts das Tempo (die italienische Bezeichnung, die Voreinstellungen, darunter der Regler mit − und + wie im Player, 4 BPM pro Tipp, und daneben ein Feld zur direkten Eingabe) und darunter der große Knopf für Tap-Tempo. Darunter klappt „Erweitert“ den Rest auf: links Swing (nur bei Achteln und Sechzehnteln, sonst ein Hinweis) und Tempotrainer, rechts Klang mit den eigenen Dateien. Ob „Erweitert“ offen ist, merkt sich die App. Ein Tipp auf ▶/⏸ im Werkzeugbereich klappt die Einstellungen zu und startet bzw. stoppt das Metronom.

### Speichern

- **Letzte Einstellung:** Tempo, Schläge pro Takt, Betonung, Unterteilung, Klang und die drei Lautstärken werden in den [App-Einstellungen](#app-einstellungen) gespeichert. Beim nächsten Start sind sie wieder da. Ob das Metronom lief, wird nicht gemerkt; nach dem Start der App steht es.
- **Benannte Einstellungen:** Zusätzlich kann man Einstellungen unter einem Namen speichern, z. B. „Etüde 7/8, 92 BPM“, und später wieder aufrufen. Auch sie liegen in den App-Einstellungen, weil sie nicht an ein Stück gebunden sind.

### Schlaganzeige

Eine Reihe Punkte zeigt die Schläge des Takts, ein Punkt pro Schlag. Der aktuelle Schlag leuchtet auf. Betonte, normale und stumme Schläge sehen unterschiedlich aus. Über die Punkte stellt man auch die Betonung ein.

### Im Werkzeugbereich

Siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche). Auf seiner Karte zeigt das Metronom groß das Tempo in BPM, daneben klein die italienische Tempobezeichnung, darunter die Schlaganzeige und rechts Start/Stopp. Wirkt Swing, steht wie in Noten der Zusatz dabei („Allegro · Swing“). Ist der Tempotrainer an, tragen Start und Pause einen kleinen Pfeil nach oben, so sieht man auch beim Spielen, dass das Tempo steigt. Ein Tipp auf Tempo oder Schlaganzeige klappt die Einstellungen auf.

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
- **Hinweis:** Bei einer transponierenden Stimmung zeigt ein kleiner Hinweis wie „in B“, dass transponiert wird, auch in der eingeklappten Darstellung.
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
- **Im Werkzeugbereich:** ein einfacher Balken für den aktuellen Pegel
- **Eigene Komponente oder Teil des Stimmgeräts:** Das entscheidet sich beim Entwurf der Oberfläche. Lassen sich Tonhöhe, Pegel und Verlauf nicht leicht erfassbar gemeinsam darstellen, wird die Lautstärkeanzeige eine eigene Komponente. Sie bekommt dann wie alle Werkzeuge einen Platz im Werkzeugbereich, aufgeklappte Einstellungen und eigene Tastenkürzel. Das Eingabegerät teilt sie sich mit dem Stimmgerät.

### Im Werkzeugbereich

Siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche). Auf seiner Karte (Symbol: Stimmgabel) zeigt das Stimmgerät einen Balken über die Breite der Karte mit dem Ton darin, wie er in den Noten des Instruments steht (bei transponierender Stimmung mit dem Hinweis, z. B. „in E♭“), und ein Knopf mit Mikrofon zum Ein- und Ausschalten (Taste `S`). Der Balken wächst von der Mitte nach rechts, wenn der Ton zu hoch ist, und nach links, wenn er zu tief ist; 50 Cent füllen eine Hälfte. Bis 5 Cent Abweichung ist er grün, sonst ruhiges Bernstein. Zwei Striche grenzen diesen grünen Bereich ein, so sieht man auch ohne Farbe, ob der Ton sauber ist; ist er sauber, leuchtet der ganze Bereich zwischen den Strichen grün. Die Anzeige ist geglättet, damit sie ruhig steht. Liegt ein Ton nahe der Grenze zwischen zwei Halbtönen, springt sie nicht hin und her: Ein anderer Ton gilt erst, wenn die Messung mehr als 65 Cent vom angezeigten entfernt ist oder zweimal hintereinander kommt; ein deutlich gespielter neuer Ton erscheint sofort. Endet der Ton, bleibt der letzte stehen, bis ein neuer erkannt oder das Stimmgerät ausgeschaltet wird; nach einer Pause von mehr als 0,4 s springt die Anzeige sofort auf den neuen Ton. Unter dem Balken zeigt ein schmaler Balken den Pegel am Eingang (−60 dBFS bis voll); er steigt sofort und fällt langsam.

- **Mikrofon:** nur offen, solange das Stimmgerät eingeschaltet ist; beim Start der App ist es aus. Lässt sich kein Eingabegerät öffnen, sagt das ein Hinweis.
- **Aufgeklappt** (Tipp auf den Balken) stehen nur die Einstellungen: Stimmung (C, B, E♭, F, A), Kammerton (415 bis 466 Hz mit − und +, ein Tipp auf den Wert setzt auf 440 Hz zurück), Eingabegerät (Standardgerät oder ein bestimmtes) und Vorzeichen (♯ oder ♭). Jede Änderung gilt sofort.
- **Erste Version:** chromatisch mit Balken, Stimmung als Schnellauswahl, Kammerton, Eingabegerät, Vorzeichen. Später: Nadel und Cent als Text in einer größeren Ansicht, eigene Instrumente mit Namen, freie Verschiebung in Halbtönen, Lautstärkeanzeige, Tonbezeichnung unabhängig von der Sprache.

## Schritt 5: Grundton-Generator

Ein Werkzeug für Anfänger: Es wählt den Grundton, in dem man eine Weile übt, z. B. Tonleitern, Akkorde oder ein Lick in allen Tonarten. Das ist dieselbe Arbeit wie im Quintenzirkel, nur ohne feste Reihenfolge, damit man nicht immer mit denselben Tonarten anfängt.

### Leitbild: ein Kartenstapel

- **Karten:** Auf jeder Karte steht ein Ton aus dem Quintenzirkel. Der Stapel wird zu Beginn gemischt.
- **Ziehen:** Man zieht die oberste Karte und übt mit diesem Ton, so lange man will, oft eine Woche. Ist man fertig, zieht man die nächste Karte, bis der Stapel leer ist.
- **Zurück:** Man kommt zu den schon gezogenen Karten dieser und der ganzen vorherigen Runde zurück und von dort in derselben Reihenfolge wieder nach vorn. In der vorherigen Runde steht das bei der Position dabei; neu gemischt wird dadurch nichts.
- **Neu mischen:** Nach der letzten Karte werden beim Weitergehen alle Karten wieder gemischt. Der neue Stapel liegt dann verdeckt da, wie ganz am Anfang: Statt eines Tons sieht man die Rückseite der obersten Karte, aufgeklappt steht „Neu gemischt, noch keine von 12 Karten gezogen“. So merkt man, dass eine Runde zu Ende ist. Erst das nächste Weiter deckt die erste Karte auf. Der Ton, mit dem man gerade fertig ist, liegt dabei nie oben.
- **Übersteht jeden Neustart:** Gezogene Karten und Reihenfolge des Stapels bleiben erhalten, das ist der Sinn der Sache. Sie liegen in den [App-Einstellungen](#app-einstellungen), so geht der Stapel bei einem eigenen Speicherort in der Cloud auch auf einen anderen Rechner mit.

### Funktionsumfang

- **Töne in Tonart-Schreibweise, klingend:** C, G, D, A, E, H, F♯, D♭, A♭, E♭, B, F (nach der gewählten [Tonbezeichnung](#tonbezeichnungen)). Kreuz-Tonarten mit ♯, B-Tonarten mit ♭.
- **F♯ oder G♭:** ein Wahlschalter in den Einstellungen, Standard F♯.
- **Welche Grundtöne im Stapel liegen:** In den Einstellungen steht der Quintenzirkel aus der Auswahl der [Tonart](#schritt-1-audioplayer) mit allen zwölf Tönen zum An- und Abwählen, dazu Schnellwahlen wie „bis 1 Vorzeichen“, „bis 3 Vorzeichen“ und „alle“. Mindestens ein Ton bleibt gewählt. Abgewählte Töne verlassen den Stapel, neu gewählte werden in den restlichen Stapel gemischt; die gezogene Karte bleibt liegen, bis man die nächste zieht.
- **Bewusst nicht dabei:** Dur oder Moll und Akkordtypen. Das Werkzeug liefert nur den Grundton, was man damit übt, entscheidet man selbst.

### Im Werkzeugbereich

Siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche). Die Karte zeigt die gezogene Karte groß mit dem Ton, darunter versetzt der restliche Stapel, der sichtbar dünner wird, und darunter ein kleiner Fortschrittsbalken mit der Angabe, die wievielte Karte von allen gewählten offen liegt (z. B. „3 / 8“). Ein Tipp auf den Stapel oder der Knopf „Nächste Karte“ zieht die nächste (Taste `K`). Beim allerersten Mal liegt noch keine Karte offen, dann steht dort „Karte ziehen“.

### Anfänger und Profis

Der Grundton-Generator in dieser Form ist der Modus für Anfänger. Für Profis kommt später ein Expertenmodus mit eigenem Funktionsumfang dazu. Auch er übersteht jeden Neustart.

## Schritt 6: Übungen

Eine Übung unterstützt bei einer konkreten Aufgabe: Sie stellt eine Aufgabe nach der anderen, abwechslungsreich und ohne dass man sich selbst etwas ausdenken muss. Bei Intervallen und Akkorden hört bzw. liest sie mit und sagt, ob es stimmt.

### Rahmen für alle Übungen

- **Auswahl:** im Reiter „Übungen“ der linken Seite (siehe [Aufbau der Oberfläche](#aufbau-der-oberfläche)): Tonleitern, Intervalle, Akkorde. Die Pfadzeile zeigt die gewählte Übung, z. B. `Übungen › Akkorde`.
- **Im Übungsbereich:** Die Übung ersetzt den Player, die Werkzeugkarten bleiben. Wählt man eine Übung, pausiert der Player. Wechselt man zurück zur Bibliothek, steht der Player mit der zuletzt gewählten Datei wieder da, an derselben Stelle.
- **Aufgabe** (Intervalle und Akkorde): groß und aus Abstand lesbar in der Mitte, darunter ein großer Knopf „weiter“ (Taste `N`). Beim Öffnen steht schon eine Aufgabe da. Eine neue Aufgabe ist nie genau dieselbe wie die vorige. Die Tonleitern stellen keine Aufgaben, siehe unten.
- **Einstellungen:** Ein Zahnrad oben rechts klappt sie auf, wie bei den Werkzeugkarten. Jede Änderung gilt sofort. Die Einstellungen liegen in den [App-Einstellungen](#app-einstellungen), die zuletzt gewählte Übung und die Eingabe im gerätespezifischen Gedächtnis.
- **Grundton** (Intervalle und Akkorde): wahlweise zufällig aus den gewählten Tonarten (Auswahl wie beim [Grundton-Generator](#schritt-5-grundton-generator), mit denselben Schnellwahlen) oder **immer der Ton aus dem Grundton-Generator**. So übt man alles mit demselben Grundton, so lange man will.
- **Schreibweise:** Ton- und Akkordnamen kommen aus der eigenen Komponente in Core und folgen der gewählten [Tonbezeichnung](#tonbezeichnungen) und den [Akkordsymbolen](#akkordsymbole). Sie sind musikalisch richtig geschrieben: Die kleine Septime von C ist B♭ (deutsch B), nicht A♯; die übermäßige Undezime von C ist F♯, nicht G♭.
- **Transponierende Instrumente** (Intervalle und Akkorde): Die Aufgaben stehen so, wie das Instrument sie liest. Wie Mikrofon, Klaviertastatur und MIDI damit umgehen, steht unter [Eingabe](#eingabe-mikrofon-klaviertastatur-oder-midi).
- **Kein Stress:** keine Punkte, keine Bestenliste, nichts wird über die Sitzung hinaus gezählt. Wie beim [Übetimer](#leitgedanke-kein-stress) geht es ums Üben, nicht um eine Prüfung.

### Tonleitern

Hier gibt es keine Aufgaben, die man erledigt, und die App prüft nichts. Sie schlägt einen Rhythmus vor, der das Tonleiterüben abwechslungsreicher macht, und schreibt die Tonleiter darin vollständig in Noten aus.

- **Anzeige:** Grundton und Art groß als Text, z. B. „D Dorisch“, darunter die ganze Tonleiter in Noten, immer dunkel auf hellem Grund wie auf Papier (auch im dunklen Modus), darunter ein großer Knopf „weiter“ (Taste `N`). Passt die Tonleiter nicht in eine Zeile, beginnt die Abwärtsbewegung immer eine neue Zeile. Die Größe des Notensystems hängt nur vom Platz und vom Umfang ab (Platz für zwei Zeilen je Oktave), nicht vom Rhythmus: bei „weiter“ ändern sich nur die Noten. Alle Zeilen sind gleich breit; wo es aufgeht, bekommen die Takte gleich viel Platz, so dass die Taktstriche untereinander stehen. Beim Öffnen steht schon eine Tonleiter da.
- **Grundton:** wahlweise **fest** (einer der zwölf), **zufällig** aus den gewählten Grundtönen (Auswahl wie beim [Grundton-Generator](#schritt-5-grundton-generator), mit denselben Schnellwahlen) oder **der Ton aus dem Grundton-Generator**. Standard: zufällig aus allen.
- **Tonleiter:** wahlweise **fest** oder **zufällig** aus den gewählten Arten. Arten: Dur, Moll natürlich, Moll harmonisch, Moll melodisch (aufwärts mit großer Sexte und Septime; abwärts wählt man selbst: natürlich wie klassisch (Standard) oder wie aufwärts wie im Jazz, die Wahl steht nur da, wenn Moll melodisch vorkommen kann), die Kirchentonarten (Dorisch, Phrygisch, Lydisch, Mixolydisch, Lokrisch), Dur- und Moll-Pentatonik, Blues (aufwärts mit ♯4, abwärts mit ♭5). Standard: zufällig aus Dur und den drei Moll.
- **Weiter:** Der Knopf erzeugt einen neuen Rhythmus, nie genau denselben wie vorher. Was auf „zufällig“ steht, wird dabei neu gezogen; was fest ist, bleibt.
- **Umfang:** eine oder zwei Oktaven, immer auf und ab, vom Grundton aus. Der obere Grundton steht zweimal da: als letzter Ton aufwärts und als erster abwärts. Eine Oktave Dur hat so 16 Töne, zwei Oktaven 30.
- **Takt und Schluss:** 4/4. Aufwärts und abwärts gehen je für sich in ganzen Takten auf: Der letzte Ton aufwärts (der obere Grundton) und der letzte abwärts klingen bis zum Ende ihres Takts, abwärts beginnt in einem neuen Takt. Der Schlusston beginnt auf einem Schlag (Viertel, Halbe, punktierte Halbe oder Ganze), auf der letzten Achtel des Takts (Achtel) oder auf „3 und“ (punktierte Viertel). Es gibt keine Überbindungen, auch nicht über den Taktstrich.
- **Rhythmische Elemente** zum An- und Abwählen: Halbe, halbe Pause, Viertel, Viertelpause, Achtel, Achtelpause. Mindestens ein Notenwert bleibt gewählt. Standard: alle.
- **Stufe** 1 bis 5, von einfach nach komplex (Standard 2):
  1. nur Viertel, keine Pausen; sind Viertel abgewählt, durchgehend ein anderer Notenwert
  2. ein Takt aus Halben, Vierteln, Achtelpaaren und Pausen auf den Schlägen, der sich wiederholt; nur Halbe und halbe Pausen kommen nicht vor, das wäre zu träge
  3. jeder Takt neu, dazu Achtel mit Achtelpause, also auch Töne auf „und“
  4. dazu einzelne Synkopen: Achtel – Viertel – Achtel, Halbe auf Schlag 2
  5. Synkopen häufiger, auch nach einer Achtelpause
  Was die gewählten Elemente nicht hergeben, fällt weg; mit nur Vierteln bleibt also jede Stufe gleichmäßig.
- **Noten:** immer im Violinschlüssel, über mehrere Zeilen, wenn es nicht in eine passt. Die Oktave ist so gewählt, dass möglichst wenige Hilfslinien nötig sind. Achtel sind je Schlag mit Balken verbunden. Vorzeichen wahlweise als **Vorzeichnung** am Zeilenanfang (Standard) oder **vor den Noten**; im Takt gilt ein Vorzeichen bis zum Taktstrich, wie üblich. Die Vorzeichnung ist die der zugehörigen Dur-Tonart (D Dorisch: keine; A Moll harmonisch: keine, das G♯ steht vor der Note).
- **Transponierende Instrumente:** Der gewählte Grundton (fest, zufällig oder aus dem Grundton-Generator) ist der notierte, so wie das Instrument ihn liest. Ist am [Stimmgerät](#transponierende-instrumente) eine transponierende Stimmung gewählt, sagt ein Hinweis unter dem Namen, wie die Tonleiter klingt, z. B. bei A Dur „in E♭ · klingend C Dur“.
- **Tempo:** kommt vom [Metronom](#schritt-3-metronom) im Werkzeugbereich. Die Übung stellt es nicht selbst.

### Intervalle

Es geht um einzelne Akkordtöne in einer Tonart: Die Aufgabe nennt einen Grundton und ein Intervall aufwärts, man spielt den Zielton.

- **Aufgabe:** groß das Intervall als Stufe und der Grundton, z. B. „♭7 von C“, darunter sein Name, z. B. „kleine Septime“.
- **Intervalle** aufwärts bis zur Tredezime, zum An- und Abwählen: ♭2, 2, ♭3, 3, 4, ♯4, ♭5, 5, ♯5, ♭6, 6, ♭7, 7, ♭9, 9, ♯9, 11, ♯11, ♭13, 13.
- **Stufe** 1 bis 5 als Schnellwahl für die Intervalle, von einfach nach schwer (Standard 2):
  1. Dreiklangstöne: ♭3, 3, 5
  2. dazu die Töne der Vierklänge: ♭7, 7
  3. alle bis zur Oktave: dazu ♭2, 2, 4, ♯4, ♭5, ♯5, ♭6, 6
  4. dazu die Optionen 9, 11, 13
  5. dazu die alterierten Optionen ♭9, ♯9, ♯11, ♭13 (alle)
  Wer einzelne Intervalle an- oder abwählt, hat keine Stufe mehr gewählt; die Auswahl bleibt, wie sie ist.
- **Jede Oktave zählt:** Richtig ist der Zielton in jeder Lage. Die None von F♯ ist also jedes G♯.
- **Der Grundton zählt nicht:** Wer zur Orientierung erst den Grundton spielt, bekommt dafür weder richtig noch falsch.
- **Bewertet wird der erste Ton:** Der erste gespielte Ton (außer dem Grundton) ist die Antwort. Danach zählt nichts mehr, bis man weiterschaltet.
- **Richtig:** Der Zielton wird grün mit seinem Namen gezeigt.
- **Falsch:** Der gespielte Ton erscheint ruhig in Bernstein, daneben steht die richtige Antwort, z. B. „gespielt: A · richtig: B♭“. Auf der Klaviertastatur leuchten beide Tasten.
- **Weiter:** Die nächste Aufgabe kommt erst, wenn man sie mit „weiter“ (Taste `N`) holt; so bleibt Zeit, die Antwort anzusehen. „weiter“ geht auch ohne Antwort, dann wird die Aufgabe übersprungen.
- **Grundton anhören:** Ein Knopf „Grundton“ (Taste `R`) spielt den Grundton, damit man das Intervall z. B. singen kann. Wahlweise klingt er bei jeder neuen Aufgabe von selbst (Standard: aus). „Zielton“ (`Umschalt+R`) spielt jederzeit den Zielton, vor der Antwort zum Nachspielen oder Nachsingen, danach zum Vergleich, im gefragten Abstand über dem Grundton (die None also über der Oktave).
- **Klang und Lage:** ein Klavierton von gut einer Sekunde (Salamander Grand Piano), gleichstufig gestimmt; das Mikrofon hört währenddessen nicht zu. Die Lage ist **hoch** (Grundton zwischen C4 und H4, für Sopran und Alt, Standard) oder **tief** (C3 bis H3, für Tenor und Bass). Das gilt für Instrumente in C; bei transponierenden liegt der Grundton entsprechend tiefer, so hoch wie seine Taste in der unteren Oktave der Klaviertastatur. Abgespielt wird der klingende Ton: Bei einem E♭-Instrument klingt für „von A“ ein C, so wie es aus dem Instrument käme. Der Kammerton des Stimmgeräts gilt auch hier.
- **Lautstärke:** Ein Regler neben den beiden Knöpfen (−30 bis +6 dB, Standard 0 dB) gilt gemeinsam für Grundton, Zielton und Klaviertastatur, unabhängig von Player und Metronom. Ein Tipp auf den Wert setzt ihn zurück. Über ein MIDI-Gerät ändert er die Anschlagstärke.
- **Mikrofon und Lautsprecher:** Solange ein Ton der Übung klingt und kurz danach wertet das Mikrofon nichts aus, damit die Übung nicht sich selbst hört.

### Akkorde

Die Aufgabe ist ein Akkordsymbol, man spielt seine Töne.

- **Aufgabe:** das Akkordsymbol groß, z. B. „F♯m7♭5“ (siehe [Akkordsymbole](#akkordsymbole)), darunter sein Name, z. B. „halbverminderter Septakkord“. Dazu je Akkordton ein Feld mit der Stufe (1, 3, 5, 7 bzw. ♭3, ♭5, ♭7 …). Ein Feld wird grün und zeigt den Tonnamen, sobald der Ton gespielt wurde. So verrät die Anzeige nichts vorher und zeigt doch, was noch fehlt.
- **Akkordtypen** zum An- und Abwählen: Dreiklänge (Dur, Moll, vermindert, übermäßig, sus4) und Vierklänge (maj7, 7, m7, m7♭5, dim7, m(maj7), 6, m6).
- **Stufe** 1 bis 5 als Schnellwahl, jede schließt die vorigen ein (Standard 2):
  - 1: Dur, Moll
  - 2: dazu maj7, 7, m7
  - 3: dazu vermindert, übermäßig, sus4
  - 4: dazu m7♭5, dim7, 6, m6
  - 5: dazu m(maj7)

  Wer einzelne Akkorde an- oder abwählt, hat keine Stufe mehr gewählt.
- **Spielen:** alle Akkordtöne, gleichzeitig oder nacheinander, in beliebiger Reihenfolge, Lage und Umkehrung, auch verdoppelt. Auch der Grundton gehört dazu. Sind alle gespielt, ist die Aufgabe gelöst.
- **Über MIDI:** gegriffen oder arpeggiert.
- **Über das Mikrofon:** nur arpeggiert, also ein Ton nach dem anderen. Mehrere Töne gleichzeitig aus dem Klang zu erkennen ist unsicher; für Blasinstrumente ist das Arpeggio ohnehin der Weg.
- **Falsch:** Ein Ton, der nicht zum Akkord gehört, erscheint kurz in Bernstein, die schon gespielten Töne bleiben grün, und man spielt einfach weiter.
- **Lösung zeigen** (`Umschalt+N`) füllt alle Felder mit den Tonnamen und zeigt die Tasten auf der Klaviertastatur. Die Töne kann man danach trotzdem noch spielen.
- **Anhören:** „Grundton“ (`R`) wie bei den Intervallen, „Akkord“ (`Umschalt+R`) spielt alle Töne zugleich, auch vor der Antwort.
- **Gemeinsam mit den Intervallen:** Lautstärke, Lage, Ton der Klaviertastatur und „Töne über“ gelten für beide Übungen; einmal eingestellt, passen sie überall. Ob die Klaviertastatur zu sehen ist und der Grundton von selbst klingt, merkt sich jede Übung für sich.
- **Richtig:** alle Felder grün; die nächste Aufgabe kommt wie bei den Intervallen erst mit „weiter“ (`N`).

### Eingabe: Mikrofon, Klaviertastatur oder MIDI

- **Mikrofon:** Ein Mikrofon-Knopf in der Übung schaltet es ein und aus, wie beim [Stimmgerät](#schritt-4-stimmgerät); beim Start der App ist es zu, und es schließt sich, wenn man die Übung verlässt. Es nutzt dasselbe Eingabegerät und dieselbe Tonerkennung wie das Stimmgerät; ist das Stimmgerät schon an, teilen sich beide das Mikrofon. Ein Ton zählt erst, wenn er kurz stabil steht, damit Anblasen und Zungenstoß keinen falschen Ton melden. Ein Ton, der von der vorigen Aufgabe noch klingt, zählt nicht. Klein steht da, welchen Ton das Mikrofon gerade hört.
- **Klaviertastatur:** In den Einstellungen zuschaltbar: große Tasten von C bis C unter der Aufgabe, ohne Tonnamen; zwei Oktaven, wenn der Platz reicht, sonst eine. Ein Tipp auf eine Taste ist die Antwort und spielt ihren Ton, auch nach der Antwort zum Ausprobieren. Bei transponierenden Instrumenten klingt sie wie das Instrument, passend zu Grundton und Zielton. Ein Lautsprecher-Knopf neben der Lautstärke schaltet nur die Tastatur stumm.
- **MIDI:** Keyboard, E-Piano oder anderes Gerät mit MIDI über USB (unter Linux und Windows). Zählen nur die angeschlagenen Tasten (Note-on), Pedal und Anschlagstärke spielen für die Antwort keine Rolle. Die Übung hört auf alle angeschlossenen Geräte, sobald sie zu sehen ist; ein Gerät, das man währenddessen ansteckt, zählt sofort mit. Eine Auswahl braucht es dafür nicht. Zieht man ein Gerät ab, während Tasten gehalten sind, gelten sie als losgelassen (das Gerät schickt dann kein Note-off mehr).
- **Töne über MIDI:** In den Einstellungen wählt man unter „Töne über“, wo Grundton, Zielton und Klaviertastatur klingen: Lautsprecher (Standard) oder eines der Geräte, die MIDI annehmen, z. B. ein E-Piano. Ob ein Gerät klingt, verrät MIDI nicht (auch ein Keyboard ohne Klangerzeugung nimmt oft MIDI an); ein Knopf „Probe“ spielt deshalb einen Ton. Gespielt wird mit dem Klang und der Stimmung, die am Gerät eingestellt sind; der Kammerton der App gilt dafür nicht. Ist das gewählte Gerät nicht angeschlossen, klingen die Töne über den Lautsprecher. Die Wahl gehört zum gerätespezifischen Gedächtnis. Schickt das Gerät die Töne zurück (MIDI Thru), zählen sie nicht als Antwort.
- **Ton der App für das MIDI-Keyboard:** Für Keyboards ohne eigenen Klang (Masterkeyboards) spielt die App auf Wunsch, was man darauf greift: den Klavierton über den Lautsprecher, mit Anschlagstärke und so lange, wie man die Taste hält (höchstens 4 s, so lang sind die Aufnahmen). Standard ist aus, denn ein E-Piano klingt selbst. Die Lautstärke ist die der anderen Töne, bei transponierenden Instrumenten klingt es wie die Klaviertastatur. Die Töne entstehen ohne Umweg über die Oberfläche, damit man keine Verzögerung spürt. Das Mikrofon hört so lange weg. Die Wahl gehört zum gerätespezifischen Gedächtnis.
- **Gehaltene Tasten:** Was man auf dem MIDI-Keyboard drückt, erscheint auch auf der Klaviertastatur auf dem Bildschirm; was außerhalb ihrer Oktaven liegt, in der nächstgelegenen.
- **Transponierende Instrumente:** Aufgaben und Antworten stehen so, wie das Instrument sie liest. Über das Mikrofon gilt die Stimmung des [Stimmgeräts](#transponierende-instrumente) (C, B, E♭, F, A); die Klaviertastatur ist nicht transponiert (ein Tipp auf B♭ ist die Antwort B♭), MIDI gilt als klingend in C.

### Später

- Tonleitern: Viertel- und Achteltriolen, Swing, Artikulation und Phrasierung, Abläufe wie Terzen, weitere Taktarten und Schlüssel
- Akkorde mit Optionen (9, 11, 13 und Alterationen) und Voicings
- Intervalle abwärts und Intervalle hören (die App spielt, man erkennt)
- Intonation (englisch „Intonation (drone)“), mit der Zeile „Triff den gehaltenen Ton genau“: Die App spielt einen lange gehaltenen Ton vor, und der Übende spielt ihn exakt in derselben Tonhöhe mit. Das übt, mit anderen sauber zusammen zu spielen; wie die Übung abläuft, wird vorher besprochen.
- Übungen zu Rhythmus und Notenlesen; wie sie ablaufen, wird vorher besprochen
- Weitere Übungen, z. B. Licks oder Patterns durch alle Tonarten
