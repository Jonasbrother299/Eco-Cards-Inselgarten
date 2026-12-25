# Einrichtung und Export

## Die unabhängige Kopie öffnen

Das vollständige Git-Bundle enthält die Historie des Ausgangsprojekts, der Waldchronik 1.0, der Fassung 1.1 und der Version 1.2. Du kannst es ohne Verbindung zu GitHub klonen. Führe diesen Befehl im Ordner der heruntergeladenen Datei aus.

```sh
git clone --branch feature/waldchronik EcoCards-Waldchronik-1.2.bundle Eco-Cards-Waldchronik
cd Eco-Cards-Waldchronik
```

Der ursprüngliche Stand ist über den Commit `93984da` und im vollständigen Bundle über `origin/archiv/eco-cards-93984da` erreichbar. Die Fassung 1.0 liegt auf `origin/archiv/waldchronik-1.0` bei `2890122`. Die Fassung 1.1 liegt auf `origin/archiv/waldchronik-1.1` bei `a41d972`. Der Remote `origin` dieses Klons zeigt zunächst auf die lokale Bundle-Datei. Ein späteres Veröffentlichen in einem eigenen Repository erfordert eine eigene Zieladresse.

### Kleines Update für eine vorhandene Kopie

Das Update-Bundle setzt die Historie bis einschließlich `93984da` voraus. Wenn das Ausgangsprojekt und die Datei nebeneinander liegen, kannst du in einem eigenen Ordner weiterarbeiten. Das folgende Beispiel lässt den ursprünglichen Arbeitsordner unverändert.

```sh
git clone --no-hardlinks Game_Design_Prototyp_2026 Eco-Cards-Waldchronik
cd Eco-Cards-Waldchronik
git bundle verify ../EcoCards-Waldchronik-1.2-Update.bundle
git fetch ../EcoCards-Waldchronik-1.2-Update.bundle refs/heads/feature/waldchronik
git switch -c feature/waldchronik FETCH_HEAD
```

Für eine bestehende, unveränderte Waldchronik 1.0 oder 1.1 genügen diese Befehle im Projektordner. Der zweite Befehl legt vor dem Zusammenführen einen lokalen Sicherungszweig an. Falls dieser Name bereits belegt ist, wähle einen freien Namen.

```sh
git switch feature/waldchronik
git branch sicherung/vor-1.2 HEAD
git bundle verify ../EcoCards-Waldchronik-1.2-Update.bundle
git fetch ../EcoCards-Waldchronik-1.2-Update.bundle refs/heads/feature/waldchronik
git merge --ff-only FETCH_HEAD
```

## Start aus dem Quellcode

Das Projekt verwendet die **.NET-Ausgabe von Godot 4.6.3**, das **.NET 8 SDK** und den Forward+-Renderer. Für die neun Blender-Quelldateien muss Godot eine Blender-Installation finden. Falls nötig, unter **Editor → Editor-Einstellungen → FileSystem → Import → Blender** den Ordner der Blender-Anwendung setzen. Für die fertigen Pakete werden weder Editor noch Blender benötigt.

1. Das Repository klonen und zum Projektordner wechseln. Der Unterordner `.godot` wird beim Import neu angelegt.
2. C# kompilieren, damit die benutzerdefinierten Ressourcen schon beim Import bekannt sind.
3. Das Projekt in Godot importieren und den ersten Import abwarten. **F5** startet das Hauptmenü. Die folgenden Befehle nutzen den Namen `godot` für die .NET-Ausgabe im Suchpfad.

```sh
dotnet build GameDesign-Prototyp.sln
godot --headless --import
godot
```

Der erste Import und die erste Shader-Kompilierung können deutlich länger dauern als weitere Starts. Ein fehlgeschlagener Blender-Import lässt sich nach Korrektur des Pfades im Import-Dock wiederholen. Die ausführbare Datei einer fertigen Version braucht keine Blender-Anbindung.

## Tests

```sh
godot --headless tests/WoodlandTests.tscn
```

Unter Linux prüft der folgende Befehl zusätzlich die Waldpartie, das Mühlenjahr, den Inselgarten und die Werkstatt über die Benutzeroberfläche. Die Tests legen eigene temporäre Godot-Profile an. Die GDScript-Dateien für die Oberflächen- und Grafiktests verweigern den Start in einem normalen Benutzerprofil.

```sh
python3 tests/check.py
```

Mit `python3 tests/check.py --photos` kommt auf einem Vulkan-Desktop ein Durchlauf mit echten PNG-Aufnahmen hinzu. Er prüft Blickrichtung, Zoom und Sitzposition nach einem Import aus der Galerie sowie per Dateiabwurf. Ein zweiter Test beendet das Spiel gleich nach der ersten Besichtigung aus der Werkstatt. Mit `--layouts` prüft der Testlauf zusätzlich die Lage der Bedienelemente bei 960 × 540, 1024 × 768, 1680 × 720 und 1280 × 800. Der Test baut außerdem an den vier Rändern des Gartenplans und überprüft das Feld anhand der gespeicherten Koordinaten. Dafür muss die Desktop-Auflösung die entsprechenden Fenstergrößen zulassen. Mit `--cycles` wechselt das Spiel achtmal vom Menü zum Garten oder zur Mühle und zurück. Dabei prüft es die Kameras, die aktive Ansicht, die Zahl der Knoten und das Beenden nach mehreren Wechseln. Alle Optionen lassen sich kombinieren.

Für die Grafikmessung ist ein Desktop mit Vulkan-Unterstützung nötig. Das Spiel öffnet ein 1280 × 720 großes Fenster. Das Fenster während der Messung unverändert lassen. Für reproduzierbare Bedingungen immer nur einen Lauf gleichzeitig starten.

```sh
python3 tests/benchmark.py
python3 tests/benchmark.py --detail economy
python3 tests/benchmark.py --detail full
python3 tests/benchmark.py --scene fox
python3 tests/benchmark.py --scene portrait --frame fuchs.png
python3 tests/benchmark.py --scene calendar
python3 tests/benchmark.py --scene garden
python3 tests/benchmark.py --scene plan
python3 tests/benchmark.py --scene walk
python3 tests/benchmark.py --scene workshop
```

Mit `--source /pfad/zur/anderen/kopie` lässt sich ein zweiter, bereits kompilierter und importierter Projektstand prüfen. `--frame vergleich.png` speichert ein Vergleichsbild nach der Messung. Die Ausgabe enthält Median, 90. Perzentil, alle Messwerte, Kameratransformation und Renderstatistiken als JSON. Engine-Fehler führen auch dann zu einem Fehlercode, wenn die Messwerte bereits vorliegen.

Ohne `--scene` öffnet der Test die klassische Insel. Die Varianten `fox` und `portrait` laden denselben [Moosgrund-Spielstand](../tests/moosgrund.json). Die erste misst die Insel mit dem Fuchs am Ufer. Die zweite öffnet zusätzlich die jeweilige Tierkamera. Mit `mill` und `calendar` prüft der Test die [Mühlenpartie](../tests/muehlenjahr.json) auf der Insel und an der Mühle. Die Varianten `garden`, `plan`, `walk` und `workshop` starten die Abendrunde und zeigen die 3D-Übersicht, den Gartenplan, die Brücke oder die achte Werkbankaufgabe. Mit `arches` und `lanterns` lassen sich alle 60 Felder mit Rosenbögen oder Laternen belegen. Vor einer Messreihe alle anderen 3D-Anwendungen und laufenden Builds beenden.

## Desktop-Builds

Die zu Godot 4.6.3 passenden **.NET-Exportvorlagen** installieren. Beim ersten Export lädt .NET gegebenenfalls die Laufzeitpakete für die Zielplattform. Für Windows und Linux sind x86-64-Voreinstellungen in [export_presets.cfg](../export_presets.cfg) hinterlegt. Unter Linux können beide Exporte nacheinander erzeugt werden.

```sh
mkdir -p builds/windows builds/linux
godot --headless --export-release "Windows Desktop" builds/windows/EcoCards.exe
godot --headless --export-release Linux builds/linux/EcoCards.x86_64
```

Der Editor bietet dieselben Vorlagen unter **Projekt → Exportieren**. Für die Weitergabe gehören die ausführbare Datei, die PCK-Datei, der komplette `data_GameDesign-Prototyp_…`-Ordner und die [Lizenzhinweise](Quellen.md) zusammen. Beim Verpacken unter Linux das Ausführungsrecht der Startdatei erhalten.

## Daten und Architektur

| Bereich | Einstieg |
| --- | --- |
| Start, Laden und Fensterwechsel | [MainMenu](../scripts/UI/MainMenu.cs), [SceneTransition](../scripts/UI/SceneTransition.cs) |
| Spielablauf | [GameManager](../scripts/game/GameManager.cs), [TurnManager](../scripts/game/TurnManager.cs) |
| Licht, Wasser und Nachbarschaft | [BoardData](../scripts/board/BoardData.cs), [WaterBalanceCalculator](../scripts/game/turn/WaterBalanceCalculator.cs) |
| Pflanzen und Wetter | [GameConfig](../scripts/game/GameConfig.cs), [Balancing-Ressource](../data/balance/game_balance.tres), [Pflanzen](../data/plants), [Ereignisse](../data/events) |
| Kapitel, Tageswald und Rätsel | [Woodland](../scripts/chronicle/Woodland.cs), [GrovePuzzle](../scripts/chronicle/GrovePuzzle.cs) |
| Grafik und Tiere | [BoardManager](../scripts/board/BoardManager.cs), [Ufer](../scripts/visuals/RiverGarden.cs), [Tiermodelle](../tests/art), [Gelenke](../scripts/visitors/WildlifeRig.cs), [Kamera](../scripts/visitors/ForestVisitor.cs) |
| Brücke und Weg | [Waldpfad](../scripts/visitors/WildlifeTrail.cs), [Brücke](../scripts/visuals/StylizedBridgeController.cs), [Lichterpfad](../scripts/chronicle/LightPath.cs) |
| Waldalbum | [Motive](../scripts/chronicle/ForestAlbum.cs), [Begegnungen](../scripts/chronicle/ForestVisit.cs), [Albumseiten](../scripts/UI/AlbumBook.cs) |
| Mühlenjahr | [Kalender, Bach, Siegel](../scripts/chronicle/MillYear.cs), [Wehr](../scripts/UI/MillView.cs), [Wasservorschau](../scripts/chronicle/WaterForecast.cs) |
| Umgebung | [Jahreszeiten](../scripts/effects/DroughtWorldEffect.Seasons.cs), [Wasserrad](../scripts/mill/WaterMill.cs), [Wimpel](../scripts/mill/WaterMill.Pennants.cs) |
| Inselgarten | [Daten und Verlauf](../scripts/garden/GardenPlan.cs), [Editor](../scripts/garden/GardenStudio.cs), [Gartenplan](../scripts/garden/GardenMap.cs), [Geometrie](../scripts/garden/GardenProps.cs), [Bauplan im PNG](../scripts/garden/GardenPostcard.cs) |
| Spaziergang | [Kamera](../scripts/garden/GardenWalk.cs), [Bewegung und Kollisionen](../scripts/garden/GardenFootpath.cs), [Schritte](../scripts/garden/GardenSound.cs) |
| Mühlenwerkstatt | [Verbindungen](../scripts/workshop/RillPuzzle.cs), [Spielstand](../scripts/workshop/RillNotebook.cs), [Bedienung](../scripts/workshop/RillWorkshop.Input.cs), [Rinnen](../shaders/rill_plate.gdshader) |
| Speichern | [ForestSave](../scripts/chronicle/ForestSave.cs), [Wiederherstellung](../scripts/game/TurnManager.Chronicle.cs) |

Änderungen an Wachstumsdauer, Licht, Pilzbonus und Verbrauch können die Rätsel beeinflussen. Die Tests prüfen alle erreichbaren Endstellungen der neun Aufgaben. Bei geänderten Regeln auch die Hinweise und Texte im Buch kontrollieren.

## Modelle und Pflanzen bearbeiten

Die fertigen Godot-Ressourcen sind im Repository enthalten. Nach Änderungen an den Formen unter [tests/art](../tests/art) lassen sie sich neu erzeugen. Das Kommando überschreibt die zugehörigen `.res`-Dateien im Projekt.

```sh
dotnet build GameDesign-Prototyp.sln
godot --headless tests/art/BakeWildlife.tscn
godot --headless tests/art/BakeMill.tscn
godot --headless tests/art/BakeGarden.tscn
```

Die letzten beiden Befehle erzeugen jeweils zwei Detailstufen für Mühle und Garten. Nach einer Änderung der Gartenobjekte kannst du auf einem grafischen Desktop mit `godot --script tests/art/GardenIcons.gd` die fünf Werkzeugsymbole neu aufnehmen.

Für die Tiere auf der Insel und für die Nahaufnahme gibt es je eine eigene Detailstufe mit demselben Skelett. Die Bewegung entsteht beim Abspielen aus der Position auf dem Weg, der verstrichenen Zeit und der Reaktion des Tieres. Die Zeit lässt sich deshalb auch zurückdrehen. Die Bohlenhöhen aus dem Brückengenerator bestimmen die Höhe der Pfoten. Die Lichtung am Bau verwendet den [Grasshader der Insel](../shaders/anime-grass.gdshader). Knospen, Lilien, Moos und Pilze besitzen vereinfachte Geometrie für größere Entfernungen.

Auf Mesa llvmpipe korrigiert [PortraitPixels](../scripts/visitors/PortraitPixels.cs) einzelne ungültige Farbwerte vor Tiefenunschärfe und Leuchteffekt. Die Korrektur ist auf die Tierkamera dieses Software-Renderers beschränkt.

## Profile und Bilder

Der Ordner `user://` gehört zur Waldchronik. Die ursprüngliche Fassung verwendet `GameDesign-Prototyp`.

- Windows verwendet `%APPDATA%\Godot\app_userdata\Eco Cards - Waldchronik\`.
- Linux verwendet üblicherweise `~/.local/share/godot/app_userdata/Eco Cards - Waldchronik/`. Ist `XDG_DATA_HOME` gesetzt, ersetzt es `~/.local/share`.

Die laufende Partie liegt in `waldpartie.json`, die letzte gültige Fassung in `waldpartie.json.bak`. Sie enthalten auch die Reihenfolge der heutigen Pflanzungen, den Zufallszustand, die Tauschfrist und den Tagesverlauf. Bestzeiten und goldene Eicheln liegen in `waldchronik.cfg` und `waldraetsel.cfg`. Für ein eigenes Backup bei geschlossenem Spiel den gesamten Profilordner kopieren. Der Fotomodus zeigt mit **Ordner öffnen** direkt den Unterordner `Postkarten`.

Die Mühlenpartie liegt in `muehlenjahr.json` mit eigener Sicherung. Die gewählte Wehrstellung gehört zum aktuellen Tag. Die Bilanz speichert für jeden abgeschlossenen Tag die Stellung und ein gegebenenfalls verdientes Siegel. Daraus berechnet das Spiel die Kraft für das aktuelle Jahr. Die Vorschau arbeitet auf einer Kopie der Belegung und verändert weder Hand noch Zufallszustand.

Die drei Gärten liegen in `inselgarten-1.txt`, `inselgarten-2.txt` und `inselgarten-3.txt`. Jeder enthält einen Gartencode mit dem Präfix `Garten1-`, einem Zeichen für Jahreszeit, Licht und Rad und 60 Zeichen für die Felder um die Eiche. Diese Reihenfolge ist in [GardenPlan](../scripts/garden/GardenPlan.cs) festgelegt. Eine abgeschlossene Pinselbewegung speichert alle bemalten Felder zusammen. Der Verlauf zum Rückgängigmachen gilt bis zum Verlassen des Gartens.

Der Gartenplan bearbeitet dieselbe `GardenHistory` wie die Insel. Die Position eines Felds ergibt sich aus seinen axialen Koordinaten und der aktuellen Canvas-Transformation. Die Weganzeige folgt ab dem tatsächlichen Brückenfeld denselben Nachbarschaften wie die Steinverbindungen im 3D-Modell. Beim Planen speichert das Spiel jede abgeschlossene Aktion. Es aktualisiert die 3D-Modelle gesammelt, sobald eine Kamera wieder die Insel zeigt.

Bei **Mit Bauplan** legt das Spiel denselben 69 Zeichen langen Code im ersten `tEXt`-Block direkt nach dem PNG-Header ab. Der Schlüssel lautet `EcoCards-Garten`. Bei Spaziergangsfotos folgt ein optionaler privater PNG-Block `ecVp` mit Versionsnummer, Sitzstatus, Standpunkt, Blickrichtung und Zoom. Beim Einlesen prüft das Spiel die beiden kleinen Datenfelder und ihre CRC, ohne die Pixel zu dekodieren. Für eine Besichtigung muss der Standpunkt auf dem Steg oder einem begehbaren Teil der Insel liegen. Ansonsten beginnt der Besuch wieder am Steg. Der vorübergehende Garten besitzt keinen Speicherplatz. Die Ansicht, die eigene Belegung und der Verlauf bleiben beim Besuch erhalten. Wer die Bilder über einen Messenger teilt, sollte sie als Datei senden, damit dieses Feld erhalten bleibt.

Die Stellungen, Züge und Bestwerte der acht Aufgaben in der Mühlenwerkstatt liegen gemeinsam in `werkstatt.json`. Je zwei gelöste Aufgaben schalten eine Vorlage frei. Die [Auswahl im Hauptmenü](../scripts/garden/GardenBook.Gifts.cs) verwendet dieselben Aufgaben direkt in 2D. Die gewünschte Vorlage reist erst nach Wahl eines Platzes zur Insel. Das Überschreiben des aktuellen Gartens erfordert die separate Übernahme der Vorschau. Die Werkstatt und jeder Garten besitzen eine eigene Sicherung mit Endung `.bak`.

Version 1.2 teilt sich das Profil mit Waldchronik 1.0 und 1.1. Frühere Tageswälder mit der ursprünglichen Dreierfolge lassen sich weiterhin laden. Neue Tageswälder rotieren durch vier Kapitel. Vor einer Rückkehr zu einer älteren Version das entsprechende gesicherte Profil verwenden.

Das Album ordnet die PNG-Dateien unter `Postkarten` anhand des Dateinamens zu und zeigt pro Motiv die neueste Aufnahme. Die älteren Fotos bleiben erhalten. Unter `Waldalbum` liegt je Tier eine kleine Momentaufnahme des Lebensraums für den nächsten Besuch. Sie enthält weder Karten noch den Zustand des Zufallsgenerators. Auch beim Schließen während dieses Besuchs bleibt die laufende Partie erhalten.

## ZIP mit Hinweisen erstellen

Nach dem Export erzeugt das folgende Skript unter Linux zwei geprüfte ZIP-Dateien in `builds/`. Es verwendet die Godot-Ausgabe aus dem Suchpfad sowie die zu den exportierten .NET-Laufzeiten passenden Lizenzdateien im lokalen NuGet-Cache. Deshalb auf derselben Maschine wie beim Export ausführen. Für einen einzelnen Export genügt der entsprechende Plattformname.

```sh
python3 tools/pack_desktop.py linux windows
```

Die Dateien enthalten eine kurze Spielanleitung und die mitgelieferten Lizenztexte. Vorhandene ZIP-Dateien bleiben erhalten. Mit `--output` kannst du einen neuen Zielordner und mit `--builds` einen anderen Eingabeordner wählen. Die Unterordner heißen weiterhin `linux` und `windows`.
