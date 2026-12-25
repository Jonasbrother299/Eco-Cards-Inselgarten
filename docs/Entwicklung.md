# Einrichtung und Export

## Die unabhängige Kopie öffnen

Das vollständige Git-Bundle enthält die Historie des Ausgangsprojekts, der Waldchronik 1.0 und der Version 1.1. Du kannst es ohne Verbindung zu GitHub klonen. Führe diesen Befehl im Ordner der heruntergeladenen Datei aus.

```sh
git clone --branch feature/waldchronik EcoCards-Waldchronik-1.1.bundle Eco-Cards-Waldchronik
cd Eco-Cards-Waldchronik
```

Der ursprüngliche Stand ist über den Commit `93984da` und im vollständigen Bundle über `origin/archiv/eco-cards-93984da` erreichbar. Die Fassung 1.0 liegt auf `origin/archiv/waldchronik-1.0` bei `2890122`. Der Remote `origin` dieses Klons zeigt zunächst auf die lokale Bundle-Datei. Ein späteres Veröffentlichen in einem eigenen Repository erfordert eine eigene Zieladresse.

### Kleines Update für eine vorhandene Kopie

Das Update-Bundle setzt die Historie bis einschließlich `93984da` voraus. Wenn das Ausgangsprojekt und die Datei nebeneinander liegen, kannst du in einem eigenen Ordner weiterarbeiten. Das folgende Beispiel lässt den ursprünglichen Arbeitsordner unverändert.

```sh
git clone --no-hardlinks Game_Design_Prototyp_2026 Eco-Cards-Waldchronik
cd Eco-Cards-Waldchronik
git bundle verify ../EcoCards-Waldchronik-1.1-Update.bundle
git fetch ../EcoCards-Waldchronik-1.1-Update.bundle refs/heads/feature/waldchronik
git switch -c feature/waldchronik FETCH_HEAD
```

Für eine bestehende, unveränderte Waldchronik 1.0 genügen diese Befehle im Projektordner. Die alte Fassung bleibt auf dem Archivzweig erhalten.

```sh
git switch feature/waldchronik
git bundle verify ../EcoCards-Waldchronik-1.1-Update.bundle
git branch archiv/waldchronik-1.0 2890122
git fetch ../EcoCards-Waldchronik-1.1-Update.bundle refs/heads/feature/waldchronik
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

Unter Linux führt der folgende Befehl zusätzlich eine Partie durch die Benutzeroberfläche aus. Die Tests legen eigene temporäre Godot-Profile an. Die GDScript-Dateien für die Oberflächen- und Grafiktests verweigern den Start in einem normalen Benutzerprofil.

```sh
python3 tests/check.py
```

Für die Grafikmessung ist ein Desktop mit Vulkan-Unterstützung nötig. Das Spiel öffnet ein 1280 × 720 großes Fenster. Das Fenster während der Messung unverändert lassen. Für reproduzierbare Bedingungen immer nur einen Lauf gleichzeitig starten.

```sh
python3 tests/benchmark.py
python3 tests/benchmark.py --detail economy
python3 tests/benchmark.py --detail full
python3 tests/benchmark.py --scene fox
python3 tests/benchmark.py --scene portrait --frame fuchs.png
```

Mit `--source /pfad/zur/anderen/kopie` lässt sich ein zweiter, bereits kompilierter und importierter Projektstand prüfen. `--frame vergleich.png` speichert ein Vergleichsbild nach der Messung. Die Ausgabe enthält Median, 90. Perzentil, alle Messwerte, Kameratransformation und Renderstatistiken als JSON. Engine-Fehler führen auch dann zu einem Fehlercode, wenn die Messwerte bereits vorliegen.

Ohne `--scene` öffnet der Test die klassische Insel. Die Varianten `fox` und `portrait` laden denselben [Moosgrund-Spielstand](../tests/moosgrund.json). Die erste misst die Insel mit dem Fuchs am Ufer. Die zweite öffnet zusätzlich die jeweilige Tierkamera. Vor einer Messreihe alle anderen 3D-Anwendungen und laufenden Builds beenden.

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
| Speichern | [ForestSave](../scripts/chronicle/ForestSave.cs), [Wiederherstellung](../scripts/game/TurnManager.Chronicle.cs) |

Änderungen an Wachstumsdauer, Licht, Pilzbonus und Verbrauch können die Rätsel beeinflussen. Die Tests prüfen alle erreichbaren Endstellungen der neun Aufgaben. Bei geänderten Regeln auch die Hinweise und Texte im Buch kontrollieren.

## Figuren und Pflanzen bearbeiten

Die fertigen Godot-Ressourcen sind im Repository enthalten. Nach Änderungen an den Formen unter [tests/art](../tests/art) lassen sie sich neu erzeugen. Das Kommando überschreibt die zugehörigen `.res`-Dateien im Projekt.

```sh
dotnet build GameDesign-Prototyp.sln
godot --headless tests/art/BakeWildlife.tscn
```

Für die Insel und für die Nahaufnahme gibt es je eine eigene Detailstufe mit demselben Skelett. Die Bewegung entsteht beim Abspielen aus der Position auf dem Weg, der verstrichenen Zeit und der Reaktion des Tieres. Die Zeit lässt sich deshalb auch zurückdrehen. Die Bohlenhöhen aus dem Brückengenerator bestimmen die Höhe der Pfoten. Die Lichtung am Bau verwendet den [Grasshader der Insel](../shaders/anime-grass.gdshader). Knospen, Lilien, Moos und Pilze besitzen vereinfachte Geometrie für größere Entfernungen.

Auf Mesa llvmpipe korrigiert [PortraitPixels](../scripts/visitors/PortraitPixels.cs) einzelne ungültige Farbwerte vor Tiefenunschärfe und Leuchteffekt. Die Korrektur ist auf die Tierkamera dieses Software-Renderers beschränkt.

## Profile und Bilder

Der Ordner `user://` gehört zur Waldchronik. Die ursprüngliche Fassung verwendet `GameDesign-Prototyp`.

- Windows verwendet `%APPDATA%\Godot\app_userdata\Eco Cards - Waldchronik\`.
- Linux verwendet üblicherweise `~/.local/share/godot/app_userdata/Eco Cards - Waldchronik/`. Ist `XDG_DATA_HOME` gesetzt, ersetzt es `~/.local/share`.

Die laufende Partie liegt in `waldpartie.json`, die letzte gültige Fassung in `waldpartie.json.bak`. Sie enthalten auch die Reihenfolge der heutigen Pflanzungen, den Zufallszustand, die Tauschfrist und den Tagesverlauf. Bestzeiten und goldene Eicheln liegen in `waldchronik.cfg` und `waldraetsel.cfg`. Für ein eigenes Backup bei geschlossenem Spiel den gesamten Profilordner kopieren. Der Fotomodus zeigt mit **Ordner öffnen** direkt den Unterordner `Postkarten`.

Version 1.1 teilt sich das Profil mit Waldchronik 1.0 und kann deren Tageswälder mit der bisherigen Dreierfolge laden. Neue Tageswälder rotieren durch vier Kapitel. Vor einer Rückkehr zu Version 1.0 das gesicherte Profil verwenden, da die Schilfbucht dort fehlt.

Das Album ordnet die PNG-Dateien unter `Postkarten` anhand des Dateinamens zu und zeigt pro Motiv die neueste Aufnahme. Die älteren Fotos bleiben erhalten. Unter `Waldalbum` liegt je Tier eine kleine Momentaufnahme des Lebensraums für den nächsten Besuch. Sie enthält weder Karten noch den Zustand des Zufallsgenerators. Auch beim Schließen während dieses Besuchs bleibt die laufende Partie erhalten.

## ZIP mit Hinweisen erstellen

Nach dem Export erzeugt das folgende Skript unter Linux zwei geprüfte ZIP-Dateien in `builds/`. Es verwendet die Godot-Ausgabe aus dem Suchpfad sowie die zu den exportierten .NET-Laufzeiten passenden Lizenzdateien im lokalen NuGet-Cache. Deshalb auf derselben Maschine wie beim Export ausführen. Für einen einzelnen Export genügt der entsprechende Plattformname.

```sh
python3 tools/pack_desktop.py linux windows
```

Die Dateien enthalten eine kurze Spielanleitung und die mitgelieferten Lizenztexte. Vorhandene ZIP-Dateien bleiben erhalten. Mit `--output` kannst du einen neuen Zielordner und mit `--builds` einen anderen Eingabeordner wählen. Die Unterordner heißen weiterhin `linux` und `windows`.
