# Quellen und Mitwirkende

## Spiel

**Eco Cards – Waldchronik** ist eine Weiterentwicklung von [Game_Design_Prototyp_2026](https://github.com/Jonasbrother299/Game_Design_Prototyp_2026/tree/93984da2b33534d0314f748195705b60aacf60ff). Die ursprüngliche Lizenz [Apache 2.0](../LICENSE) und die Git-Historie sind erhalten. In der Waldchronik wurden unter anderem Spielablauf, Oberfläche, Speicherung, Inseldarstellung, Tutorial und Export geändert. Die Beiträge lassen sich mit `git log 93984da..HEAD` nachvollziehen.

Das Waldmotiv, die vier Kapitelbilder und die botanischen Zeichen wurden für die Waldchronik mit Bildgenerierung von OpenAI erstellt. Die Dateien heißen `Waldchronik.png`, `Waldtiere.png`, `Schilfbucht.png` und `Waldzeichen.png`. Auch die Illustrationen für das Mühlenjahr, den Inselgarten und die Werkbank entstanden mit Bildgenerierung von OpenAI. Die Dateien heißen `Muehlenjahr.png`, `Inselgarten.png` und `Werkbank.png`. Die Abbildungen in der Anleitung zeigen das laufende Spiel.

Die 3D-Modelle der Tiere, ihr Wurzelbau, die neuen Spinnenlilien, Moospolster und Pilze entstehen aus den Geometriedaten in [tests/art](../tests/art). Gelenke, Bewegungen und Kamerafahrten sind in [scripts/visitors](../scripts/visitors) umgesetzt. Der Steg baut auf dem Brückengenerator und der Uferbewuchs auf dem Grasshader des Ausgangsprojekts auf. Die Fachwerkmühle, das Rad und die Garteneinrichtung sind prozedural modelliert. Die Bauanleitungen in [tests/art](../tests/art) liefern auch die vereinfachten Varianten der Objekte. [Mill](../scripts/mill), [Garden](../scripts/garden) und [Workshop](../scripts/workshop) enthalten die zugehörigen Bewegungen, Effekte und Spielregeln.

Kartenbilder, weitere Pflanzenmodelle, Geländeteile und Tonaufnahmen stammen aus dem Ausgangsprojekt.

## Modelle und Schriften

- **Stylized Nature MegaKit** von Quaternius, Standard Edition, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Beiliegender Hinweis](../assets/models/stylized_nature/License_Standard.txt).
- **Lora** von Cyreal, Olga Karpushina und Alexei Vanyashin, [SIL Open Font License 1.1](../assets/ui/fonts/lora/OFL.txt).
- **Fischmodell** im Verzeichnis `Fisch2`, aus dem Ausgangsprojekt übernommen und für Godot importiert. [Originalhinweis](../assets/models/Fisch/Fisch2/license.txt).

This work is based on "Fish 3d model free download: Animated" (https://sketchfab.com/3d-models/fish-3d-model-free-download-animated-ce361766594847028b2ba77c7719b4f1) by 3d model free download (https://sketchfab.com/rvsmusk) licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/)

## Audio

Die Zuordnung folgt den hinterlegten Titeln und Namen im Hauptmenü des Ausgangsprojekts.

| Titel | Name |
| --- | --- |
| Travel Nature | tunetank |
| Summer Anthem | lofi_seasons |
| Good Nature | celeronbeats |
| Wings of Freedom | wings_of_freedom |

Wald-, Wasser-, Wetter- und Pflanzgeräusche stammen ebenfalls aus dem vorhandenen Audioordner. Die Schrittgeräusche im Inselgarten, das Eintauchen der Schaufeln am Wasserrad und die Klänge der Rinnen und Zahnräder entstehen im Programm. Es wurden keine zusätzlichen Aufnahmen oder Musikstücke eingebunden.

## Laufzeit und Weitergabe

Die Desktop-Pakete enthalten [Godot Engine](https://godotengine.org/license/) unter der MIT-Lizenz und die [.NET-Laufzeit](https://github.com/dotnet/runtime) mit den zugehörigen Drittanbieterhinweisen. Die vollständigen mitgelieferten Lizenztexte liegen im Ordner `Lizenzen` der Pakete.

Für einige ursprüngliche Inhalte fehlen im Repository gesonderte Belege zu den Nutzungsrechten. Vor einer öffentlichen oder kommerziellen Weitergabe insbesondere die Rechte an der verwendeten Demo-Schrift Ohno Blazeface, weiteren mitgelieferten Schriften, Musik, Geräuschen, Grafiken, Modellen und dem Add-on `flexible_toon_shader` prüfen. Die Projektlizenz allein klärt die Rechte an diesen Drittinhalten nicht.
