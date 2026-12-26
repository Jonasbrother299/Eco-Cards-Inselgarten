# Eco Cards · Waldchronik 1.3

**PC-Testversion des Inselgartens.** Entpacke die ganze Windows-ZIP und starte `EcoCards.exe`. Lass `EcoCards.pck` und den Datenordner daneben. Die .NET-Laufzeit ist enthalten. Version 1.3 schreibt in einen eigenen [Profilordner](docs/Entwicklung.md#profile-und-bilder). Original und frühere Spielstände bleiben erhalten.

## Den neuen Garten ausprobieren

1. Wähle **Inselgarten → Garten 1**. Drücke **Esc** und dann **V**. Unter den 24 Vorlagen findest du etwa **Blütenmarkt**, **Windhafen** und **Ährenmeer**. Mit **Entwurf übernehmen** beginnst du dort. **Strg+Z** nimmt die Übernahme in derselben Sitzung zurück.
2. Drücke **A**. Wähle für jede Beethälfte eine Pflanze, mit **Tab** wechselst du die Seite. **1–7** färbt die Blüten. Mit **Enter** erhältst du den Pinsel. Klicke auf ein Feld zum Pflanzen. **R** dreht das Beet. **Strg+Klick** kopiert beide Hälften.
3. Probiere einen Spaziergang mit **Tab**. Gräser und 16 Pflanzenarten reagieren auf deine Schritte. **E** am Ruderboot startet die Fahrt. **O** beginnt den Rundflug, **Z** zeigt dabei den Jahreslauf.

![Zwei Sorten in der drehbaren Vorschau](docs/bilder/mischbeet.png)

An der alten Eiche beginnt ein Weg über die Insel, vorbei an Rosenbögen und Moospolstern, bis zum Wasserrad am anderen Flussufer. Du entscheidest, wie der Garten aussieht und wann der nächste Tag beginnt.

![Winter an der Mühle mit den vier erspielten Wimpeln](docs/bilder/muehle.png)

Diese eigenständige Fassung baut auf dem [ursprünglichen Projekt bei Commit 93984da](https://github.com/Jonasbrother299/Game_Design_Prototyp_2026/tree/93984da2b33534d0314f748195705b60aacf60ff) auf. Sie verwendet einen eigenen Ordner für Spielstände, Einstellungen und Erfolge. Die Originalfassung bleibt separat spielbar.

**Zum Ausprobieren** öffne **Lexikon → Am Fluss → Mühlenwerkstatt**. Mit **E** drehst du die Rinne und siehst, wie das Wasser die Blüte erreicht. Der Versuch verändert keine Bestwerte.

## Ein Jahr am Fluss

Starte im Hauptmenü **Mühlenjahr → Mühlbach**. In 20 Tagen brauchst du 16 Kraft. Am schwierigeren **Wildbach** brauchst du 20. Halte den Wasservorrat bis zum Ende des Winters über null. In den Speicher passen 30 Wasser. Das Jahr hat einen eigenen Spielstand neben deiner Waldpartie.

Drücke **M** und schau dir an, wie das Rad auf deine Entscheidung reagiert. In der Nahansicht und beim Spaziergang hörst du, wie die Schaufeln ins Wasser tauchen. Bis zum Tagesende kannst du das Wehr beliebig oft umstellen. Die letzte Wahl gilt auch an den folgenden Tagen. Auf der Insel schaltet **G** zwischen den drei Stellungen um.

| Wehr an der Mühle | Bilanz am Abend |
| --- | --- |
| **1** · Stauen | +2 Wasser |
| **2** · Gießen | −2 Wasser und ein zusätzlicher Wachstumstag für junge Pflanzen |
| **3** · Mahlen | −4 Wasser und 1 Kraft |

Jede Jahreszeit dauert fünf Tage. Schaffst du ihre Aufgabe rechtzeitig mit **ausgewachsenen** Pflanzen, hängt ein neuer Wimpel an der Mühle. Das zugehörige Siegel gibt dir einmalig **1 Kraft**. Du kannst im Voraus pflanzen.

| Tage | Siegel | Was du dafür brauchst |
| --- | --- | --- |
| 1–5 | Frühling | Einen Pilz, an den sowohl Moos als auch eine Blume grenzen |
| 6–10 | Sommer | Drei zusammenhängende Blumen. Auch ein Dreieck zählt |
| 11–15 | Herbst | Eine Birke mit zwei Nachbarpflanzen. Die Eiche zählt mit |
| 16–20 | Winter | Eine Kette von Pflanzen zwischen Eiche und Steg. **L** zeigt einen Weg |

**Für den ersten Frühling** lege den Pilz in den Halbschatten und lasse zwei passende Plätze frei. Prüfe mit **B**, ob du schon mahlen kannst. Wenn dein Vorrat im Sommer einbricht, wechsle rechtzeitig auf Stauen. Ein Siegel kann dir einen ganzen Mahltag sparen.

### Fünf Tage vorausplanen

**B** öffnet die Wasservorschau auch in deiner Waldpartie. Wähle eine Karte mit **1–3** und ein Feld auf der kleinen Insel. Wechsle zur nächsten Karte, um die erste an ihrem Platz zu lassen. So kannst du die ganze Hand ausprobieren. Im Mühlenjahr lässt sich mit **G** auch das Wehr testen. **Enter** übernimmt deinen Plan, **Esc** verwirft den Versuch. Nach der Übernahme kannst du einzelne Pflanzungen mit **Strg+Z** zurücknehmen.

Die Klammer neben dem Wasservorrat zeigt die tatsächliche Änderung im Speicher. Goldene Balken markieren Tage mit Überlauf. Zeige auf eine Zeile oder nutze **Bild auf** und **Bild ab**, um die Rechnung für diesen Tag zu sehen. Prüfe mit **G**, ob du überschüssiges Wasser zum Gießen oder Mahlen nutzen kannst.

Die Rechnung führt deine Einstellung ohne weitere Eingriffe fort. Im Mühlenjahr ist der Bachverlauf fest. In den Waldkapiteln können künftige Ereignisse und die Ausbreitung der Pflanzen die Bilanz ändern.

## Dein Inselgarten

Öffne im Hauptmenü **Inselgarten**. Schon in der Auswahl startet **W** die Mühlenwerkstatt, ohne dass du die 3D-Insel laden musst. **V** zeigt die acht freispielbaren Vorlagen. Wählst du dort eine noch verschlossene Vorlage, kommst du direkt zum nächsten fehlenden Rätsel.

Im **Inselgarten** stehen drei eigene Speicherplätze bereit. Pflanzen wachsen sofort. Du kannst alle 60 Felder rund um die Eiche frei gestalten. Für einen ersten Spaziergang öffne mit **Esc** das Gartenmenü, wähle eine Vorlage und klicke auf **Entwurf übernehmen**.

![Auf dem Weg durch den Inselgarten](docs/bilder/inselgarten.png)

Mit **B** wechselst du in den **Gartenplan**. So kommst du auch an Felder unter dichten Baumkronen. Baue direkt auf dem Plan oder wähle mit Rechtsklick ein Beet aus. Die **Leertaste** bringt dich in der 3D-Ansicht dorthin. **L** hebt alle Steinwege und Rosenbögen hervor, die lückenlos mit der Brücke verbunden sind. Zum Spazieren brauchst du keinen gepflasterten Weg.

| Im Garten | Aktion |
| --- | --- |
| **I**, **Q/E** | Katalog öffnen oder in der Leiste durch die Werkzeuggruppen blättern |
| **A**, **C**, **U** | Mischbeet, Farben und Beetränder |
| **D**, **W** | Gruppe kopieren und Wege planen |
| **K**, **N** | Bewässerung und Lieferwege prüfen oder das Gartenalbum öffnen |
| **O**, dann **Z** | Rundflug mit Jahreslauf |
| **T**, **V** | Wetter wechseln oder den Garten anhalten |
| **1–4** | In der Basisgruppe Moos, Blume, Pilz oder Birke |
| **5–9** | Wegsteine, Laterne, Bank, Rosenbogen oder Brunnen |
| Klick oder **Enter** | Setzen oder ersetzen. Mit **R** drehst du in 60°-Schritten |
| **Umschalt** + Ziehen | Mehrere Felder in einem Zug bemalen. **Esc** bricht den Pinselzug ab |
| **Strg** + Klick | Objekt und Ausrichtung kopieren |
| **0**, **Entf** | Spaten wählen oder ein Objekt entfernen |
| **Strg+Z**, **Strg+Y** | Änderung rückgängig machen oder wiederholen, auch bei Vorlagen |
| **B**, **L** | Gartenplan öffnen oder schließen. Im Plan Wege zeigen, in 3D das Raster |
| Pfeiltasten, **Pos1** | Feld wählen. Im Plan zur Brücke springen, in 3D zur Übersicht |
| **J**, **F**, **G** | Jahreszeit, Licht und Wasserrad wechseln |
| **Tab** | Am ausgewählten Ort spazieren gehen und wieder zum Bauen wechseln |
| **F1** | Tasten nachschlagen |

### Ein Spaziergang zur Werkstatt

Gehe mit **WASD** über den Steg. Halte **Umschalt** für schnellere Schritte. Schau dich durch Ziehen mit der Maus oder mit den Pfeiltasten um. Mit **E** setzt du dich auf eine Bank. **Pos1** führt dich zurück zum Steg.

Drücke dort **E** oder öffne in der 3D-Ansicht mit **Esc → W** die Mühlenwerkstatt. In 16 Aufgaben drehst du Holzplatten, bis alle Rinnen verbunden sind und das Wasser jedes Beet erreicht. Ab Aufgabe fünf drehen gekoppelte Räder entgegengesetzt.

![Die hölzernen Wasserrinnen auf der Werkbank](docs/bilder/werkstatt.png)

Mit Links- und Rechtsklick oder **Q** und **E** drehst du in beide Richtungen. **Strg+Z** nimmt einen Schritt zurück. **H** schlägt einen Zug vor. Deine Stellungen und Bestwerte bleiben beim Verlassen erhalten. Jedes gelöste Aufgabenpaar schaltet einen eigenen Garten frei. **T** zeigt den Entwurf vor dem Übernehmen.

### Postkarten zum Weiterspielen

Öffne mit **P** die Kamera. Wähle **Mit Bauplan** mit **G** und speichere mit **Enter**. Auch aus einer Waldpartie oder dem Mühlenkalender kannst du so eine Insel mitnehmen. Der Bauplan enthält die Gestaltung, die Jahreszeit, das Licht und die Stellung des Wasserrads. Beim Spaziergang merkt sich das Foto außerdem Aufnahmeort, Blickrichtung, Zoom und Sitzposition. Karten, Punkte und Spielfortschritt bleiben im ursprünglichen Spielstand.

Ziehe die **unveränderte PNG-Datei** in einen geöffneten Inselgarten oder gehe über **Esc → Postkarten → PNG öffnen**. Mit **Besichtigen** gehst du durch den Entwurf, ohne deinen Garten zu verändern. Bei einem Spaziergangsfoto startest du genau dort, wo es aufgenommen wurde. **Esc** führt zum Grundriss zurück. Zum Weiterbauen klicke auf **Entwurf übernehmen**. **Strg+Z** bringt deinen vorherigen Garten in dieser Sitzung zurück. Wenn ein Messenger beim Verkleinern die Bilddaten verändert, kannst du stattdessen den Gartencode im Gartenmenü kopieren und dort wieder einfügen.

## Die erste Partie

1. Im **Tutorial** übst du das Pflanzen auf der Insel. Du kannst es jederzeit verlassen, ohne deine reguläre Partie zu verlieren.
2. Öffne **Waldchronik → Moosgrund**. Mit **1** wählst du Moos. **Enter** pflanzt es auf dem vorgeschlagenen Feld. Wähle anschließend den Pilz. Ein goldener Stern markiert einen guten Platz neben dem Moos.
3. Schau oben rechts nach, wie viel Wasser morgen bleibt. Junge Pflanzen verbrauchen schon Wasser und bringen erst nach dem Wachsen Ertrag. Karten dürfen auf der Hand bleiben.
4. Öffne mit **Tab** das Tagebuch. Einmal pro Partie kannst du den Morgentau für bis zu fünf Wasser oder einen zusätzlichen Wachstumstag aller Jungpflanzen außer der Eiche einsetzen.
5. Drücke die **Leertaste**, um den Tag zu beenden. Ist das Paar ausgewachsen, kannst du den Fuchs mit **V** besuchen. Fülle den Vorrat auf 25, um zu gewinnen.

## Die erste Aufnahme

![Der Fuchs auf der Holzbrücke am Wurzelbau](docs/bilder/fuchs.png)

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
| Wasservorschau | **B** zum Ausprobieren der Handkarten |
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
- [Früherer Prüfbericht zur Version 1.2](docs/Pruefbericht.md)
- [Hinweise zu Gestaltung, Quellen und Lizenzen](docs/Quellen.md)
