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
