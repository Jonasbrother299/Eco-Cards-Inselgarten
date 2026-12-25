# Eco Cards · Waldchronik 1.1

Eine alte Eiche, eine kleine Flussinsel und drei Karten auf der Hand. Pflanze Moos in den Schatten, locke Tiere an und sammle genug Wasser für die Eiche. Du entscheidest selbst, wann der nächste Tag beginnt.

![Der Rotfuchs hält am Ende der Holzbrücke inne. Am anderen Ufer liegt sein Bau.](docs/bilder/fuchs.png)

Diese eigenständige Fassung baut auf dem [ursprünglichen Projekt bei Commit 93984da](https://github.com/Jonasbrother299/Game_Design_Prototyp_2026/tree/93984da2b33534d0314f748195705b60aacf60ff) auf. Sie verwendet einen eigenen Ordner für Spielstände, Einstellungen und Erfolge. Die Originalfassung bleibt separat spielbar.

## Die erste Partie

1. Im **Tutorial** übst du das Pflanzen auf der Insel. Du kannst es jederzeit verlassen, ohne deine reguläre Partie zu verlieren.
2. Öffne **Waldchronik → Moosgrund**. Mit **1** wählst du Moos. **Enter** pflanzt es auf dem vorgeschlagenen Feld. Wähle anschließend den Pilz. Ein goldener Stern markiert einen guten Platz neben dem Moos.
3. Schau oben rechts nach, wie viel Wasser morgen bleibt. Junge Pflanzen verbrauchen schon Wasser und bringen erst nach dem Wachsen Ertrag. Karten dürfen auf der Hand bleiben.
4. Öffne mit **Tab** das Tagebuch. Einmal pro Partie kannst du den Morgentau für bis zu fünf Wasser oder einen zusätzlichen Wachstumstag aller Jungpflanzen außer der Eiche einsetzen.
5. Drücke die **Leertaste**, um den Tag zu beenden. Ist das Paar ausgewachsen, kannst du den Fuchs mit **V** besuchen. Fülle den Vorrat auf 25, um zu gewinnen.

## Die erste Aufnahme

Drücke während des Besuchs **A**. Am anderen Flussufer tritt der Fuchs aus seinem Wurzelbau, schnuppert und trabt über den Steg. Halte ihn auf halber Strecke mit der **Leertaste** an. Ziehe am Zeitregler, bis die Vorderpfote gerade über einer Bohle schwebt. Mit gedrückter linker Maustaste kannst du um den Fuchs herumsehen. Das Mausrad bringt dich näher heran.

Mit **P** öffnest du die Kamera. Wähle mit **Tab** einen Rahmen und speichere mit **Enter**. Das Foto „Leise Pfoten“ liegt jetzt im **Waldalbum**. Für zwei weitere Motive fotografierst du den Fuchs am Bau und beim Lauschen. Drücke dafür am Ufer **E**.

| Beim Tier | Aktion |
| --- | --- |
| **A** und **E** | Ankunft wiederholen und direkt ans Ufer springen. Dort löst **E** die Reaktion des Tiers aus |
| **Leertaste**, **,** und **.** | Anhalten oder fortsetzen und in feinen Schritten zurück oder vor |
| **←** und **→**, **W** und **S**, **↑** und **↓** | Kamera drehen, neigen und zoomen. **Pos1** setzt sie zurück |
| **F** | Zwischen Tag und Abendlicht wechseln, sobald die Laternen leuchten |
| **B** | Waldalbum mit zwölf Motiven und Beobachtungen öffnen |
| **Esc** oder **V** | Zurück zur Insel, zur Auswertung oder zum Album |

In **Waldchronik → Waldalbum** kannst du freigespielte Tiere über der jeweiligen Bildspalte wieder besuchen. Die Begegnung hat einen eigenen gespeicherten Zustand. Eine laufende Partie bleibt dabei erhalten.

![Zwölf echte Postkarten im Waldalbum](docs/bilder/waldalbum.png)

## Was möchtest du spielen?

![Die vier Lebensräume der Waldchronik](docs/bilder/waldchronik.png)

| Auswahl | Start → Ziel | Aufgabe |
| --- | ---: | --- |
| Moosgrund | 16 → 25 | Ein Moos neben einem Pilz für den Fuchs |
| Blütenpfad | 18 → 35 | Drei Blumen mit jeweils einem Nachbarn anderer Art für den Falter |
| Mondhain | 22 → 45 | Zwei Birken mit jeweils einem Moos als Nachbarn für den Waldkauz |
| Schilfbucht | 21 → 40 | Eine Kette ausgewachsener Pflanzen von der Eiche zum Steg für die Entenfamilie |
| Klassisch spielen | 10 → 50 | Die Eiche ohne Tierauftrag, Tausch oder Morgentau versorgen |

Die Waldchronik zählt am Tagesende nur ausgewachsene Pflanzen. Mehrere Pflanzen dürfen sich einen Nachbarn teilen. Ein einmal erreichter Lebensraum bleibt erfüllt. Sinkt das Wasser auf null, ist die Partie verloren. Nach einem Sieg kannst du deinen Wald weiter pflegen.

**Der Lichterpfad** führt von der Eiche bis an den Steg. Mit **L** siehst du einen Vorschlag für die nächsten Pflanzungen. Jeder durchgehende Weg aus ausgewachsenen Nachbarn zählt, auch ein Umweg. Die vier Laternen leuchten, sobald der Weg fertig ist. In der Schilfbucht lockst du damit die Entenfamilie an. In allen anderen Tierkapiteln ist der Pfad ein freiwilliges Ziel.

**Tageswald** wechselt um 00:00 UTC. Das Datum bestimmt den Lebensraum und den Startwert des Zufallsgenerators. Gleiche Entscheidungen in derselben Version lassen sich so vergleichen. Bestzeiten werden lokal gespeichert.

**Waldrätsel** findest du in der Waldchronik. Neun kleine Aufgaben ohne Zeitdruck, Ausbreitung oder Wetter verwenden die gleichen Licht-, Wasser- und Nachbarschaftsregeln. Pflanzen sind sofort reif. Spiele alle Karten und erreiche alle Ziele. Mit **H** bekommst du einen Hinweis. Goldene Eicheln merken sich deine Lösungen unabhängig von der laufenden Partie.

## Steuerung auf der Insel

| Aktion | Maus oder Tastatur |
| --- | --- |
| Pflanzen | Karte und Feld anklicken oder die Karte auf das Feld ziehen. Alternativ **1–3**, **Pfeiltasten**, **Enter** |
| Platzierung abbrechen | Rechtsklick oder **Esc** |
| Pflanzung zurücknehmen | **Strg+Z** für die letzte oder die Schaufel für eine bestimmte Pflanzung des laufenden Tages |
| Pflanze untersuchen | Auf die Pflanze klicken |
| Hand abwerfen | Ab Tag 2 zweimal den Kartenstapel rechts anklicken. Ersatz kommt am nächsten Morgen |
| Nächster Tag | **Leertaste**, erneut drücken zum Überspringen der Nacht |
| Tagebuch und Wasserbilanz | **Tab** oder die Auftragskarte unten links |
| Lichtkarte | **L**, dann ein Feld anklicken oder mit den Pfeiltasten wählen und mit **1–3** pflanzen |
| Saatguttausch | **T** in einem Kapitel. Ab Tag 3 alle drei Tage eine Karte für zwei Wasser tauschen |
| Wasserverlauf | **R** im Spiel oder in der Auswertung. Tage anklicken oder mit **←** und **→** vergleichen |
| Kamera | Links ziehen zum Verschieben, rechts ziehen zum Drehen, Mausrad zum Zoomen, Doppelklick zum Fokussieren, **Pos1** für die Übersicht |
| Tier besuchen | **V**, sobald der Lebensraum bereit ist, auch in der Auswertung |
| Postkarte | **P** auf der Insel, beim Tierbesuch oder unter „Wald ansehen“. **Tab** schaltet den Rahmen um und **Enter** speichert ein PNG |
| Zurück oder Pause | **Esc**. In den Einstellungen wechselt **Strg+Tab** den Reiter |

**Speichern** erfolgt in einer laufenden Partie nach Aktionen, beim Pausieren und beim Schließen des Fensters. „Fortsetzen“ lädt den aktuellen Stand. Eine beschädigte Datei kann aus der letzten gültigen Sicherung geladen werden. Eine neue reguläre Partie ersetzt den Spielstand nach Bestätigung. Erfolge, Bestzeiten und goldene Eicheln bleiben erhalten.

## Spielen und entwickeln

Entpacke das vollständige Paket für dein Betriebssystem. Starte unter Windows `EcoCards.exe`, unter Linux `./EcoCards.x86_64`. Die PCK-Datei und der Datenordner müssen neben der ausführbaren Datei bleiben. Für schwächere Geräte gibt es unter **Einstellungen → Anzeige** die Grafikstufe **Sparsam** und eine separate 3D-Auflösung. Die gewählte Detailstufe wird beim nächsten Laden der Insel aktiv.

- [Einrichtung, Spielstände und Desktop-Export](docs/Entwicklung.md)
- [Prüfbericht und Vergleich zur Ausgangsversion](docs/Pruefbericht.md)
- [Hinweise zu Gestaltung, Quellen und Lizenzen](docs/Quellen.md)
