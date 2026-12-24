"""Bundle existing Godot release exports, the bundled runtimes' notices and the quick guide."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]
PLATFORMS = {
    "windows": ("EcoCards.exe", "windows", "win-x64"),
    "linux": ("EcoCards.x86_64", "linuxbsd", "linux-x64"),
}
NOTICES = {
    "Eco-Cards-Apache-2.0.txt": "LICENSE",
    "Quellen.md": "docs/Quellen.md",
    "Lora.txt": "assets/ui/fonts/lora/OFL.txt",
    "Fisch.txt": "assets/models/Fisch/Fisch2/license.txt",
    "Quaternius.txt": "assets/models/stylized_nature/License_Standard.txt",
}


def runtime_notices(data, rid):
    config = json.loads((data / "GameDesign-Prototyp.runtimeconfig.json").read_text(encoding="utf-8"))
    frameworks = config["runtimeOptions"]["includedFrameworks"]
    version = next(item["version"] for item in frameworks if item["name"] == "Microsoft.NETCore.App")
    packages = subprocess.check_output(
        ["dotnet", "nuget", "locals", "global-packages", "--list", "--force-english-output"], text=True
    ).strip().split("global-packages: ")[-1]
    package = Path(packages) / ("microsoft.netcore.app.runtime." + rid) / version
    return {"DotNet.txt": package / "LICENSE.TXT", "DotNet-Drittanbieter.txt": package / "THIRD-PARTY-NOTICES.TXT"}


def package(platform, builds, output, credits):
    executable, system, rid = PLATFORMS[platform]
    folder = builds / platform
    data = folder / f"data_GameDesign-Prototyp_{system}_x86_64"
    for path in (folder / executable, folder / "EcoCards.pck", data / "GameDesign-Prototyp.dll",
                 data / "GodotSharp.dll", data / ("coreclr.dll" if platform == "windows" else "libcoreclr.so")):
        if not path.is_file() or not path.stat().st_size:
            raise SystemExit(f"Unvollständiger Export. Datei fehlt oder ist leer – {path}")
    if platform == "linux" and not (folder / executable).stat().st_mode & 0o111:
        raise SystemExit(f"Ausführungsrecht fehlt – {folder / executable}")
    files = {executable: folder / executable, "EcoCards.pck": folder / "EcoCards.pck",
             "Liesmich.txt": ROOT / "docs/Liesmich.txt", "Lizenzen/Godot.txt": credits}
    for path in sorted(data.rglob("*")):
        if path.is_file():
            files[path.relative_to(folder).as_posix()] = path
    for name, path in {**NOTICES, **runtime_notices(data, rid)}.items():
        files[f"Lizenzen/{name}"] = ROOT / path

    destination = output / f"EcoCards-Waldchronik-{platform.capitalize()}.zip"
    if destination.exists():
        raise SystemExit(f"Bereits vorhanden – {destination}")
    with tempfile.TemporaryDirectory(dir=output) as temp:
        archive = Path(temp) / destination.name
        with ZipFile(archive, "x", ZIP_DEFLATED, compresslevel=6) as result:
            for name, path in files.items():
                result.write(path, name)
        with ZipFile(archive) as result:
            if result.testzip() is not None or set(result.namelist()) != files.keys():
                raise SystemExit(f"Fehler beim Packen von {destination.name}")
        archive.rename(destination)
    print(destination, flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("platforms", nargs="+", choices=PLATFORMS)
    parser.add_argument("--builds", type=Path, default=ROOT / "builds")
    parser.add_argument("--output", type=Path, default=ROOT / "builds")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        credits = Path(temp) / "Godot.txt"
        subprocess.run(
            [os.environ.get("GODOT", "godot"), "--headless", "--script",
             str(ROOT / "tools/GodotCredits.gd"), "--", str(credits)],
            cwd=ROOT, check=True, timeout=90, env=dict(os.environ, XDG_DATA_HOME=temp),
        )
        if not credits.is_file() or credits.stat().st_size < 1000:
            raise SystemExit("Godot-Lizenzhinweise fehlen.")
        for platform in args.platforms:
            package(platform, args.builds, args.output, credits)


if __name__ == "__main__":
    main()
