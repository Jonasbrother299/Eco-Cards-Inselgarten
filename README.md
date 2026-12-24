# Eco Cards · Waldchronik

Eine alte Eiche, eine kleine Flussinsel und drei Karten auf der Hand. Pflanze Moos in den Schatten, locke Tiere an und sammle genug Wasser für die Eiche. Du entscheidest selbst, wann der nächste Tag beginnt.

![Auswahl der drei Lebensräume mit Fuchs, Falter und Waldkauz](docs/bilder/waldchronik.png)

Diese eigenständige Fassung baut auf dem [ursprünglichen Projekt bei Commit 93984da](https://github.com/Jonasbrother299/Game_Design_Prototyp_2026/tree/93984da2b33534d0314f748195705b60aacf60ff) auf. Sie verwendet einen eigenen Ordner für Spielstände, Einstellungen und Erfolge. Die Originalfassung bleibt separat spielbar.

## Die erste Partie

1. Im **Tutorial** übst du das Pflanzen auf der Insel. Du kannst es jederzeit verlassen, ohne deine reguläre Partie zu verlieren.
2. Öffne **Waldchronik → Moosgrund**. Mit **1** wählst du Moos. **Enter** pflanzt es auf dem vorgeschlagenen Feld. Wähle anschließend den Pilz. Ein goldener Stern markiert einen guten Platz neben dem Moos.
3. Schau oben rechts nach, wie viel Wasser morgen bleibt. Junge Pflanzen verbrauchen schon Wasser und bringen erst nach dem Wachsen Ertrag. Karten dürfen auf der Hand bleiben.
4. Öffne mit **Tab** das Tagebuch. Einmal pro Partie kannst du den Morgentau für bis zu fünf Wasser oder einen zusätzlichen Wachstumstag aller Jungpflanzen außer der Eiche einsetzen.
5. Drücke die **Leertaste**, um den Tag zu beenden. Ist das Paar ausgewachsen, kannst du den Fuchs mit **V** besuchen. Fülle den Vorrat auf 25, um zu gewinnen.

## Was möchtest du spielen?

| Auswahl | Start → Ziel | Aufgabe |
| --- | ---: | --- |
| Moosgrund | 16 → 25 | Ein Moos neben einem Pilz für den Fuchs |
| Blütenpfad | 18 → 35 | Drei Blumen mit jeweils einem Nachbarn anderer Art für den Falter |
| Mondhain | 22 → 45 | Zwei Birken mit jeweils einem Moos als Nachbarn für den Waldkauz |
| Klassisch spielen | 10 → 50 | Die Eiche ohne Tierauftrag, Tausch oder Morgentau versorgen |

Die Waldchronik zählt am Tagesende nur ausgewachsene Pflanzen. Mehrere Pflanzen dürfen sich einen Nachbarn teilen. Ein einmal erreichter Lebensraum bleibt erfüllt. Sinkt das Wasser auf null, ist die Partie verloren. Nach einem Sieg kannst du deinen Wald weiter pflegen.

**Tageswald** wechselt um 00:00 UTC. Das Datum bestimmt den Lebensraum und den Startwert des Zufallsgenerators. Gleiche Entscheidungen in derselben Version lassen sich so vergleichen. Bestzeiten werden lokal gespeichert.

**Waldrätsel** findest du in der Waldchronik. Sechs kleine Aufgaben ohne Zeitdruck, Ausbreitung oder Wetter verwenden die gleichen Licht-, Wasser- und Nachbarschaftsregeln. Pflanzen sind sofort reif. Spiele alle Karten und erreiche alle Ziele. Mit **H** bekommst du einen Hinweis. Goldene Eicheln merken sich deine Lösungen unabhängig von der laufenden Partie.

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
| Tier besuchen | **V**, sobald dein Waldbewohner angekommen ist |
| Postkarte | **P** auf der Insel, beim Tierbesuch oder unter „Wald ansehen“. **Tab** schaltet den Rahmen um und **Enter** speichert ein PNG |
| Zurück oder Pause | **Esc**. In den Einstellungen wechselt **Strg+Tab** den Reiter |

**Speichern** erfolgt in einer laufenden Partie nach Aktionen, beim Pausieren und beim Schließen des Fensters. „Fortsetzen“ lädt den aktuellen Stand. Eine beschädigte Datei kann aus der letzten gültigen Sicherung geladen werden. Eine neue reguläre Partie ersetzt den Spielstand nach Bestätigung. Erfolge, Bestzeiten und goldene Eicheln bleiben erhalten.

## Spielen und entwickeln

Entpacke das vollständige Paket für dein Betriebssystem. Starte unter Windows `EcoCards.exe`, unter Linux `./EcoCards.x86_64`. Die PCK-Datei und der Datenordner müssen neben der ausführbaren Datei bleiben. Für schwächere Geräte gibt es unter **Einstellungen → Anzeige** die Grafikstufe **Sparsam** und eine separate 3D-Auflösung. Die gewählte Detailstufe wird beim nächsten Laden der Insel aktiv.

- [Einrichtung, Spielstände und Desktop-Export](docs/Entwicklung.md)
- [Prüfbericht und Vergleich zur Ausgangsversion](docs/Pruefbericht.md)
- [Hinweise zu Gestaltung, Quellen und Lizenzen](docs/Quellen.md)
