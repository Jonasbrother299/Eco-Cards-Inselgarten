# Prüfbericht zur Waldchronik 1.2.0

## Was sich nachspielen lässt

Im [Spielablauf](../tests/Playthrough.gd) laufen eine Waldpartie, das Album, die vorhandenen Lebensräume und die neue Proberinne im Lexikon mit einem eigenen Testprofil. Die übrigen Durchläufe starten jeweils mit einem frischen, unabhängigen Profil. Die [Testanleitung](Entwicklung.md#tests) beschreibt den Aufruf unter Linux. Der [Prüfbericht zu 1.1](Pruefbericht-1.1.md) bleibt zum Vergleich erhalten.

| Bereich | Geprüftes Verhalten |
| --- | --- |
| [Mühlenjahr](../tests/MillPlaythrough.gd) | Karten probeweise setzen, Plan übernehmen und zurücknehmen, Wehr wechseln, Saison anschauen, Spielstand fortsetzen, alle vier Siegel verdienen, Tag 20 gewinnen und frei weiterspielen, beide Niederlagen unterscheiden |
| [Inselgarten](../tests/GardenPlaythrough.gd) | Alle 60 Beete im Plan in einem Pinselzug bearbeiten, mit einem Schritt zurücksetzen, eine Bank ausrichten und dort Platz nehmen, Entwürfe besuchen, Schäden an Speicherständen erkennen |
| [Werkstatt](../tests/WorkshopPlaythrough.gd) | Acht Aufgaben mit einfachen und gekoppelten Drehungen lösen, Bestwerte behalten, vier Entwürfe freispielen, ansehen und übernehmen |
| [Postkarten](../tests/Postcards.gd) | Echte PNGs erzeugen und über Galerie oder Dateiabwurf öffnen, Bildausschnitt, Blickrichtung und Sitzposition bei einem Besuch wiederherstellen |
| [Fenstergrößen](../tests/Layouts.gd) | Sichtbare Knöpfe auf Überschneidungen und Grenzen prüfen, die Hinweise beim Pflanzen messen und alle vier Ränder des Gartenplans mit der Maus treffen |
| [Wechsel im Spiel](../tests/SceneCycles.gd) | Achtmal zwischen Hauptmenü und Insel wechseln, Kameras prüfen, die Knoten bei jeder Rückkehr zählen und den Prozess regulär schließen |
| [Schließen](../tests/WorkshopExit.gd) | Direkt von der Werkstatt zur Besichtigung wechseln und gleich nach dem ersten Aufbau der 3D-Szene das Spiel beenden |

Von jedem der 60 Beete aus erreicht der Test per Pfeiltasten alle übrigen. Die Regeln prüfen außerdem alle 3.600 Kombinationen aus Start- und Zielfeld eines Gartenstrichs in beiden Richtungen. Der Rundgang prüft Brücke, Ufer, Bäume, Sitzplätze und die Öffnung eines Rosenbogens. Bei Codes und Bilddateien gibt es auch Gegenproben mit beschädigten, unvollständigen oder fremden Daten. Der Besuch eines Entwurfs lässt den eigenen Garten samt Sicherungskopie unverändert.

## Mühlenjahr und Lösbarkeit

Die [Simulation](../tests/WoodlandTests.Mill.cs) spielt 100 verschiedene Zufallsfolgen pro Bach mit einer festen Strategie und regulären Karten. Pro Tag vergleicht sie die Vorschau mit der tatsächlichen Abrechnung. Ein getrenntes Szenario prüft die Prognose über mehrere Tage. Beim Stauen ohne Pflanzungen füllt sich der Speicher des Mühlbachs an Tag 3 genau. Die Vorschau weist erst ab Tag 4 Überlauf aus. Die Wasseranzeige begrenzt die tatsächliche Änderung bei 0 und 30. Die Ergebnisse zeigen, was diese Strategie unter den gewählten Bedingungen erreicht. Sie sagen keine Gewinnquote für Menschen voraus.

| Bach | Gewonnen | Siege mit vier Siegeln | Höchste Kraft |
| --- | ---: | ---: | ---: |
| Mühlbach | 100 von 100 | 88 | 22 |
| Wildbach | 42 von 100 | 34 | 20 |

Der [Rätseltest](../tests/WoodlandTests.Rills.cs) zählt zulässige Endstellungen. Jede der acht Aufgaben hat genau eine vollständig angeschlossene Lösung, wenn symmetrische Drehungen als gleich gelten. Er prüft auch den jeweils nächsten Tipp. Die Mindestzahl an Drehungen bezieht sich auf den Startzustand und berücksichtigt die Kopplung der Zahnräder.

| Nr. | Aufgabe | Platten | Mindestens nötige Drehungen |
| ---: | --- | ---: | ---: |
| 1 | Quellstein | 5 | 1 |
| 2 | Über den Hang | 8 | 7 |
| 3 | Am Gabelbach | 9 | 7 |
| 4 | Mühlengraben | 11 | 9 |
| 5 | Zwillingsräder | 13 | 9 |
| 6 | Der Umweg | 19 | 15 |
| 7 | Frostblüten | 21 | 14 |
| 8 | Der letzte Reif | 24 | 22 |

## Grafik und Bildzeit

Alle [837 Bildzeiten](messwerte-1.2.json) stammen aus 31 getrennten Läufen des [Messprogramms](../tests/benchmark.py) mit je 27 Bildern nach einer Aufwärmphase. Jeder Lauf startet mit einem neuen Benutzerprofil. Die Messung erfolgt in Godot 4.6.3 .NET mit Vulkan Forward+, 1.280 × 720, 3D-Auflösung 100 %, VSync aus, Audioausgabe Dummy. Das Testsystem ist ein Linux-Rechner mit vier CPU-Kernen und Xvfb. **llvmpipe rechnet auf der CPU.** Die Bildzeiten lassen sich nicht auf eine Grafikkarte übertragen.

### Vergleich mit 1.1

Für jedes Motiv stimmte die Kameratransformation in allen Läufen überein. Die Tabelle zeigt das arithmetische Mittel der Laufmediane, die Zeichenaufrufe und die gerenderten Primitive. Die Fuchsansichten verwenden denselben [Spielstand aus Moosgrund](../tests/moosgrund.json). Die Messungen vergleichen den Stand `a41d972` mit `ef1cdfc` und einer Nachmessung bei `e06c75c`. Der Gartenplan kam danach hinzu.

| Motiv | Läufe je Version | Bildzeit 1.1 → 1.2 | Änderung | Zeichenaufrufe | Primitive |
| --- | ---: | ---: | ---: | ---: | ---: |
| Klassische Insel | 3 | 346,23 → 325,16 ms | −6,1 % | 505 → 401 | 418.300 → 302.868 |
| Moosgrund | 3 | 362,90 → 347,73 ms | −4,2 % | 534 → 434 | 473.784 → 366.608 |
| Fuchs in Nahansicht | 4 | 298,43 → 288,22 ms | −3,4 % | 203 → 193 | 265.492 → 232.998 |

Die klassische Insel benötigt 20,6 % weniger Zeichenaufrufe. Der von Godot gemeldete Grafikspeicher sank dort im Mittel von 462,1 auf 434,0 MiB. Boden und Gras teilen Materialressourcen, Gräser am Ufer stehen in größeren Gruppen und die Kronen verwenden in der Entfernung weniger Blattflächen.

**Ausreißer in der Nahansicht.** Im ersten Durchlauf von 1.2 dauerten vier Bilder zwischen 1,97 und 2,42 Sekunden. Die Ursache ist offen. Die drei Wiederholungen hatten ein 90. Perzentil von 300,11, 314,47 und 314,45 ms. Mit dem Ausreißer liegt der Mittelwert der vier 90. Perzentile bei 730,98 ms, in 1.1 bei 329,75 ms. Der günstigere Median belegt hier keine gleichmäßigere Darstellung.

### Neue Spielsituationen

Je ein Durchlauf in der mittleren Grafikstufe. Die beiden Zeilen zur Abendrunde messen denselben Entwurf bei `8ccfdd0`. Die übrigen Messungen sind aus der ersten Reihe. Der ältere Messwert der Abendrunde mit 589 Aufrufen bleibt in den Rohdaten enthalten.

| Situation | Median | 90. Perzentil | Zeichenaufrufe |
| --- | ---: | ---: | ---: |
| Mühlenjahr, Insel | 338,78 ms | 371,66 ms | 447 |
| Mühle mit Kalender | 362,98 ms | 386,28 ms | 269 |
| Abendrunde, 3D-Übersicht | 405,02 ms | 418,71 ms | 590 |
| Abendrunde, Gartenplan | 18,10 ms | 19,61 ms | 162 |
| Spaziergang am Steg | 432,16 ms | 454,46 ms | 546 |
| Werkstatt, achte Aufgabe | 15,44 ms | 20,31 ms | 192 |
| 60 Rosenbögen | 355,02 ms | 373,45 ms | 421 |
| 60 Laternen | 358,83 ms | 388,31 ms | 421 |

Auf der klassischen Insel ergab die Sparstufe 264,98 ms, die höchste Stufe 667,92 ms. Im Plan und an der Werkbank pausiert die 3D-Ausgabe. Die Szene bleibt im Speicher. Im Plan erfasst der Editor jede Aktion im Verlauf und in der Gartendatei. Erst wenn wieder eine 3D-Ansicht gebraucht wird, gleicht er den sichtbaren Garten mit dem Entwurf ab.

## Paketprüfung

Die Desktop-Fassungen stammen aus einem frischen Klon des lokalen Forks bei `4604ac1`. Das .NET SDK 8.0.428 kompilierte das Projekt ohne Warnungen oder Fehler. Godot 4.6.3 .NET importierte die Quelldateien ohne bestehendes `.godot`-Verzeichnis. Beide Release-Exporte ließen sich mitsamt .NET-Laufzeit, Kurzanleitung und Lizenzhinweisen entpacken.

- **Regeln und Spielablauf** umfassen 1.220 Prüfungen zu Regeln und Ressourcen, 162 zur Waldpartie, 146 zum Mühlenjahr im Exportlauf, 137 zum Garten und 155 zur Werkstatt. Im Mühlenjahr hängt die genaue Zahl der Bedieneingaben von den gezogenen Karten ab. Fehlt eine Pflanze, tauscht der Test über das normale Angebot.
- **Grafik und Bedienung** umfassen 31 Prüfungen mit echten Bilddateien, 22 beim schnellen Beenden und 92 beim Wechsel zwischen Hauptmenü, Garten, Werkstatt und Mühlenjahr. Nach der Rückkehr ins Hauptmenü blieb in allen acht Fällen keine alte Kamera aktiv. Das Menü hatte bei der Einzelmessung jedes Mal 375 Knoten und die Anzahl verwaister Knoten blieb bei null.
- **Fenstergrößen** umfassen insgesamt 896 Prüfungen sichtbarer Bedienelemente auf 23 Seiten in vier Formaten. Geprüft wurden 960 × 540, 1.024 × 768, 1.680 × 720 und 1.280 × 800. Nach jeder Größenänderung setzte der Test auf vier Randfeldern im Gartenplan eine Pflanze, prüfte die genaue Stelle in der gespeicherten Datei und nahm die Änderung zurück.

Die Mühlenkamera verwendet auf llvmpipe dieselbe Korrektur ungültiger Farbwerte wie die Nahansichten. Bei einer frühen Testreihe über mehrere Szenenwechsel meldete Godot erst beim Beenden noch belegte Grafikressourcen. Der Kameraeffekt gibt seine Referenzen jetzt beim Verlassen der Szene frei. Das Spiel entfernt beim Schließen auch im Hauptmenü die zwischengespeicherte Szene vor dem Ende des Renderers. Die erneuten Tests schlossen ohne diese Meldungen.

### Spielstände in den entpackten Fassungen

Für jeden Lauf erhielt das Spiel ein eigenes Profil mit einer Kopie einer älteren Partie. In beiden Fällen stimmte die Datei `waldpartie.json` nach dem Spielen der neuen Modi und vor dem Fortsetzen der Waldpartie Byte für Byte mit der ursprünglichen Kopie überein.

- **Linux x86-64** lud das Mühlenjahr am ersten Tag mit der Einstellung „Mahlen“. Die Vorschau berechnete für Tag 4 beim Stauen 30 Wasser und 3 Überlauf, beim Gießen 17 Wasser ohne Überlauf. Nach dem Verwerfen stand das Wehr weiter auf „Mahlen“. In der Mühlenansicht entstand eine PNG. Der eigene Garten mit 48 belegten Feldern blieb beim Besuch der Winterpostkarte „Lichterufer“ unverändert. Danach ließ sich Moosgrund aus 1.1 an Tag 3 mit 16 Wasser fortsetzen und der Fuchs am Steg besuchen.
- **Windows x86-64 unter Wine 10** schloss die ersten beiden Aufgaben der Werkstatt in einem und sieben Zügen ab. Nach Übernahme der freigespielten Rosenlaube zeigte der Gartenplan 47 belegte Felder und neun verbundene Wege. Vom Steg ging es zu Fuß zurück in die Werkstatt und zur achten Aufgabe. Danach ließ sich Mondhain aus 1.0 an Tag 1 mit 22 Wasser fortsetzen. Die neue Wasservorschau war auch dort verfügbar.

Beide Prozesse beendeten sich über das Pausenmenü mit Status 0. Godot meldete in beiden Läufen die Umwandlung von RGB8 in RGBA8 für den verwendeten Vulkan-Treiber. Es gab keine Skriptfehler oder Meldungen über verbliebene Renderressourcen. Beide Läufe verwendeten Xvfb, llvmpipe mit LLVM 19.1.7 und den Dummy-Audiotreiber. Die Tests sagen nichts über die Bildrate auf einer Grafikkarte, den Klang über Lautsprecher oder die Ausführung unter nativem Windows aus.

Die automatischen Prüfungen lassen sich mit `python3 tests/check.py --photos --layouts --cycles` in einer grafischen Sitzung wiederholen. Die [Entwicklungsanleitung](Entwicklung.md) beschreibt Einrichtung und Export. Für die Weitergabe gelten die [Hinweise zu Quellen und Nutzungsrechten](Quellen.md).
