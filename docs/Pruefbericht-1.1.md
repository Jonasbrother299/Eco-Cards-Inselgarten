# Prüfbericht zur Waldchronik 1.1.0

Die Desktop-Pakete verwenden den Spielcode von `95ab679`. Die Grafikmessungen entstanden bei `05d755a`. Seither wurde im Spielcode ausschließlich der Menüwechsel während einer Blende korrigiert. Als Vergleich dient die archivierte Waldchronik 1.0 bei `2890122`. Den Vergleich mit dem ursprünglichen Projekt `93984da` enthält der [Prüfbericht zu 1.0](Pruefbericht-1.0.md).

## Was beim Spielen geprüft wurde

- Die [344 Prüfungen zu Regeln und Ressourcen](../tests/WoodlandTests.cs) behandeln unter anderem Licht, Wasser, Tageswälder, Spielstände aus 1.0, Brückenwege, Wachstumsstufen der Lilien und die Zuordnung der Fotos.
- Die [158 Prüfungen des Spielablaufs](../tests/Playthrough.gd) durchlaufen unter anderem Pflanzen, Rücknahme, Tageswechsel, Sieg und Niederlage. Sie prüfen den Wechsel zwischen Insel, Tierkamera, Fotomodus, Album und Menü. Ein Test simuliert das Schließen des Fensters während eines erneuten Besuchs und vergleicht danach Partie, Sicherung und Spielstatistik.
- Beim grafischen Durchlauf von Moosgrund erreichte die Insel an Tag 3 mit 13 Wasser das erste Tierziel. An Tag 9 lag der Vorrat bei 19. Acht Wasser Ertrag, fünf Verbrauch und vier durch Starkregen ergaben 26. Die Anzeige begrenzte den Vorrat auf 25 und wies den überzähligen Tropfen aus.
- In den vier Tieransichten ließen sich alle zwölf Motive fotografieren, als PNG speichern und im Waldalbum öffnen. Ein Test führte unmittelbar nacheinander vom Album zum Falter, zum Waldkauz, zur Entenfamilie und zum Fuchs. Die letzten drei Eingaben erfolgten noch während der Menüblende. Nach jeder Rückkehr blieben Spielstand und Sicherung gleich. Godot meldete im Menü jeweils 434 Knoten und keinen verwaisten Knoten.
- In einem weiteren Durchlauf standen hohe Bäume zwischen Tier und Kamera. Die betroffenen Bäume waren während der Nahaufnahme ausgeblendet und nach der Rückkehr zur Insel wieder sichtbar.
- Bei der Entenfamilie prüft der Test die Abstände der Tiere an 120 Positionen auf dem Weg vom Schilf zum Ufer. Beim Abendlicht prüft er die Rückkehr zur vorherigen Beleuchtung und den unveränderten Stand der Partie.
- Bei 960 × 540, 1.024 × 768, 1.280 × 800 und 1.680 × 720 wurden Kapitelwahl, Album, vergrößerte Bilder, angehaltene Ankunft, Abendlicht, Fotomodus, Insel und Lichtkarte geprüft. In allen vier Formaten lagen die Schaltflächen innerhalb des Fensters. Bei geöffnetem Tagebuch gingen Mausklicks an die sichtbare Seite, auch dort, wo auf der verdeckten Insel ein anderer Knopf lag.

## Spielbalance

Das Testprogramm spielte 120 aufeinanderfolgende Tageswälder ab dem 1. Dezember 2026. Es nutzte den Wachstumstag, kombinierte Moos und Pilz und wählte weitere Pflanzen je nach Kapitel und Wasservorrat. In der Schilfbucht folgte es dem Vorschlag der Lichtkarte. Die Strategie kennt weder das kommende Wetter noch die nächsten Handkarten.

| Kapitel | Siege | Niederlagen | Nach 55 Tagen offen | Mittlere Dauer gewonnener Partien |
| --- | ---: | ---: | ---: | ---: |
| Moosgrund | 30 | 0 | 0 | 7,8 Tage |
| Blütenpfad | 29 | 1 | 0 | 15,1 Tage |
| Mondhain | 28 | 2 | 0 | 22,9 Tage |
| Schilfbucht | 29 | 1 | 0 | 17,8 Tage |

Alle vier Kapitel waren mit dieser Strategie lösbar. Schwierigkeit und Spielspaß für Menschen lassen sich aus den 116 Siegen nicht ablesen.

### Neun Waldrätsel

Für jedes Rätsel wurden alle vollständigen legalen Platzierungen der Handkarten ermittelt. Gleiche Endstellungen zählen einmal. Alle Aufgaben wurden zusätzlich über die grafische Oberfläche gelöst.

| Rätsel | Unterschiedliche Endstellungen | Lösungen |
| --- | ---: | ---: |
| Ein weiches Bett | 4 | 1 |
| Drei Blüten | 60 | 3 |
| Zwischen den Birken | 20 | 2 |
| Ein neuer Schatten | 55 | 2 |
| Das Pilzgeflecht | 72 | 3 |
| Der ganze Wald | 226 | 1 |
| Blüte am Steg | 217 | 1 |
| Die Westbrücke | 1.158 | 2 |
| Der lange Weg | 3.030 | 1 |
| **Gesamt** | **4.842** | **16** |

## Grafik und Bildzeit

Die Messungen liefen unter Linux mit Godot 4.6.3 .NET, Vulkan Forward+ und **Mesa llvmpipe**. Dieser Renderer berechnet die Bilder auf der CPU. Die gemessenen Zeiten gelten für diese Cloud-Umgebung. Sie erlauben keine Aussage über die Bildrate auf einer physischen Grafikkarte.

Das [Messprogramm](../tests/benchmark.py) startet jede Partie mit leerem Profil, 1.280 × 720 Pixeln, voller 3D-Auflösung und ausgeschalteter vertikaler Synchronisation. Jeder Lauf umfasst 27 Bilder nach der Aufwärmphase. Auf der klassischen Insel sind das zwölf Bilder, beim Laden des [Moosgrund-Spielstands](../tests/moosgrund.json) 15 und beim Besuch weitere zwölf. Pro Vergleich wechselte die Reihenfolge der beiden Fassungen. Kein weiterer Grafiktest lief gleichzeitig.

Die Spannen zeigen den kleinsten und größten Wert der einzelnen Läufe. Der Median ist der mittlere Messwert der 27 sortierten Bildzeiten. Das 90. Perzentil ist der 25. Wert. Beide Angaben sind in Millisekunden pro Bild, kleinere Werte sind besser. Die Zeichenaufrufe und den gemeldeten Grafikspeicher erfasst Godot am Ende jedes Laufs.

| Szene | Version | Stufe | Läufe | Median in ms | 90. Perzentil in ms | Zeichenaufrufe | Speicher in MiB |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Moosgrund | 1.0 | Ausgewogen | 2 | 496,6–504,5 | 530,9–544,3 | 602 | 545,3 |
| Moosgrund | 1.1 | Ausgewogen | 2 | 362,1–363,3 | 390,2–396,0 | 534 | 484,9 |
| Klassische Insel | 1.0 | Ausgewogen | 2 | 469,3–493,3 | 488,0–522,3 | 568 | 523,8 |
| Klassische Insel | 1.1 | Ausgewogen | 2 | 333,6–349,6 | 366,3–372,5 | 505 | 462,1 |
| Klassische Insel | 1.1 | Sparsam | 2 | 281,8–286,0 | 294,5–295,7 | 507 | 460,3 |
| Klassische Insel | 1.1 | Detailreich | 2 | 650,5–655,3 | 690,4–704,0 | 507 | 481,9 |
| Fuchsbesuch | 1.0 | Ausgewogen | 2 | 305,2–308,3 | 322,7–323,7 | 262 | 546,1 |
| Fuchsbesuch | 1.1 | Ausgewogen | 2 | 295,9–296,9 | 311,9–322,3 | 203 | 486,5 |

In **Moosgrund** sank das Mittel der Laufmediane bei identischer Kamera von 500,6 auf 362,7 ms. Das sind **27,5 % weniger Bildzeit**. Beide Fassungen zeigen dieselbe Partie an Tag 2 mit 18 Wasser, zwei gesetzten Karten und freigespieltem Fuchs. In 1.1 gehören der Steg und der Wurzelbau zur Szene. Auf der **klassischen Insel** ohne Tierauftrag sank der entsprechende Wert von 481,3 auf 341,6 ms. Das entspricht einer Verringerung um 29,0 %.

Beim **Fuchsbesuch** steht die Kamera in 1.1 tiefer und schaut entlang der Brücke. Das Mittel der Laufmediane sank um 3,4 % von 306,8 auf 296,4 ms. Der Messwert umfasst die gesamte Ansicht einschließlich Perspektive, Modell, Animation und Tiefenunschärfe. Der Beitrag einzelner Änderungen lässt sich daraus nicht ableiten.

Die [Rohdaten](messwerte-1.1.json) enthalten alle Einzelmessungen, die Reihenfolge, die Kameratransformationen und die Versionsstände. Die [Testanleitung](Entwicklung.md) beschreibt, wie sich die Messungen wiederholen lassen.

## Modelle und Animation

Die [Modellwerkzeuge](../tests/art) erzeugen die Oberflächen vor dem Export. Die Tierkamera verwendet das feinere Modell. Die [Animation](../scripts/visitors) treibt in beiden Ansichten dasselbe Skelett an. Beim Fuchs folgen die Pfoten den einzelnen Bohlen, während der Schweif nachschwingt. Für die Wiese am Wurzelbau kommt der [bestehende Grasshader](../shaders/anime-grass.gdshader) zum Einsatz.

| Modell | Dreiecke in der Nähe | Dreiecke auf Distanz |
| --- | ---: | ---: |
| Rotfuchs | 19.150 | 7.429 |
| Schwalbenschwanz | 17.532 | 4.614 |
| Waldkauz | 27.252 | 9.094 |
| Stockente | 13.864 | 4.928 |
| Je Entenküken | 12.208 | 4.568 |
| Spinnenlilie | 5.752 | 1.000 |
| Knospe | 532 | 130 |
| Moospolster | 860 | 114 |
| Pilz | 456 | 120 |

Die Werte gelten pro Modell. Der Wurzelbau hat 9.234 Dreiecke. Für die Glühwürmchen genügen 25 animierte Leuchtflächen mit jeweils zwei Dreiecken. Lichtpunkte vor dem Tier blenden bei der Annäherung an die Kamera aus.

## Desktop-Pakete

Der frische Klon ließ sich mit Godot 4.6.3 .NET und dem .NET SDK 8.0.428 kompilieren, importieren und für beide Zielsysteme exportieren. In den Paketen sind die Laufzeit, die PCK-Datei, eine Kurzanleitung und die [Lizenzhinweise](Quellen.md) enthalten. Die Tests liefen aus den wieder entpackten ZIP-Dateien in eigenen Profilen. Sie umfassen den ersten Export und die Wiederholung nach der Korrektur des Menüwechsels.

| Plattform | Geprüfter Ablauf |
| --- | --- |
| Linux x86-64 | Moos und Pilz per Tastatur setzen, Wachstumstag wählen, Tier besuchen, Ankunft anhalten, Zeitregler bedienen, die drei Fuchsmotive fotografieren, dabei den Rahmen wechseln, speichern und ins Menü zurückkehren. Nach dem Neustart den Fuchs aus dem Album erneut besuchen und geordnet beenden. Spielstand und Sicherung blieben bei diesem Besuch bytegleich. |
| Windows x86-64 unter Wine 10 | Eine gespeicherte Partie aus 1.0 im Mondhain fortsetzen, Lichtkarte prüfen, Postkarte speichern und aus der Pause beenden. In einem zweiten Test eine vorbereitete Schilfbucht mit Lichterpfad laden, die Entenfamilie im Abendlicht fotografieren und das neue Bild über F12 im Album öffnen. |

Im letzten Linux-Export wurde der Fuchs mit mehreren schnellen Enter-Eingaben erneut aufgerufen und die Aufnahme „Leise Pfoten“ bei 7,72 Sekunden gespeichert. Im letzten Windows-Export unter Wine gelang der Wechsel vom Waldkauz zur Entenfamilie über die Pfeiltasten und Enter. Nach beiden Testreihen waren die laufenden Partien und die Sicherungen bytegenau erhalten.

Die Spielprotokolle der fertigen Pakete enthielten keine Godot-Fehler. Bei einigen Texturen meldete der Vulkan-Treiber über Godot die automatische Umwandlung von RGB8 in RGBA8. Für einzelne ungültige Farbwerte vor Tiefenunschärfe und Leuchteffekt gibt es auf llvmpipe eine [Korrektur](../scripts/visitors/PortraitPixels.cs), die nur bei Tierbesuchen auf diesem Software-Renderer aktiv ist.

Die Audiotests verwendeten einen virtuellen Treiber. Klang und Latenz an echten Lautsprechern, ein natives Windows-System und physische Grafikkarten wurden in dieser Umgebung nicht geprüft. Die [Entwicklungsanleitung](Entwicklung.md) beschreibt die Testbefehle und die Ablage der Spielstände.
