"""Measure how far apart BuildTimestamp lands across one build of a generated fixture.

⭐ WHAT IS READ, and why nothing else would do: each project's
`obj/Release/net10.0/<project>.GeneratedMSBuildEditorConfig.editorconfig` carries
`build_property.BuildTimestamp`, the exact `yyyyMMddHHmmss` value MSBuild handed that project's
compiler. It is the only surface carrying SECONDS - `AutoVersion` stops at `HHmm` and the assembly
version with it - so a spread of a few seconds is invisible everywhere else, and the minute
crossings that matter can be seen but not explained.

⛔ EVERY BUILD IS FORCED COLD. `obj/Release` and `bin/Release` are deleted first, for two
independent reasons: an incremental build skips `CoreCompile`, which deletes the entire treatment
when the point is compile duration; and a skipped build can leave the previous run's editorconfig
in place, which would be read as this build's stamp and quietly fabricate agreement.
`project.assets.json` lives in `obj/` ABOVE `Release/`, so the restore survives the deletion.

Progress is printed per build and flushed, because a run of this length is otherwise
indistinguishable from a hang. ⛔ Send the output to a file rather than through `| tail`, which
consumes the whole stream before emitting a byte and destroys exactly that progress.

Usage:
    py -u measure.py <fixture-root> <label> <builds> [--single]
"""
import datetime
import pathlib
import shutil
import subprocess
import sys

# Bounded so a wedged build ends on its own terms and says it hit the bound, rather than being
# killed with nothing to show for the time.
BUILD_TIMEOUT_SECONDS = 900


def read_stamps(root: pathlib.Path) -> dict:
    """Every project's BuildTimestamp, keyed by project name."""
    stamps = {}
    for config in root.glob("*/obj/Release/net10.0/*.GeneratedMSBuildEditorConfig.editorconfig"):
        project = config.parts[-5]
        for line in config.read_text(encoding="utf-8").splitlines():
            if line.startswith("build_property.BuildTimestamp"):
                value = line.split("=", 1)[1].strip()
                if value:
                    stamps[project] = value
                break
    return stamps


def clean(root: pathlib.Path) -> None:
    for sub in ("obj/Release", "bin/Release"):
        for path in root.glob(f"*/{sub}"):
            shutil.rmtree(path, ignore_errors=True)


def run_cell(root: pathlib.Path, label: str, builds: int, single: bool) -> list:
    """Build `builds` times and return one row per build: (wall, distinct, spread, minutes).

    Returns an empty list on failure, having already said what went wrong.
    """
    command = ["dotnet", "build", "Fixture.slnx", "-c", "Release", "--no-restore"]
    if single:
        command += ["-m:1"]

    expected = len(list(root.glob("*/*.csproj")))
    mode = "-m:1" if single else "default parallelism"
    print(f"### {label}: {expected} projects, {mode}, {builds} builds", flush=True)

    rows = []
    for attempt in range(1, builds + 1):
        clean(root)
        started = datetime.datetime.now()
        try:
            result = subprocess.run(
                command, cwd=root, capture_output=True, text=True,
                timeout=BUILD_TIMEOUT_SECONDS,
            )
        except subprocess.TimeoutExpired:
            print(f"  build {attempt}: TIMED OUT after {BUILD_TIMEOUT_SECONDS}s", flush=True)
            return []
        elapsed = (datetime.datetime.now() - started).total_seconds()

        if result.returncode != 0:
            print(f"  build {attempt}: FAILED rc={result.returncode}", flush=True)
            print(result.stdout[-3000:], flush=True)
            return []

        stamps = read_stamps(root)

        # ⛔ A missing project would make a single value look like AGREEMENT rather than a gap,
        # which is the trap the 150-project measurement of 2026-11-17 called out by name. Refuse
        # rather than report.
        if len(stamps) != expected:
            print(
                f"  build {attempt}: REFUSING - {len(stamps)} of {expected} projects reported",
                flush=True,
            )
            return []

        values = sorted(stamps.values())
        parsed = [datetime.datetime.strptime(v, "%Y%m%d%H%M%S") for v in values]
        spread = int((max(parsed) - min(parsed)).total_seconds())
        distinct = len(set(values))
        minutes = len({v[:12] for v in values})

        rows.append((elapsed, distinct, spread, minutes))
        print(
            f"  build {attempt}: {elapsed:5.1f}s wall | {distinct:3d} distinct stamps "
            f"| spread {spread:4d}s | {minutes} distinct HHmm"
            + ("  <-- CROSSED A MINUTE" if minutes > 1 else ""),
            flush=True,
        )

    return rows


def summarise(label: str, rows: list) -> str:
    walls = [r[0] for r in rows]
    distincts = [r[1] for r in rows]
    spreads = [r[2] for r in rows]
    crossings = sum(1 for r in rows if r[3] > 1)
    return (
        f"{label}: wall {min(walls):.0f}-{max(walls):.0f}s "
        f"| distinct {min(distincts)}-{max(distincts)} "
        f"| spread {min(spreads)}-{max(spreads)}s (mean {sum(spreads)/len(spreads):.1f}) "
        f"| crossed a minute in {crossings} of {len(rows)}"
    )


def main() -> int:
    if len(sys.argv) < 4:
        sys.exit(__doc__)

    rows = run_cell(
        pathlib.Path(sys.argv[1]), sys.argv[2], int(sys.argv[3]), "--single" in sys.argv
    )
    if not rows:
        return 1

    print(f"  SUMMARY {summarise(sys.argv[2], rows)}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
