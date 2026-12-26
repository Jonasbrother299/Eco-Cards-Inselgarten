"""Run rule and interface checks on Linux in a fresh Godot profile."""
import argparse
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def run(*arguments, graphics=False, resolution="1280x720"):
    options = ["--windowed", "--resolution", resolution, "--audio-driver", "Dummy"] if graphics else ["--headless"]
    with tempfile.TemporaryDirectory(prefix="eco-test-") as home:
        result = subprocess.run(
            [os.environ.get("GODOT", "godot"), *options, *arguments],
            cwd=ROOT, timeout=600 if graphics else 100, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            env=dict(os.environ, XDG_DATA_HOME=home, ECO_TEST_HOME=home),
        )
        lines = result.stdout.splitlines()
        errors = [line for line in lines if "ERROR:" in line or "Exception:" in line or "leaked" in line]
        if result.returncode or errors or not any(line.startswith("PASS ") for line in lines):
            print("\n".join(errors + lines[-35:]))
            raise SystemExit(result.returncode or 1)
        for line in lines:
            if line.startswith(("TEST ", "PASS ")):
                print(line)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--photos", action="store_true", help="Also test photo capture, visits and shutdown on a Vulkan desktop")
    parser.add_argument("--layouts", action="store_true", help="Check game controls at four real window sizes")
    parser.add_argument("--cycles", action="store_true", help="Repeat eight live visits to test graphics cleanup")
    args = parser.parse_args()
    run("tests/WoodlandTests.tscn")
    run("--script", "res://tests/Playthrough.gd")
    run("--script", "res://tests/MillPlaythrough.gd")
    for scene in ("GardenAssets", "GardenMeadow", "GardenCurrents", "GardenCollection", "GardenAlbum", "GardenMove", "GardenPlaythrough", "GardenBatches", "GardenAtelier", "GardenWater", "GardenWeather", "GardenPaint", "GardenEdges", "GardenBoxes", "GardenHarbour", "GardenClearance", "GardenBridges", "GardenVoyage", "GardenCrowded", "GardenShade", "GardenCatalogue", "GardenCountry", "GardenMix", "GardenSeeds", "GardenVillage", "GardenCourt", "GardenGroups", "GardenRoutes", "GardenSteps", "GardenFlight"):
        run("--script", f"res://tests/{scene}.gd")
    run("--script", "res://tests/WorkshopPlaythrough.gd")
    run("--script", "res://tests/WorkshopMasters.gd")
    if args.photos:
        run("--script", "res://tests/Postcards.gd", graphics=True)
        run("--script", "res://tests/WorkshopExit.gd", graphics=True)
    if args.cycles:
        run("--fixed-fps", "2", "--script", "res://tests/AudioExit.gd", graphics=True, resolution="320x180")
        run("--script", "res://tests/SceneCycles.gd", graphics=True, resolution="800x450")
    if args.layouts:
        run("--script", "res://tests/Layouts.gd", graphics=True)
        for scene in ("GardenBloom", "GardenGrass", "GardenTouch", "GardenMeadow", "GardenCurrents", "GardenBatches", "GardenWater", "GardenWeather", "GardenPaint", "GardenEdges", "GardenBoxes", "GardenHarbour", "GardenClearance", "GardenBridges", "GardenVoyage", "GardenCrowded", "GardenShade", "GardenCatalogue", "GardenCountry", "GardenMix", "GardenSeeds", "GardenVillage", "GardenCourt", "GardenGroups", "GardenRoutes", "GardenSteps", "GardenFlight"):
            run("--script", f"res://tests/{scene}.gd", graphics=True, resolution="960x540")
