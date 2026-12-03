# AGENTS.md — `Harnesses/`

Measurement harnesses: programs that produce a **number about this package's behaviour**, run by
hand when a claim needs evidence. Nothing here is a test, nothing here runs in CI, and nothing here
is packed.

| Path | What it measures |
|---|---|
| `StampSpread/` | How far apart `BuildTimestamp` lands across one build of a consumer solution, by project count, graph shape, source weight and build mode. Backs the tables in [`docs/MultiProjectBuildTimestamps.md`](../docs/MultiProjectBuildTimestamps.md) |

## Why this exists rather than a test

⛔ **A harness answers "how much", a test answers "is it still true".** `docs/MultiProjectBuildTimestamps.md`
is **packed into the package**, so its numbers are consumer-facing — and three of its editions each
generalised from a measurement whose configuration they never stated, one of them in the very commit
that diagnosed the same fault elsewhere. The harness exists so the next number is taken rather than
reasoned, and so the configuration it was taken under is recorded in code instead of remembered.

⚠ **These are not tests and must not become required checks.** They take minutes, they measure wall
time, and their numbers move with the machine — a CI gate over any of that would be flaky by
construction. `IncrementalBuildTests` is the opposite case and belongs where it is: it counts
MSBuild's own `CoreCompile` decisions, which are deterministic.

## Rules

| Rule | Why | Guarded by |
|---|---|---|
| ⛔ **A harness never generates a fixture inside this repository** | The root project sits at the repository root and compiles `**/*.cs`, so a generated fixture's sources would compile into the netstandard2.0 analyzer, and its nested `obj\` directories would add generated assembly-attribute files on top — `CS0579`. A fixture belongs under the platform's temp directory | `resolve_outdir` in `StampSpread/gen.py`, which refuses a path inside the repository and names why; `Harnesses\**` in the root csproj's `DefaultItemExcludes` as the second line of defence |
| ⛔ **Adding a `.cs` file here requires `Harnesses\**` to already be in `DefaultItemExcludes`** | It is, today, for the reason above. Removing it would make this directory's C# compile into the analyzer | The `DefaultItemExcludes` row in the root [`AGENTS.md`](../AGENTS.md) invariant table |
| **Python, run with `py`** | `py` works however a Windows machine is set up, where `python` and `python3` are App Execution Aliases whose behaviour depends on who owns them. Python also keeps the harness to one language rather than a shell script per platform | Nothing automated |
| ⛔ **Every number names its project count, graph shape, source weight and build mode** | This is the discipline the document was missing. A number without its configuration is how the same passage was rewritten wrong three times | `StampSpread/run.py` holds the count as a module constant and the axes as the cell table; `measure.py` prints the mode on every cell |
| ⛔ **No forced delay stands in for slow work** | `plans/00001` tried a 4-second `Exec` delay and it could not separate the projects, because a delay postpones a project's *build* while the stamp is taken at its *evaluation*. A measurement built on one would be measuring nothing | The comment at `slow_source` in `StampSpread/gen.py` |
| **A run reports every build, including the first** | A 30 s first-build outlier in one cell on 2026-12-03 had no established cause. Dropping first builds as warm-up would have hidden it; quoting the cell short and saying so is the honest handling | The docstring in `StampSpread/run.py`; the caveat in the document and in `PROGRESS.md` |
| **Progress is printed and flushed, and output goes to a file** | A command silent until it finishes cannot be told from a hang. ⛔ `\| tail` consumes the whole stream before emitting a byte and destroys exactly that progress | `flush=True` throughout; the usage lines in both scripts |
| **A fixture consumes a released package version, never this working tree** | A fixture built against the tree would exercise MSBuild logic no consumer has | `PACKAGE_VERSION` in `StampSpread/gen.py` |

## Commands

```bash
py -u Harnesses/StampSpread/run.py --list
py -u Harnesses/StampSpread/run.py > spread.txt
py -u Harnesses/StampSpread/run.py --cells chain-slow-par,star-slow-m1 --builds 3 > spread.txt
```

- `PACKAGE_VERSION` in `StampSpread/gen.py` pins the version a fixture consumes. Raise it when a
  release changes anything about how `BuildTimestamp` is captured or derived.
- ⚠ **Calibrate `--classes` on new hardware before trusting a slow cell.** The whole design needs
  *slow* to be genuinely slower than *trivial*; 400 types measured ~3 s per project on a 2026-era
  16-core desktop, and a faster machine would shrink the contrast the measurement depends on.

## Checklists

**Adding a harness:** its own subdirectory, a row in the table above, and its configuration axes as
explicit parameters rather than constants buried in the code. Record what it measured in
`PROGRESS.md` with every axis named; if the finding reaches a packed document, it is consumer-facing
and the release checklist in the root [`AGENTS.md`](../AGENTS.md) applies.
