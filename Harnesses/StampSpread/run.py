"""Run the whole stamp-spread matrix, or a named subset of it, and print one summary per cell.

⭐ THE DESIGN, which is the part worth preserving: project count is held CONSTANT across every
cell, so no difference between them can be explained by count. Count is the variable
`docs/MultiProjectBuildTimestamps.md` generalised past three times - it is already known to drive
the spread, and varying it again would only re-measure that.

The two cells that carry the result are `chain-slow-par` and `star-slow-m1`. They take nearly the
same WALL TIME while their spreads differ about thirtyfold, which is what establishes that the
cause is neither build duration nor dependency depth, but whether evaluation is serialised behind
building. The chain cell exists specifically to attack the star's result: a star of depth 2 lets a
parallel build evaluate everything up front, so a conclusion drawn from the star alone would be
unattributable.

⚠ REPORT EVERY BUILD, INCLUDING THE FIRST. The 2026-12-03 run found a 30 s first-build outlier in
`star-trivial-m1` against 4-6 s for the other four, cause never established. Dropping first builds
as "warm-up" would have hidden it; quoting that cell short and SAYING SO is the honest handling.

Usage:
    py -u run.py [--builds 5] [--classes 400] [--cells star-slow-par,chain-slow-par]
    py -u run.py --list

Send the output to a file. ⛔ Not through `| tail`, which buffers the whole stream and destroys the
per-build progress these scripts print precisely so a long run can be told from a wedged one.
"""
import pathlib
import subprocess
import sys

import measure

HERE = pathlib.Path(__file__).resolve().parent

LEAVES = 12  # 13 projects per cell, every cell. See the docstring: this is the controlled variable.

# label, source weight, chain?, -m:1?
CELLS = [
    ("star-trivial-par", "trivial", False, False),
    ("star-slow-par", "slow", False, False),
    ("chain-trivial-par", "trivial", True, False),
    ("chain-slow-par", "slow", True, False),
    ("star-trivial-m1", "trivial", False, True),
    ("star-slow-m1", "slow", False, True),
]


def generate(label: str, weight: str, chain: bool, classes: int) -> pathlib.Path:
    command = [sys.executable, str(HERE / "gen.py"), label, weight, str(LEAVES), str(classes)]
    if chain:
        command.append("--chain")
    result = subprocess.run(command, capture_output=True, text=True)
    if result.returncode != 0:
        sys.exit(f"gen.py failed for {label}:\n{result.stdout}\n{result.stderr}")

    # gen.py prints the path it chose on its second line; it owns the placement decision (and the
    # refusal that keeps a fixture out of the repository), so it is read back rather than recomputed.
    for line in result.stdout.splitlines():
        if line.strip().startswith("at "):
            return pathlib.Path(line.strip()[3:])
    sys.exit(f"gen.py did not report a path for {label}:\n{result.stdout}")


def main() -> int:
    argv = sys.argv[1:]
    if "--list" in argv:
        for label, weight, chain, single in CELLS:
            shape = "chain" if chain else "star"
            mode = "-m:1" if single else "default"
            print(f"{label:20s} {shape:6s} {weight:8s} {mode}")
        return 0

    def option(name: str, default: int) -> int:
        return int(argv[argv.index(name) + 1]) if name in argv else default

    builds = option("--builds", 5)
    classes = option("--classes", 400)
    wanted = argv[argv.index("--cells") + 1].split(",") if "--cells" in argv else None

    cells = [c for c in CELLS if wanted is None or c[0] in wanted]
    if not cells:
        sys.exit(f"refusing: no cell matched {wanted}. Try --list.")

    print(
        f"stamp spread: {len(cells)} cells, {LEAVES + 1} projects each, {builds} builds per cell, "
        f"{classes} generic types per slow project",
        flush=True,
    )

    summaries = []
    for label, weight, chain, single in cells:
        root = generate(label, weight, chain, classes)
        restore = subprocess.run(
            ["dotnet", "restore", "Fixture.slnx"], cwd=root, capture_output=True, text=True
        )
        if restore.returncode != 0:
            sys.exit(f"restore failed for {label}:\n{restore.stdout}\n{restore.stderr}")

        rows = measure.run_cell(root, label, builds, single)
        if not rows:
            print(f"  {label}: NO RESULT - see above", flush=True)
            continue
        summaries.append(measure.summarise(label, rows))

    print("\n=== summary ===", flush=True)
    for line in summaries:
        print(line, flush=True)

    if len(summaries) != len(cells):
        print(f"\n{len(cells) - len(summaries)} of {len(cells)} cells produced no result", flush=True)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
