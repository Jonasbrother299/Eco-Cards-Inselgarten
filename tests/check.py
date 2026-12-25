"""Run rule and interface checks on Linux in a fresh Godot profile."""
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def run(*arguments):
    with tempfile.TemporaryDirectory(prefix="eco-test-") as home:
        result = subprocess.run(
            [os.environ.get("GODOT", "godot"), "--headless", *arguments],
            cwd=ROOT, timeout=100, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            env=dict(os.environ, XDG_DATA_HOME=home, ECO_TEST_HOME=home),
        )
        lines = result.stdout.splitlines()
        errors = [line for line in lines if "ERROR:" in line or "Exception:" in line or "instances leaked at exit" in line]
        if result.returncode or errors or not any(line.startswith("PASS ") for line in lines):
            print("\n".join(errors + lines[-35:]))
            raise SystemExit(result.returncode or 1)
        for line in lines:
            if line.startswith(("TEST ", "PASS ")):
                print(line)


if __name__ == "__main__":
    run("tests/WoodlandTests.tscn")
    run("--script", "res://tests/Playthrough.gd")
    run("--script", "res://tests/MillPlaythrough.gd")
    run("--script", "res://tests/GardenPlaythrough.gd")
    run("--script", "res://tests/WorkshopPlaythrough.gd")
