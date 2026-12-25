# Prüfbericht zur Waldchronik 1.0.0

Ausgangspunkt ist [93984da](https://github.com/Jonasbrother299/Game_Design_Prototyp_2026/tree/93984da2b33534d0314f748195705b60aacf60ff). Die Desktop-Pakete basieren auf dem Spielcode in `b16e1d5`. Der [Leitfaden für die Entwicklung](Entwicklung.md) beschreibt den Import und die Testbefehle.

## Was die Tests abdecken

- **229 Prüfungen zu Regeln und Ressourcen** mit [WoodlandTests.cs](../tests/WoodlandTests.cs). Unter anderem Licht, Wasser, Nachbarn, Kartenziehen, Kapitelziele, Tauschen, Morgentau, Rücknahme in beliebiger Reihenfolge, Wiederherstellung, Erfolge und die Maße aller 13 Farbtabellen.
- **80 Prüfungen des Spielablaufs** mit [Playthrough.gd](../tests/Playthrough.gd). Ein temporäres Profil durchläuft Menü, Insel, Lichtkarte, Tierbesuch, Pause, Einstellungen, Rätsel, Fortsetzen, Sieg, Weiterspielen, Niederlage, Neustart und Schließen. Der Test betätigt Schaltflächen über ihre Signale und sendet Tastatureingaben. Ein absichtlich langes Einzelbild prüft die Messung der aktiven Spielzeit.
- **Wiederholte Szenenwechsel** in einem zusätzlichen Diagnoselauf. Nach drei Wechseln von der Insel ins Hauptmenü blieb die Zahl der Knoten im Menü konstant. Godot meldete jeweils null verwaiste Knoten.
- **Sichtprüfung** in virtuellen Fenstern von 960 × 540 bis 1280 × 720. Geprüft wurden unter anderem die sechs Rätsel, alle Tieransichten, Rahmen und PNG-Ausgabe, der Verlust des letzten Wassertropfens, Auswertung und Rückkehr zur Insel.

## Spielbalance

Der Test spielt 90 aufeinanderfolgende Tageswälder ab dem 1. Dezember 2026 mit Wetter. Die feste Strategie nutzt die Wachstumsgabe am ersten Tag, legt Moos neben Pilze, wartet bei kostspieligen Pflanzen auf Wasser und tauscht kein Saatgut. Sie kennt die künftigen Karten und Ereignisse nicht. Die Grenze liegt bei 55 Tagen pro Partie.

| Kapitel | Siege | Niederlagen | Noch offen | Mittlere Dauer gewonnener Partien |
| --- | ---: | ---: | ---: | ---: |
| Moosgrund | 30 | 0 | 0 | 7,4 Tage |
| Blütenpfad | 30 | 0 | 0 | 14,3 Tage |
| Mondhain | 28 | 2 | 0 | 24,3 Tage |

Diese Stichprobe belegt, dass die Kapitel mit einer einfachen Strategie erreichbar sind. Wie herausfordernd Menschen die Aufgaben finden, lässt sich daraus nicht ableiten.

### Waldrätsel

Der Test probiert alle legalen Platzierungen der Handkarten aus. Er zählt Endstellungen unabhängig von der Reihenfolge gleichartiger Züge. Alle sechs Aufgaben wurden zusätzlich über die grafische Oberfläche gelöst.

| Rätsel | Unterschiedliche vollständige Endstellungen | Davon erfolgreich |
| --- | ---: | ---: |
| Ein weiches Bett | 4 | 1 |
| Drei Blüten | 60 | 3 |
| Zwischen den Birken | 20 | 2 |
| Ein neuer Schatten | 55 | 2 |
| Das Pilzgeflecht | 72 | 3 |
| Der ganze Wald | 226 | 1 |
| **Gesamt** | **437** | **12** |

## Grafik und Bildzeit

Alle Messungen stammen vom **CPU-Renderer Mesa llvmpipe mit LLVM 19.1.7** unter Linux, Godot 4.6.3 .NET und Vulkan Forward+. Der Aufbau ermöglicht einen Vergleich in der Cloud. Auf einer physischen Grafikkarte können sich sowohl die absolute Bildzeit als auch der Unterschied zwischen den Stufen deutlich ändern.

### Spielbare Insel

Die [Messszene](../tests/Benchmark.gd) öffnet das klassische Spiel ohne Eingaben und stellt in beiden Versionen dieselbe Kamera ein. Auflösung 1280 × 720, 3D-Skalierung 100 %, VSync aus. Jeder Lauf beginnt mit zwölf Bildern zum Aufwärmen. Danach werden 27 Einzelbildzeiten erfasst. Eine Bildschirmaufnahme erfolgt erst nach der Messung. Die folgenden Bereiche geben die kleinsten und größten Werte über die einzelnen Läufe wieder. Bei der Bildzeit ist weniger besser.

| Stand und Grafikstufe | Läufe | Median in ms pro Bild | 90. Perzentil in ms | Zeichenaufrufe |
| --- | ---: | ---: | ---: | ---: |
| Ausgangsversion 93984da | 2 | 1.705–2.103 | 1.808–2.172 | 542 |
| Waldchronik · Detailreich | 3 | 846–863 | 900–911 | 575 |
| Waldchronik · Ausgewogen, Standard | 4 | 470–483 | 497–543 | 568 |
| Waldchronik · Sparsam | 3 | 332–356 | 349–392 | 569 |

Selbst der langsamste Median der neuen Standardstufe liegt in diesem Aufbau rund **72 % unter dem schnellsten Median der Ausgangsversion**. Die dreidimensionale Szene bleibt in der Softwaredarstellung langsam. Der Vergleich misst auch die bewussten Detailänderungen an Gras, Blattwerk und Kantenglättung. Er sagt nichts über eine garantierte Bildrate aus.

Die [Rohdaten](messwerte.json) enthalten unter anderem die 27 Messwerte jedes Laufs, die Kameratransformation und die Renderstatistiken. Beide Vergleichsläufe der ursprünglichen Fassung meldeten nach der Messung beim Beenden noch belegte Grafikressourcen. Die Bildzeiten wurden zuvor vollständig erfasst. Die Messläufe der Waldchronik hatten diesen Fehler nicht.

### Vollständig verdeckte Insel

Wenn das Tagebuch oder die Spielpause die Insel ganz verdeckt, pausiert die Waldchronik die 3D-Darstellung. Die Renderdiagnose lässt sie für die Messung aktiv. Ein Vergleich der Zwischenstände `0f238c4` und `076f08e` über jeweils 15 Bilder pro Ansicht ergab folgende Medianwerte.

| Ansicht | Vorher | Nachher |
| --- | ---: | ---: |
| Tagebuch | 494 ms | 20 ms |
| Lichtkarte | 462 ms | 24 ms |
| Pause | 468 ms | 10 ms |
| Zurück auf der Insel | 485 ms | 464 ms |

Der letzte Wert prüft die Rückkehr zur aktiven Insel. Die Aufnahme einer Postkarte und der Tierbesuch benötigen weiterhin eine gerenderte Szene.

## Desktop-Pakete

Der abschließende Build erfolgte aus einem frischen Klon der eigenständigen Git-Kopie. Die C#-Kompilierung, der Import und beide Exporte liefen ohne Warnungen und Fehler. Die ZIP-Dateien wurden überprüft, in eigene Ordner entpackt und von dort gestartet. Die Prüfungen der Binärdateien liefen mit Tastatur- und Mauseingaben in isolierten virtuellen Fenstern.

| Paket | Geprüfter Ablauf |
| --- | --- |
| Linux x86-64 | Kapitelwahl, Mausplatzierung, Rücknahme, Tastatursteuerung, Wachstumsgabe, Fuchsbesuch, PNG, Sieg mit 25 Wasser, Tagesverlauf, Inselansicht und ordentliches Beenden über das Hauptmenü |
| Windows x86-64 unter Wine 10 | Gespeicherten Mondhain wieder öffnen, Fotomodus und PNG, gespeicherte Rätselerfolge, erstes Rätsel per Tastatur lösen, Beenden aus der Pause und aus dem Hauptmenü |

Bei einem früheren kalten Import meldete Godot eine doppelte Registrierung von `LayeredTextureImport`. Die erzeugten Texturen stimmten bytegenau mit denen eines zweiten Klons überein. Nach der Umstellung einer bisher komprimierten Farbtabelle werden die Abmessungen aller 13 Farbwürfel bei jedem Test geprüft. Der letzte frische Klon importierte ohne diesen Hinweis.

Die Testumgebung verwendete einen virtuellen Audiotreiber. Stummschalten, Lautstärkeeinstellungen und die Freigabe der Audiostreams wurden geprüft. Klang, Latenz an echten Lautsprechern, native Windows-Hardware, dedizierte Grafikkarten und subjektiver Spielspaß sind hier nicht bewertet. Die Windows-Datei ist nicht digital signiert.
