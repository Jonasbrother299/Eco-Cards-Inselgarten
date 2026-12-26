"""Measure islands, portraits, Mühlenjahr and gardens on Linux. Use a built and imported Godot .NET project."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=ROOT, help="Checkout to run, e.g. the original revision")
    parser.add_argument("--detail", choices=["default", "economy", "balanced", "full"], default="default")
    scenes = ("classic", "fox", "portrait", "mill", "calendar",
              "garden", "plan", "lanterns", "arches", "walk", "workshop",
              "flowers", "grove", "lake", "gardenfull", "planfull", "edgings", "market", "village", "plaza")
    parser.add_argument("--scene", choices=scenes, default="classic",
                        help="Use a fixed saved position or a dense garden of 60 pieces")
    parser.add_argument("--frame", type=Path, help="Optional PNG to inspect the camera after measurement")
    args = parser.parse_args()
    if args.frame and args.frame.exists():
        parser.error("Choose a new file name for --frame.")
    with tempfile.TemporaryDirectory(prefix="eco-bench-") as home:
        result = subprocess.run(
            [os.environ.get("GODOT", "godot"), "--windowed", "--resolution", "1280x720",
             "--disable-vsync", "--verbose", "--audio-driver", "Dummy", "--script", str(ROOT / "tests" / "Benchmark.gd")],
            cwd=args.source, timeout=600, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            env=dict(os.environ, XDG_DATA_HOME=home, ECO_TEST_HOME=home, ECO_DETAIL=args.detail,
                     ECO_SCENE=args.scene, ECO_FIXTURE=str(ROOT / "tests" / "moosgrund.json"),
                     ECO_MILL=str(ROOT / "tests" / "muehlenjahr.json"),
                     ECO_FRAME=str(args.frame.resolve()) if args.frame else ""),
        )
    lines = result.stdout.splitlines()
    errors = [line for line in lines if "ERROR:" in line or "Exception:" in line or
              line.startswith(("Leaked instance:", "Resource still in use:", "WARNING: ObjectDB instances leaked"))]
    rows = [line.removeprefix("BENCH ") for line in lines if line.startswith("BENCH ")]
    if len(rows) != 1:
        print("\n".join(errors + lines[-28:]), file=sys.stderr)
        raise SystemExit(result.returncode or 1)
    data = json.loads(rows[0])
    if data["size"] != "(1280, 720)" or data["scale"] != 1.0 or not data["primitives"]:
        raise SystemExit(f"Unexpected viewport or renderer: {data}")
    # Preserve the measured frame times when a comparison build leaks a
    # resource during shutdown. Always report a failing exit status as well.
    if errors:
        data["engine_errors"] = errors
    print(json.dumps(data, ensure_ascii=False))
    if result.returncode or errors:
        print("\n".join(errors + lines[-10:]), file=sys.stderr)
        raise SystemExit(result.returncode or 1)


if __name__ == "__main__":
    main()
