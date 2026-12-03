# Work state

## Status

| | |
|---|---|
| Latest release | `v2026.4.1202` — **`plans/00003`: a stamp carries the zone it was built in.** The generator appends a `(UTC±hh:mm)` token to `AssemblyDescription`, `BuildVersion.TryGetFromFile` reads it back, and the new public `BuildVersion.BuildDateTimeZoneIsKnown` says whether the offset was recorded or assumed — before this, the readback returned `UTC+00:00` for every assembly while the generator was already writing the real offset into `DirectoryBuildInfo.BuildRelease`, so **the two halves of the package disagreed inside one assembly**. `TryGetFromFile`'s `[NotNull]` annotation (`e2f9b18`) ships in the same release, which is why both READMEs' examples lose their `version!`. ⭐ **Proved from outside**: a scratch consumer installing both published packages on a machine at `UTC-06:00` read `-06:00` back with the flag true, where the same exercise against `2026.4.1124` read `UTC+00:00` — see `## plans/00003`'s step 7. **Before this:** `v2026.4.1124` — **`plans/00002`: a second package id, `Bennewitz.Ninja.AutoVersioning.Abstractions`**, which makes `BuildVersion.TryGetFromFile` callable by a consumer for the first time. **Both ids published from the one tag, and verified against nuget.org rather than from the green run** — see `## plans/00002`'s step 7 for the timings and for what a real install proved. ⭐ The `403` that nothing could rule out in advance did not happen: the wildcard policy admitted a brand-new id. Nothing the generator computes or stamps changed; its packed `README.md` and `docs/MultiProjectBuildTimestamps.md` did. ⛔ **Do not read a green workflow as a release** — `v2026.4.1116` logged `Created` and `Your package was pushed` and still read `404` 17 minutes later, and a failed validation is indistinguishable from a slow one to anyone but the owner. Before this: `v2026.4.1116` was `plans/00001` (the Debug day-hold and `BNAV05`, **a breaking change**), listed 2026-11-17; `v2026.4.1031` the sync to Bennewitz.Ninja.Templates `2026.4.1031`; `v2026.3.928` the `BNAV` rename |
| `main` | **Ahead of `v2026.4.1202` (at `ab7f1f1`), with a release deliberately held.** The stamp-spread measurement of 2026-12-03 landed in `docs/MultiProjectBuildTimestamps.md`, which is **packed**, so it reaches consumers at the next release and not before — the maintainer's decision, recorded below: the published document already carries the right guidance, so nothing is at risk waiting. `Harnesses/` is new, holds the measurement harness, and is **not run by CI**. ⛔ **Two silent consumer-facing holes were closed the same day**, one of them not the one being looked for: `FixtureConsumer` never read the consumer build's exit code, so tests passed against a build that failed to compile — and `Contract/ShippedMSBuildFilesTests` now pairs the two shipped MSBuild files against the generator in under a second. **133 tests, from 129.** Nothing the package ships changed, so no release follows. Otherwise: [`plans/00003`](plans/00003-a-stamp-carries-its-own-zone.md) is approved, frozen (`fc78ace`, the plan alone) and **done to its last step**, the release verified on the feed and by an install rather than from the green run. **`v2026.4.1124` is at `c05e00b`**, which that tag points at. Everything from `d5549c6` to `c05e00b` is `plans/00002` plus the stamp-spread corrections to `docs/MultiProjectBuildTimestamps.md`, settled in `e3f75e2` after being wrong three times. **History below, kept because it records what was synced from Bennewitz.Ninja.Templates and verified at the time.** `v2026.4.1116` itself is `plans/00001`. **Before that release** came the syncs to Bennewitz.Ninja.Templates `2026.4.1103`, `2026.4.1111`, `2026.4.1113` and `2026.4.1114`, and the catch-up with the bbpkg template of 2026-11-11 (JanusMael/Bennewitz.Ninja.AutoVersioning#10). **The sync to `2026.4.1114`** (2026-11-16, on the maintainer's word, from the Templates session): `Bennewitz.Ninja.CodeQuality` is raised from `2026.4.1111` to `2026.4.1113`, whose `BNCQ1009` and `BNCQ3001` now follow a delegate held in a local to its body; the restore resolves `2026.4.1113`, and the analyzer loads into both compilations and reports nothing. `docs/publishing.md` takes the template's version-floor sentences under "Choosing the version" and its two floor rows in the failure table. The scripts did not change in that release, and `scripts/repo-conventions.cs` and `scripts/release-target.cs` still match the template by SHA-256. Measured as CI runs it: the build with warnings as errors, 0 warnings, 55 of 55 tests, pack, `assert-packages`, and `check` conforms. **The sync to `2026.4.1113`** (2026-11-13, on the maintainer's word, from the Templates session): `scripts/repo-conventions.cs` and `scripts/release-target.cs` are that release's, byte for byte. `resolve` now refuses a version below the newest nuget.org lists for the id, unless nuget.org already lists it (a re-run); tried against nuget.org, whose newest is `2026.4.1031`: `v2026.4.1113` resolves, `v2026.4.1031` passes as a re-run, `v2026.4.1030` and `v2026.3.702` are refused with the floor message. `check` now also asks for the `Bennewitz.Ninja.CodeQuality` pin, which is raised from `2026.4.1104` to `2026.4.1111`, every rule at its default, the family's decision of 2026-11-10: the analyzer loads into both compilations here and reports nothing. The new floor is an invariant row in `AGENTS.md` and is named in `scripts/AGENTS.md` and `release.yml`. Measured as CI runs it: the build with warnings as errors, 0 warnings, 55 of 55 tests, pack, `assert-packages`, and `check` conforms. The sync to `2026.4.1111` brought the checks that `packages.push` resolves through `scripts/release-target.cs` and that `Bennewitz.Ninja.AssemblyQuality` is pinned. The catch-up brought `scripts/release-target.cs` and the template's `release.yml`, `docs/publishing.md`, and the `Packaging` and `AssemblyQuality` tests ported to MSTest; `NUGET_USER` is a repository variable (`JanusMael`), not a secret, so a 401 shows the name it tried, and the old secret is deleted. The first blank-version preflight, run `43050490199`, logged in and published nothing. `Microsoft.VisualStudio.Threading.Analyzers` 18.12.1 is referenced privately with only `VSTHRD101` and `VSTHRD110` on, the family's decision of 2026-11-03. Nothing the package ships changes, so no release follows from any of these syncs |
| Plans | `plans/` exists, with its own `AGENTS.md` and `CLAUDE.md` and a row in `AGENTS.md`'s Layout table. `scripts/repo-conventions.cs` counts untracked files, so those two are needed the moment the directory exists on disk, before anything in it is committed |
| CI | green |

Releases are cut by pushing a `vYEAR.QUARTER.MMDD` tag; `release.yml` resolves it through
`scripts/release-target.cs`, which refuses any other shape, a quarter that is not the date's, and a
`<family>/v` tag, since this repository declares no families. It then builds, tests, packs, asserts
the packed ids against `packages.push` / `packages.local`, publishes via NuGet Trusted Publishing
(OIDC), and creates the GitHub release. The push and the release assets name each resolved id; no
`*.nupkg` glob is pushed, which is step 1 of `plans/00009` in Bennewitz.Ninja.Templates, and
`PackagingTests` holds the workflow to it. A dispatch with `version` blank is a credential preflight
that lists those ids and publishes nothing. No long-lived NuGet API key exists in the repo: the
`NUGET_USER` variable plus the nuget.org trusted-publishing policy is the whole credential story.
`docs/publishing.md` is the runbook.

⛔ **Release notes are written by hand, and `--generate-notes` is not even a starting point to edit:
it reports merges, not effects.** It has now misled twice. For `v2026.4.1031` it listed two pull
requests from before that release; for `v2026.4.1116` it listed five template syncs and **never
mentioned `BNAV05`, a breaking change, or the Debug hold** — a body that stayed live for a day
before being replaced by hand. It yields an *empty* body only when nothing landed by pull request:
work done in this session lands directly on `main`, but the Templates peer session opens pull
requests here (#9 through #13), which is exactly what it found and reported as the release.

One release per calendar day. A package version is the three-part `YYYY.Q.MMDD`, so a same-day
second release has nowhere to go, and a four-part tag is not the answer: the fourth segment already
means `HHmm` in `AutoVersion`, the stamp the generator puts on an assembly, so `2026.3.925.1` reads
as a build at 00:01. Decided family-wide through Bennewitz.Ninja.Templates, relayed by the
AssemblyQuality session after it hit the question on a same-day crash fix. `AutoPackageVersion`
already computes the three-part form, so nothing here changed.

## `plans/00001` — a Debug build holds its stamp to the day

[`plans/00001`](plans/00001-a-debug-build-holds-its-stamp-to-the-day.md), approved 2026-11-16 and
frozen. Drift from it is recorded here, never edited into it.

| Step | State | Notes |
|---|---|---|
| 1 · `IncrementalBuildTests` and its fixture | **done**, red as the plan requires | Below |
| 2 · `MinimumValueOfHHmm` to `0` | **done** | Below |
| 3 · The hold in `Build.props` | **done**; the suite is green, 72 of 72 | Below |
| 4 · `BNAV05` and the validating condition | **done**; 89 of 89 | Below |
| 5 · `VersionDerivationTests` | **done**; 97 of 97, and proven red both ways | Below |
| 6 · The documents | **done**; `check` and `assert-packages` both pass | Below |
| 7 · The `AGENTS.md` invariants | **done**; `check` conforms | Below |
| 8 · A release | **done** — `v2026.4.1116`, tagged by the maintainer 2026-11-16, listed on nuget.org 2026-11-17 | Below |

### Step 1, as built

`Tests/fixtures/incremental` is the four-project consumer the plan measured, `Core` ← `Model` ←
`App` with `Leaf` referencing `Model` and `Core`. `Tests/…/Incremental/FixtureConsumer.cs` copies it
to the platform's temp location, renames the templates, writes the two files NuGet would import, and
reads each project's `CoreCompile` decision out of a detailed log;
`Tests/…/Incremental/IncrementalBuildTests.cs` holds the assertions. 66 tests now, 62 green and the
four the plan says must be red until step 3.

**Red, measured 2026-11-16 against today's `Build.props`**, which is the defect the plan exists for:

| A Debug build after | Compiled |
|---|---|
| nothing changed, as a solution | `App`, `Core`, `Leaf`, `Model` — 4 of 4 |
| a body edit in `Core`, which the other three reference | 4 of 4 |
| a body edit in `Leaf`, which nothing references | 4 of 4 |
| nothing changed, one project with no `-c` | `Core`, `Leaf`, `Model` — 3 of 3 |

**`Configuration` as the package props see it** is now asserted rather than probed, five rows, and it
is what decision 2 rests on. The distinction is the solution, not the verb:

| Command, no `-c` | `Configuration` at that point |
|---|---|
| `dotnet build` of one project | **empty** |
| `dotnet build` of a solution | `Debug` |
| `dotnet pack`, either | `Release` |
| `dotnet publish` of one project | `Release` |

⚠ **Reading `Configuration` from the project body instead reports `Debug` for every one of those.**
It is the SDK's default, already applied, and a probe placed there measures nothing about this
decision. One was written that way during the plan's step-back and appeared to refute decision 2.

**Two choices worth keeping:**

- **The fixture's project files carry a `.template` suffix**, renamed on copy. As `.csproj` they are
  found by `scripts/repo-conventions.cs`, which would hold them to the family's build properties:
  measured, `check` reports "2 projects evaluated" with the suffix and would have had six without it.
  The repository already uses the suffix for files MSBuild must not pick up.
- **No `Directory.Build.props` or `Directory.Build.targets` is committed in the fixture**; the test
  writes both into the copy, because they need the absolute path of this repository's `Build.props`,
  `Build.targets` and the generator assembly the test run built.

**Drift from the plan, one item.** Step 1 says the test records what `Configuration` reaches the
package props for `dotnet test` as well. It does not: `dotnet test` over a fixture with no test
project exits 1 before reporting, and giving the fixture a test project of its own would pull MSTest
and a restore into it for one data point. The four commands that can be measured are. `dotnet test`
builds Debug, so decision 2 covers it either way; nothing rests on the gap.

**`--filter-class` is not an MTP argument.** It reports zero tests run with exit code 5, the same way
`--nologo` does, so the suite runs whole.

### Steps 2 and 3, as built

**Step 2**, the floor. `Constants.MinimumValueOfHHmm` is `0`, not `100`, and its comment no longer
claims `0100` is the minimum valid `HHmm`. The midnight hour runs `0` to `59`; what rejects a
revision that is not a time is the hour and minute range check below it, `60` to `99` included, and
what rejects the unstamped `1.0.0.0` is `MinimumValueOfMMdd`, untouched. `BuildVersionFromFileTests`
gained four accepting rows, red first against the old constant — `…429.0` as 00:00, `…429.1` as
00:01, `…429.59` as 00:59, and a three-part `2026.4.1116` as that day at midnight, which pins
decision 7's accepted consequence — and two rejecting rows, `…429.60` and `…429.99`, which passed
before and after and are there as regression guards.

**Step 3**, the hold: the two lines `plans/00001` specifies, in place of the one that set
`BuildTimestamp`. Debug and empty take `DateTime.Today`; everything else keeps `DateTime.Now`.

**Measured on this machine, the suite green at 72 of 72** — the drafting session's figures
reproduced independently, by a harness in the repository rather than by scratch scripts:

| A Debug build after | Before step 3 | After |
|---|---|---|
| nothing changed, as a solution | 4 of 4 | **0 of 4** |
| a body edit in `Core`, which the other three reference | 4 of 4 | **1 of 4** |
| a body edit in `Leaf`, which nothing references | 4 of 4 | **1 of 4** |
| nothing changed, one project with no `-c` | 3 of 3 | **0 of 3** |
| an unchanged **Release** build | 4 of 4 | 4 of 4, deliberately |

Confirmed in the generated editorconfig directly: all four projects carry
`build_property.BuildTimestamp = 20261116000000`, one value, the day.

⚠ **The ordinary skip line is not the one that reads like it.** MSBuild writes
`Skipping target "CoreCompile" because all output files are up-to-date…` when a target is skipped,
and `Target "CoreCompile" skipped. Previously built successfully.` only for a second request inside
one build. Worse, **only a target that actually runs gets a `Target "CoreCompile" in file … from
project "X"` header**, so a parser that takes the project from that header cannot attribute a skip at
all. `ReadCompileDecisions` therefore tracks the project from any line naming one and matches both
skip forms. The first version matched one form and took the project from the header: it read 1 of 4
projects as having reached a decision, and the plan's guard — every project must reach a decision a
test can read — failed the run instead of reporting that nothing compiled. That guard earned its
place on the first green build it saw.

The incremental tests spawn real builds, two per test, so the suite now runs about 90 seconds rather
than 3. Node reuse is off and `MSBUILDDISABLENODEREUSE` is set, because a reused node can hold a
stale evaluation of the very file under test.

### Step 4, as built

`BNAV05`, an Error, in `AssemblyInfoGenerator`, with its row in `AnalyzerReleases.Unshipped.md` and
in the README's Diagnostics table. `Build.props` validates the stamp **in the derivation's own
condition** — fourteen digits by regex, month 1 to 12, day no more than
`$([System.DateTime]::DaysInMonth(year, month))`, hour, minute and second in range — so a stamp it
cannot validate leaves `AutoVersion` and `AutoPackageVersion` **empty rather than wrong**. A target
reports it. 17 new tests in `Incremental/StampValidationTests.cs`; the suite is 89 of 89.

**Measured, after:** `20261345000000`, `20260230000000`, `20260229000000`, `20260431000000`,
`20260105250000`, `20260105006000` and `2026010500050X` all derive nothing, where before they derived
`2026.4.1345`, `2026.1.230` and so on. `20240229000000` derives `2024.1.229` and `20260229000000`
derives nothing, which pins `DaysInMonth` against the hardcoded 31 someone will reach for;
`20260131000000` derives `2026.1.131`. Every valid stamp in the step 5 table is unchanged.

⛔ **The two halves divide the work; they do not both fire.** The reporting target runs before the
compiler, so left ungated it failed the build first, every time, and `BNAV05` **could never be
reached in a consumer build** — measured, eight malformed stamps, all reported by MSBuild, none by
the generator. The target is therefore gated on `GenerateAutoVersionedAssemblyInfo != 'true'`:

| | Reports | Why |
|---|---|---|
| Generator enabled | `BNAV05` only | Precise, documented, suppressible as a rule, and it names the offending value |
| Generator disabled | the `Build.props` error only | No generator runs, so nothing else can report — and this is the project that packs `$(AutoPackageVersion)` |

Both leave the two properties empty either way, and `dotnet msbuild -getProperty:AutoPackageVersion`
answers empty rather than wrong in both, which is the assertion that the validation lives in the
condition and not only in the target.

⛔ **Neither message may name the other's id.** The target's error first read "…the generator reports
the same thing as BNAV05 where it is enabled", which put the string `BNAV05` in the log of a build
where no generator ran. The test asserting that the ungated case does *not* report `BNAV05` failed on
it, and a consumer grepping the output would have been misled the same way. The target's error also
carries **no `Code`**: `BNAV05` is the analyzer rule, tracked in `AnalyzerReleases` and suppressible
as one, and an MSBuild error sharing the id would be neither.

**What steps 5 to 7 should build on**, since it was written for step 4 and the plan predates it:

- `FixtureConsumer.Evaluate(property, args)` runs `dotnet msbuild -getProperty` over the fixture's
  `Leaf` project and returns the value — an evaluation, no target, no compile, so it is fast and is
  the right tool for step 5's stamp table. `FixtureConsumer.Run(verb, target, args)` is the build
  form, and `Build(args)` the solution shorthand.
- The fixture's written `Directory.Build.props` reports `FIXTURE-CONFIGURATION`, `FIXTURE-STAMP`,
  `FIXTURE-AUTOVERSION` and `FIXTURE-AUTOPACKAGEVERSION` from a target, read back with
  `FixtureConsumer.ReadReportedValue(log, key)`, which throws rather than returning empty when the
  report is missing.
- Step 5's end-to-end case needs a built assembly's `AssemblyFileVersion`: the fixture's output sits
  under `<copy>/src/<Project>/obj/<Configuration>/net10.0/<Project>.dll`, and
  `BuildVersionFromFileTests` already shows the `FileVersionInfo` pattern.

**Drift from the plan.** Step 4 says a fixture build "reports `BNAV05` and the `Build.props` error"
for each bad stamp. It reports exactly one of the two, by the division above, which the step could
not have anticipated: that the target pre-empts the compiler is only visible once both exist. The
plan's other step-4 assertions — the ungated case, `-getProperty` answering empty, `DaysInMonth`
pinned by the two Februaries — hold as written.

### Step 5, as built

`Tests/…/Incremental/VersionDerivationTests.cs`, the guard for the one invariant this repository had
no automated check for: the CalVer derivation exists twice, in `BuildVersion` and in `Build.props`,
and one `BuildTimestamp` goes into both. 8 new tests; the suite is 97 of 97.

**Each row is asserted three ways, not two.** The MSBuild value against the C# value catches an
ordinary one-sided change; both against a literal written down when the plan was approved catches a
change made to *both halves at once*, which the first comparison cannot see by construction. The
stamp is parsed in the test exactly as `AssemblyInfoGenerator` parses it — `yyyyMMddHHmmss`,
`InvariantCulture`, `AssumeLocal` — since parsed any other way it would not be the comparison it
claims to be.

⭐ **Proven red both ways before being trusted**, which is what the plan asks of this step and the
only evidence that a guard guards anything:

| Perturbation, one half only | Result |
|---|---|
| `Build.props`' Q1 boundary from `<= 3` to `<= 2` | **1 failure**, "the last minute of Q1", on the C#-against-MSBuild assertion |
| `GetQuarter` from `(Month + 2) / 3` to `(Month + 1) / 3` | **8 failures** — three rows here, plus the five `BuildVersionTests` culture rows |

Both were reverted and the tree re-measured green. Note the asymmetry: the C# half already had
independent cover, and the MSBuild half had **none** — one perturbation of `Build.props` would have
shipped silently before this step, and that is the defect the step exists for.

**The end-to-end case** builds the fixture with `20260913161300` and compares MSBuild's `AutoVersion`
with the `AssemblyFileVersion` the generator wrote into `Leaf.dll` in that same build, read back with
`FileVersionInfo` from the Win32 version resource the compiler synthesised — the four integer parts,
not the `FileVersion` string, whose form belongs to the resource. Nothing in it is compared against a
value a test author typed: each side computed its own from the one stamp.

**`FixtureConsumer.EvaluateMany` is new**, and `Evaluate` now delegates to it. Starting `dotnet` is
nearly all an evaluation costs, and `-getProperty` may be repeated — MSBuild answers them together
under one `Properties` object — so a row wanting `AutoVersion` and `AutoPackageVersion` asks once.
**Measured: 3m44s for the suite with two calls a row, 2m32s with one.** The property name is anchored
to its opening quote in the pattern, so asking for `AutoVersion` never reads `AutoPackageVersion`,
which ends with the same characters.

⚠ **The suite's wall time is not stable and should not be quoted as one number.** The same green tree
measured 2m32s and 5m57s on this machine within the hour, and the two perturbation runs took 4m49s
and 7m24s. Every incremental test spawns real builds, so the figure tracks whatever else the machine
is doing. What is stable is the *shape*: roughly 3 seconds of the suite is unit tests and the rest is
MSBuild.

**No drift from the plan.** Step 5's table, its three-way assertions, the end-to-end case and the
red-both-ways requirement all hold as written.

⛔ **Found while building step 5, and it belongs to steps 6 and 7: `Tests/AGENTS.md` is stale.** Its
file table lists neither `Incremental/IncrementalBuildTests.cs`, `Incremental/StampValidationTests.cs`
nor `Incremental/VersionDerivationTests.cs`, and its closing sentence — *"Nothing here runs
`AssemblyInfoGenerator` through a generator driver or evaluates `Build.props` / `Build.targets`;
those are exercised only by building a consuming project"* — has been wrong since step 1. Building a
consuming project is now exactly what those three do. Steps 1 and 4 each left this behind; step 5 is
naming it rather than making the same omission a third time.

### Step 6, as built

Decisions 8 and 9, in five files. `check` conforms, `assert-packages` reports *"Each README of
`packages.push` links only absolutely"*, and the suite stays 97 of 97.

| File | What changed |
|---|---|
| `docs/MultiProjectBuildTimestamps.md` | The consistency claim corrected to what was measured; a *Why Debug holds its stamp to the day* section with the 4-of-4 → 0-of-4 table and a *What the hold costs*; two new rows in *Alternatives considered* — the hold itself, and the dismissed stamp-that-stays-still |
| `README.md` | The `BuildTimestamp` and `Configuration` rows of *Configuration Reference*; *Timestamp Consistency* gains the hold, the measurement and the `BuildRelease` cost |
| `Build.props` | The comment above `BuildTimestamp`, which described the old per-build capture, replaced with why there are two lines, why an empty `Configuration` counts as `Debug`, and what the hold costs |
| `Build.ps1.template`, `Build.sh.template` | Decision 9: each says a stamp passed there **overrides** the hold, so a consumer running them in the inner loop knows to drop the line |

**The claim that was wrong, and exactly how.** The document said that captured at evaluation "all
projects normally land on the same value". Measured, 19 of 24 clock-stamped builds stamped their
projects with **more than one value, up to three**.

⛔ **The correction itself was then wrong, and shipped that way in `v2026.4.1116`.** It added that
"none of those 24 crossed a minute, so the *version* — precise only to `HHmm` — agreed throughout",
and called a stronger reading an overstatement. **Re-measured 2026-11-17 on SDK 11.0.100.** The
method, which needs no harness of its own: lay out `Tests/fixtures/incremental` as
`FixtureConsumer.Create` does, add a `BeforeTargets="CoreCompile"` target that echoes
`$(MSBuildProjectName)` with `$(BuildTimestamp)`, then 24 times delete every `obj` and `bin` and run
`dotnet build incremental.slnx -c Release -v:detailed -nodeReuse:false -m:1`, counting the distinct
stamps each build reported. Release, because Debug now holds to the day and would report one value by
construction.

⛔ **And the re-measurement's first conclusion was wrong too — caught by stepping back on it before
anything else was built on it.** The whole phenomenon needs **`-m:1`**, which is what
`FixtureConsumer.Run` hardcodes for log attributability and what **no consumer passes**:

| How the build ran | Distinct stamps across the four projects |
|---|---|
| `dotnet build <solution>`, default parallelism | **1 value, 16 of 16** — 10 plain, plus 6 with a 4-second `Exec` delay inserted into `Core`, which the other three reference |
| `dotnet publish <project>`, with or without `-m:1` | 1 value, 6 of 6 |
| `dotnet build <solution> -m:1` | **2 or 3 values, 24 of 24**, ~1–2 s apart; **1 of 24 crossed a minute** (`20261117112859` / `20261117112900`) |

All four projects reported in every run — checked, so a single value is agreement and not a missing
report. Under `-m:1` the late one is always `Leaf`, built last because it references the other two,
evaluating after `Core` has built. Under default parallelism MSBuild evaluates the solution's
projects together *before* any of them builds, which the inserted delay could not perturb.

📏 **The lesson is the shape of the claim, three times over.** Each edition of that paragraph
generalised a measurement whose configuration it never named: the original said projects always
agree; `v2026.4.1116` said 19 of 24 disagree and the version still agrees; the first fix here said
24 of 24 disagree and the version sometimes does not. The common defect is the conclusion, not the
arithmetic — and the last of the three was written in the same commit that diagnosed the defect in
the other two. The document now reports each configuration with its number, draws no general
conclusion, and states plainly what is **not** measured: a genuinely large solution, where a
parallel build may still reach projects minutes apart.

### The large solution, measured — 2026-11-17

⛔ **Measured on the maintainer's word, and it overturned the `-m:1` conclusion above.** The spread
is not an artifact of a flag: it **scales with project count**, and four projects was simply too few
to show it.

150 projects (one root, 149 leaves referencing it), generated in temp, `dotnet build -c Release`
with **default parallelism** and no flags, SDK 11.0.100. All 150 reported in all 25 builds, so a
single value would be agreement and not a missing line:

| | |
|---|---|
| builds with more than one stamp value | **25 of 25** |
| most distinct values in one build | **12** |
| spread, seconds | min 1, max 11, **mean 8** |
| builds whose projects took two different `HHmm` minutes | **2 of 25** — observed, not modelled |

The two crossings are `202611171401`/`202611171402` and `202611171402`/`202611171403`: **two
assemblies of one build carrying versions a minute apart.** That is the risk the document had been
reaching for since its first edition, and the edition before this one had ruled it out.

**The mechanism, now consistent with every measurement taken.** A project's stamp is captured when
the build first *evaluates* it, so the spread is how long evaluation takes to reach the last project.
At four projects a parallel build evaluates them together before any compiles — a 4-second `Exec`
delay forced into the one the others reference could not separate them over 6 builds. `-m:1`
separates them only because it serialises evaluation behind each project's build, which is a small-
scale stand-in for what scale does on its own. At 150 projects no flag is needed.

**Consequences, stated separately because they differ:** `BuildRelease` carries the seconds, so it
differs between projects on essentially every clock-stamped build of a large solution.
`AutoVersion` (`HHmm`) and `AutoPackageVersion` (the day) differ only when the spread straddles a
boundary — 2 of 25 here.

✅ **Measured 2026-12-03, and the answer is no — see the section below.** Those are one-type projects,
so what this section measures is the duration of *evaluation*; whether projects slow to **compile**
behave differently was left open here and in the document, and was the last unmeasured claim in a
packed, consumer-facing file.

📏 **The guidance this finally produces**, and the reason the measurement was worth taking: in a
solution of any real size, pass `-p:BuildTimestamp` on the builds whose version must be uniform —
Release and CI, where the clock is still taken per project and the artifact leaves the machine.
`Build.ps1.template` and `Build.sh.template` already do. Debug needs nothing, being held to its day.

⚠ **`assert-packages` reads every `.nupkg` in the directory it is given, so a stale one fails it
misleadingly.** Run against `packages/Release`, it reported four relative links in "the README" —
all four from a `2026.3.928` package left there in September, whose README genuinely did link
relatively before `v2026.4.1031` fixed it. The cited line numbers do not match the current README,
which is the tell. Pack into a fresh directory before believing a failure: `packages/` is gitignored,
so whatever is in it survives everything else.

**No drift from the plan.** Step 6's three verifications hold as written, including that `README.md`,
`Directory.Build.props.template` and the `BNAV04` message still describe one setup — three properties
required and three optional, unchanged, there being nothing new for a consumer to set.

### What widens the stamp spread, measured — 2026-12-03

✅ **Closes the last unmeasured claim in `docs/MultiProjectBuildTimestamps.md`**, which is packed
into the package and therefore consumer-facing. ⚠ **The first edition of this record was itself
wrong, in this document's signature way — load-dependent seconds reported without their condition.
What is below is the corrected version; the arc is kept because it is the lesson.**

**The question.** The 150-project measurement of 2026-11-17 used one-type projects, so what it
measured was the duration of *evaluation*. Whether projects slow to **compile** behave differently
was never tested.

**The design.** Project count held at **13 in every cell** — count being the variable three editions
of that passage each generalised past — with graph shape (star of depth 2, chain of depth 13),
source weight (trivial, ~9,200 lines of generic LINQ-heavy source) and build mode (default, `-m:1`)
as the axes. SDK 11.0.100, Release, 16 logical cores. Every build forced cold by deleting
`obj\Release` and `bin\Release`, which both makes the compile happen and stops a stale
`editorconfig` being read as this build's stamp. Read from `build_property.BuildTimestamp`, the only
surface carrying **seconds**.

⛔ **No forced delay, and that is the design rather than a preference.** `plans/00001`'s 4-second
`Exec` delay "could not separate them" across 6 builds, and the reason generalises: a delay
postpones a project's *build* while the stamp is taken at its *evaluation*.

| Shape | Source | Mode | Machine | Wall | Distinct | Spread | Crossed |
|---|---|---|---|---|---|---|---|
| star | trivial | default | quiet | 2–7 s | 1 | **0 s** | 0 of 5 |
| star | slow | default | quiet | 11–17 s | 1–2 | **0–1 s** | 0 of 5 |
| chain | slow | default | quiet | 33–37 s | 1–2 | **0–1 s** | 0 of 5 |
| **chain** | **slow** | **default** | **saturated** | **78–100 s** | 2 | **1 s** | 0 of 2 |
| star | trivial | `-m:1` | quiet | 4–6 s | 5–6 | 4–5 s | 0 of 4 |
| star | trivial | `-m:1` | saturated | 24–38 s | 11 | 21–35 s | 1 of 2 |
| star | slow | `-m:1` | quiet | 25–35 s | 12–13 | 23–32 s | 3 of 5 |
| star | slow | `-m:1` | saturated | 43–47 s | 12 | **39–44 s** | 2 of 2 |

"Saturated" is other sessions on this machine holding the CPU at **100% with ~50 concurrent compiler
processes**, measured with `Get-CimInstance Win32_Processor` rather than assumed.

⭐ **Row four is the strongest line.** A **100-second** build, serialised by its own dependency
chain so that no two of its 13 compiles overlap, on a machine with nothing left to give — and every
project still stamped within **one second**. With the parallel rows above it, the spread held at
0–1 s across wall times from **2 s to 100 s**, a fiftyfold range, while compile duration,
dependency depth and machine load were each varied in turn.

📏 **The two findings.** Under default parallelism MSBuild sweeps the whole graph before
compiling, at any depth, so the spread is only how long that sweep takes — **project count alone**,
and nothing about how long projects take to build can reach the stamp. Under `-m:1` evaluation is
serialised behind each project's build, so **the spread is the build's wall time**, which it was in
all four `-m:1` rows to within a few seconds.

⚠ **The correction, and how it was caught.** The first edition of this section claimed compile
duration "dominates" the `-m:1` spread, quoted the trivial `-m:1` cell at 4–5 s, and dismissed a
30-second build in it as an unexplained outlier. Re-running the committed harness happened to fall
while other sessions had the CPU at 100%, and the whole cell came back at 21–35 s — so **the
discarded build was most likely the honest one, and the figures kept were the quiet case.** The
right statement is that the `-m:1` spread equals the build's duration, so project count, compile
time and machine load all widen it identically; compile duration is one input, not a special cause.
**The absolute seconds in those rows are therefore not portable, and the document now says so.**

⭐ **What the accident bought.** The saturated machine was a better experiment than a quiet one: it
pushed a parallel build to 100 s and left the spread at 1 s, which no amount of extra load can
explain away. The load-invariance of the parallel case is now the best-supported claim in the
document.

⚠ **The irony is the lesson, and it belongs here rather than in the document.** This passage's
recurring failure is publishing numbers whose configuration was never stated, and the commit that
set out to fix that (`663c76b`) did it again — naming count, shape, weight and mode while silently
omitting machine load. **The axis you forget is the one that bites.** The harness now reports wall
time beside every spread, which is what made the discrepancy visible within minutes.

### Decisions taken 2026-12-03

| Decision | Choice |
|---|---|
| Release the doc change as `v2026.4.1203`? | ⛔ **Hold for the next real release.** `v2026.4.1203` was available (the previous tag was made 2026-12-02 local, so the one-per-day rule was satisfied), but the only packed file that changed is this document, and the **published** version already tells consumers to pass `-p:BuildTimestamp` on Release and CI builds — the new section strengthens the reason rather than correcting an error, so nobody is at risk waiting |
| Where the harness lives | **Committed as a new top-level `Harnesses/` directory**, overruling the recommendation to leave it in scratch. It therefore carries `AGENTS.md`, a `CLAUDE.md`, a Layout row and the `DefaultItemExcludes` entry below |
| Relay to Bennewitz.Ninja.Templates | **The release and the new directory, not the measurement** — the first two are what it tracks and what touches conventions; the measurement is this package's own behaviour |

⛔ **`Harnesses\**` is in the root csproj's `DefaultItemExcludes` although the directory holds no
C#.** A harness *generates* consumer solutions, and a fixture left under the repository would arrive
in the root project's `**/*.cs` glob with 13 projects' sources and their `obj\` directories — the
`CS0579` case, from a direction nobody would look for it. `StampSpread/gen.py` also refuses an
output path inside the repository.

⚠ **That refusal's first negative control passed, which proved nothing**, and finding out why was
worth more than the control: a *relative* path such as `Harnesses/StampSpread/fixture` was being
silently relocated to temp instead of refused, so the guard was unreachable by the most likely
mistake. It now refuses any relative path with separators and accepts only a bare name or an
absolute path, and all four cases are exercised by hand.

### Step 7, as built

The invariants, in four `AGENTS.md` files. `check` conforms.

| File | What changed |
|---|---|
| `AGENTS.md` | Two new invariant rows — the Debug hold, guarded by `IncrementalBuildTests`; and *a stamp that is set and does not parse is reported, never replaced in silence*, guarded by `StampValidationTests`. **The two-derivations row's guard stops being "nothing automated" and becomes `VersionDerivationTests`**, which is what `plans/00001` decision 11 exists for. The ungated-`Build.props` row now names the test that covers its case |
| `Versioning/AGENTS.md` | The same guard on its own copy of the two-derivations rule; a new row for `MinimumValueOfHHmm` being `0`; and a *What reading a stamp back now answers* section carrying decision 7's two consequences |
| `Tests/AGENTS.md` | The four `Incremental/` files, which it had never listed, and the correction below |
| — | `PROGRESS.md`, this section |

⛔ **`Tests/AGENTS.md` had been wrong since step 1, and steps 1 and 4 both missed it.** Its closing
sentence read *"Nothing here runs `AssemblyInfoGenerator` through a generator driver or evaluates
`Build.props` / `Build.targets`; those are exercised only by building a consuming project"* — while
three new test classes were doing exactly that. The file table listed none of them either. A
directory's `AGENTS.md` is what the next session reads before touching that directory, so a stale one
costs more than a stale comment: this plan's own steps are the evidence.

**The `--filter-class` trap is now a rule there**, beside `--nologo`: neither is an MTP argument, both
report zero tests run with exit code 5, and that reads as a suite that found nothing rather than as a
rejected argument.

⭐ **Correction, measured 2026-11-16: `--filter` *is* supported, and the belief recorded in step 1 —
"so the suite runs whole" — was wrong.** `dotnet test … --filter "FullyQualifiedName~VersionDerivationTests"`
runs those 8 in 53 seconds, and `~BuildVersionTests` runs 15 in half a second, where the whole suite
takes minutes. One failing argument (`--filter-class`) was generalised into "there is no narrowing
flag", and that generalisation cost every run since step 1 the full suite. `Tests/AGENTS.md` now
carries both halves: `--filter` for the inner loop, the whole suite for CI and for any claim that it
is green.

**Four `nothing automated` rows remain in the root `AGENTS.md`, and eleven across the other
directories.** They are left as they are deliberately — the step asks that the table "name a real
guard for every row it can", and these guard things no test in this repository reaches: the packed
assembly's dependency surface, the `GenerateAssembly*Attribute` suppression set, the
`CompilerVisibleProperty`-to-`build_property` correspondence, and that three documents describe one
setup. Each is a candidate for a plan of its own, none for a silent edit here.

**No drift from the plan.** Step 7's verification — `check` conforms, and the invariant table names a
real guard for every row it can — holds as written.

### Step 8, as released — `v2026.4.1116`

Prepared 2026-11-16 by decision (everything but the tag), tagged the same day by the maintainer,
confirmed on nuget.org 2026-11-17.

- **`BNAV05` moved** from `AnalyzerReleases.Unshipped.md` into `AnalyzerReleases.Shipped.md` under
  `## Release 2026.4.1116`. `Unshipped.md` now holds only its header, which is the state
  `RS2000`/`RS2001` expect between releases. Proven to be a real check, not a skipped one: removing
  the row produced `error RS2000: Rule 'BNAV05' is not part of any analyzer release`.
- **The notes were written by hand** and replaced the body `--generate-notes` had produced. See the
  finding below: that body was live and misleading for a day.
- **The packed artifact was verified from the release asset**, not from the working tree — unzipped,
  and read: `build/Bennewitz.Ninja.AutoVersioning.props` carries `DateTime]::Today` (the hold); the
  analyzer assembly carries `BNAV00` through `BNAV05`; the corrected
  `docs/MultiProjectBuildTimestamps.md`, the README's hold section and both templates' override
  warning are all present.

⛔ **A green `release.yml` is not a release, and 17 minutes of `404` is not a failure either.** The
push logged `Created … 429ms` and `Your package was pushed.`; the flat container, the package page
and the registration index all still read `404` / `"upper":"2026.4.1031"` 17 minutes later, and read
`200` with `2026.4.1116` listed the next morning. NuGet's validation sits between the two, and
**anonymously a validation that failed looks exactly like one that has not finished** — only the
owner's nuget.org account or email distinguishes them. `AGENTS.md`'s Releasing checklist already
said to confirm on nuget.org and not on a green run; this is what that sentence is worth.

⛔ **`--generate-notes` produced a misleading body, and it stayed live for a day.** It listed the
five template-sync pull requests and **never mentioned `BNAV05`, a breaking change, or the Debug
hold** — a release whose public notes described chores. It is the second time it has misled here (the
previous release's body named two pull requests from before that release). The body is now the
hand-written notes. ⛔ **The `--generate-notes` body is not a starting point to edit; it is wrong
about what the release contains, because it reports merges rather than effects.**

⛔ **The `## Release 2026.4.1116` heading was the tag's date, so that commit committed to tagging on
2026-11-16.** Tag on another day and both the heading and the tag must change together — the version
*is* the date, and `scripts/release-target.cs` refuses a quarter that is not its date's. The
Releasing checklist in `AGENTS.md` says so, beside the one-release-per-day rule.

**The one-release-per-day rule is now in the Releasing checklist**, on the maintainer's word of
2026-11-16. It had been recorded here but deliberately withheld from `AGENTS.md`, having arrived as
another session's relay rather than from the maintainer; that reservation is now resolved. The
checklist is where someone cutting a release actually looks, which is the whole point of moving it.

### Decisions taken 2026-11-16, after steps 5 to 7

| Question | Decision |
|---|---|
| Route for the six commits | **Straight to `main`**, matching steps 1 to 3 of this plan and this file's own statement that commits land directly. Pushed `3377252..1c814a9`; CI green, run `43954588140` |
| How much of step 8 | **Everything but the tag**, as above |
| The one-release-per-day rule in the checklist | **Add it** |
| `.Abstractions` | **Write the plan now** — `plans/00002`, draft |
| The 15 `nothing automated` invariant rows | **Leave them, revisit per change.** They are honestly labelled, and several guard what no test here reaches — a consumer's compiler, the packed assembly's load surface. A guard is added when a change touches that area, not as a campaign |
| The tag | **`v2026.4.1116`, today, by the maintainer.** The staged heading already matches |
| `.Abstractions`' public surface | **Trim the unused three before the first release** — `plans/00002` decision 8 |
| The stale worktree | **Removed**, with its branch |

### Decisions taken 2026-11-17

| Question | Decision |
|---|---|
| `plans/00002`'s namespace for the moved types — **permanent after publication** | **`Bennewitz.Ninja.AutoVersioning`**, matching the package family a consumer installs, rather than leaving `…SourceGenerators` (which would have a consumer write `using …SourceGenerators;` to read a version number out of a package called `.Abstractions`) or `…AutoVersioning.Versioning` (a segment implying a sub-area of three types). Mechanical, and it lands in step 1 beside the API trim so step 2's move stays a pure move. `plans/00002` decision 11 |
| `.Abstractions`' README | **Its own**, not shared. The two packages have different audiences, and a shared README would open the library's nuget.org page with `CompilerVisibleProperty`, `Directory.Build.props` and the `BNAV` diagnostics. A shared README was not available as a middle path anyway: it needs a declared family in `.github/repository.json`, which also changes the release tag shape to `<family>/v…`. `plans/00002` decision 12 |
| Whether to measure a large parallel solution | **Measure it**, rather than leave the document's opening premise resting on nothing. ⛔ **It overturned the previous correction.** See *The large solution, measured* below |
| `.Abstractions`' target framework | **netstandard2.0**, not the family's net10.0. Exempted in `.github/repository.json` with its reason. Reach is the point of the package; multi-targeting was offered and declined. See *Step 2, as built* |
| The trusted-publishing policy's Glob Patterns | **Widened by the maintainer to the wildcard `Bennewitz.Ninja.AutoVersioning*`**, 2026-11-19, which covers both ids. ⛔ Step 6's widening is therefore **done** — and it was the one gate nothing could verify, since a preflight's token exchange happens before any id is considered |
| The wildcard's latent hazard | **A tripwire test, not a narrower policy.** `packages.local` must stay empty while the policy is a wildcard, and `PackagingTests.While_the_policy_is_a_wildcard_no_id_is_private` fails the build if an id appears there. Proven to fire |
| `FuzzyBuildVersionComparer` | **Restored as `public` in `.Abstractions`**, with the hashing tooling kept `internal`. Reverses part of decision 8; see *Drift from decision 8* below |
| `Hashing/`, left with no compiling caller by step 1 | **Resolved by the above rather than decided**: it moved into `.Abstractions`, and the restored comparer is its caller again |

⛔ **Verified while settling the README decision: a package carrying NO README passes the link check
silently.** `scripts/assert-packages.cs` guards it with `r.Readme is not null`, so omitting
`<readme>` from the new nuspec yields a bare nuget.org page and a green run. `plans/00002` step 3
now has to confirm the packed README exists, not merely that its links are absolute.

### Two findings from checking those decisions rather than assuming them

⛔ **`Architecture/AssemblyQualityTests.cs` is a trap for `plans/00002`.** It reads
`private static readonly Assembly Shipped = typeof(BuildVersion).Assembly;`. Today `BuildVersion`
lives in the generator, so that is the generator. **Move `Versioning/` into `.Abstractions` and the
whole class silently retargets to the new assembly — and no test fails.** The generator, which is
the thing a consumer's compiler loads and the only reason those rules exist here, would stop being
tested while the suite stayed green. `plans/00002` decision 9 carries the fix.

📏 **Three public members of `Versioning/` are used nowhere**, measured 2026-11-16:
`BuildVersion.Generate(UInt16, UInt16)` has no caller in the repository at all;
`FuzzyBuildVersionComparer` appears only in one comment in `Hashing/HashCodeUtility.cs`; and
`GetQuarter` is called once, from `BuildVersion.cs` itself. The nested `Constants`, `Formats` and
`VersionBuildInfo` are already `private`. `GetQuarter` is the one that matters most: a public
extension method on `DateTimeOffset` would appear on **every `DateTimeOffset` in every consuming
project** the moment the package ships.

**The `.claude/worktrees/distracted-tharp-4a7182` worktree is gone**, with its branch — 69 MB, last
commit `3688ce9` of 2026-09-22, and **nothing on it that was not already on `main`**. It held a full
stale copy of the source, an older `AssemblyInfoGenerator.cs` among it, and a search run without
pruning it returned those copies looking exactly like real matches. `worktrees` belongs in the prune
list of any search run here.

## `plans/00002` — `TryGetFromFile` reaches a consumer

[`plans/00002`](plans/00002-tryget-from-file-reaches-a-consumer.md), **approved 2026-11-17 and
frozen** (`bbfa418`, committed alone). Drift from it is recorded here, never edited into it. Its two
maintainer-only questions were settled the same day and are in the decisions table above.

| Step | State | Notes |
|---|---|---|
| 0 · Read the policy's Glob Patterns | **done** — and it needs widening | Below |
| 1 · The API trim and the namespace | **done** | Below |
| 2 · The new project and the move | **done** | Below |
| 3 · Packaging | **done** | Below |
| 4 · A consumer test over the `.nupkg` | **done**; 111 of 111, and proven red | Below |
| 5 · The documents | **done** 2026-11-23 | Below |
| 6 · Glob Patterns widened, and a preflight | **done** — widened 2026-11-19, preflight green 2026-11-24 (run `45504048724`) | Below |
| 7 · A release | **done** — `v2026.4.1124`, both ids listed on nuget.org and installed for real | Below |

### Step 7, as released — `v2026.4.1124`, two ids from one tag

Tagged `v2026.4.1124` at `c05e00b` on the maintainer's word, 2026-11-24. Release run
`45504428684`, every gate green before the push, and **both ids accepted**:

```
Pushing Bennewitz.Ninja.AutoVersioning.2026.4.1124.nupkg …             Created   Your package was pushed.
Pushing Bennewitz.Ninja.AutoVersioning.Abstractions.2026.4.1124.nupkg  Created   Your package was pushed.
```

⭐ **No `403`, which was the one gate nothing in this repository could reach.** A policy that failed
to cover the new id would have published the generator permanently and rejected `.Abstractions` in
the same command; the wildcard `Bennewitz.Ninja.AutoVersioning*` admitted a brand-new id. Step 6's
preflight ran first and green (run `45504048724`, `RELEASING: false`, push and release steps
skipped), which proved the login and, as always, nothing about coverage.

**Verified against the feed, not the workflow.** Probed every 60 s from the push:

| Face of nuget.org | When `2026.4.1124` appeared |
|---|---|
| Flat container, both ids | **~9 minutes.** At +8 the generator was listed and `.Abstractions` was not — the new id trailed by a minute |
| `.nupkg` download, both ids | With the flat container |
| Registration index, generator | With the flat container |
| **Registration index, `.Abstractions`** | **Later still** — the client resolves `PackageReference` from this one, so the package was downloadable before it was installable |

⛔ **Then a second lag on top of the first: NuGet's local HTTP cache.** The first install attempt
failed `NU1102 … Found 12 version(s) in nuget.org [ Nearest version: 2026.4.1116 ]` **for the
generator**, whose registration index already carried the new version — a cached service response,
not a feed state. `dotnet restore --no-http-cache` resolved it immediately afterwards.

📏 **A real install, which is the only evidence that counts.** A scratch console app outside the
repository, both packages by `PackageReference` from nuget.org, no local feed and no path to
anything here:

```
stamp    = 2026.4.1124.1702
built    = 2026-11-24 17:02:00 (UTC+00:00)
comparer = True
```

The published generator stamped it, the published `.Abstractions` read that stamp back off the built
assembly, and `FuzzyBuildVersionComparer` was reachable. `plans/00002`'s whole purpose, exercised
from outside.

**Release notes were written by hand, as the rule says.** ⚠ `--generate-notes` has now been useless
three times, and this time in a new way: it produced **one line**, a compare link, because all 14
commits since `v2026.4.1116` landed directly on `main` and it had no pull requests to list. That is
the empty case this file predicted. The hand-written body was in place within a minute of the run.

⭐ `README.md` gained the new id's nuget.org badge in the same change as this record — it was
deliberately held back until the package existed, because a badge for an unpublished id renders as
*invalid* on nuget.org's own rendering of that README.

### Relayed to Bennewitz.Ninja.Templates, 2026-12-03 — ✅ accepted, landing upstream

Sent `v2026.4.1202` and the new `Harnesses/` directory; deliberately **not** the stamp-spread
measurement, which is this package's own behaviour rather than template material. Templates
confirmed the release independently from the flat container, and the maintainer took both points
into the next PR that touches the templates.

⭐ **The finding that generalised was the root glob, and it is a checklist step rather than code.**
`bbpkg` has no project at the repository root, so neither the template nor `repo-conventions.cs` had
anything to widen — the wording that needed it is in Templates' own
`docs/repository-conventions.md`, step 1 of "Bringing an existing repository in", which told a
repository with a root project to exclude only `scripts\**`. It is being widened to cover **any
top-level directory that holds *or generates* C# that is not the root project's source**, citing the
`CS0579` case found here. ✅ **`repo-conventions.cs` does not change, so this repository's copy stays
current** and no sync is pending on our side.

⚠ **Their pin is five releases behind, and raising it crosses a breaking change** — checked here
rather than assumed, and it is safe. The templates pin AutoVersioning **`2026.4.1031`** (verified:
the root `Directory.Packages.props` and all five of `bbapi`, `bbavalonia`, `bbconsole`, `bbpkg`,
`bbweb`), and the maintainer chose to raise it to `2026.4.1202` in that same PR. That jump crosses
`v2026.4.1116`, which this file records as **a breaking change** — the Debug day-hold and `BNAV05`.
Neither reaches them:

- **`BNAV05` cannot fire.** It reports only where `BuildTimestamp` **is set** and does not parse, and
  **nothing in Templates sets `BuildTimestamp` anywhere** — the only match in that repository is a
  `PROGRESS.md` row about a link check. ⚠ Their own stated reason, that no template code *reads* the
  build stamp, does not cover *setting* it, which is why this was worth checking separately.
- **No rename exposure.** The `BAUTOVERSIONING` → `BNAV` rename shipped in `2026.3.928`, below their
  current pin, so they are already on `BNAV` ids.

So no warning was sent. ⭐ **Verifying beat warning**: the obvious message — "careful, that jump
crosses a breaking change" — would have been true in the abstract and useless in fact, and it would
have spent their attention on a risk that two greps ruled out.

`Harnesses/` needs nothing from Templates: `check` conforms with it in place, and its documents are
ours.

### Findings relayed to Bennewitz.Ninja.Templates, 2026-11-26 — ✅ done, not patched here

⛔ **`docs/publishing.md` is a copy of the template's**, so these went upstream; editing them here
would be drift. **Landed in Bennewitz.Ninja.Templates as `62276a8`**, in
`templates/bbpkg/docs/publishing.md` and that repository's `PROGRESS.md`, with its root suite at 276
of 276 and `check` conforming. ⚠ **This repository's copy is therefore one template change behind,
deliberately** — it catches up at the next sync, which follows a Templates *release*; `2026.4.1126`
went out before this landed, so the next one carries it.

- **"Verify against nuget.org" needs to say which nuget.org.** The flat container, the `.nupkg`
  itself and the registration index index at different times, and the client reads the slowest, so a
  flat-container `200` is not yet an installable package. The runbook's verification step should
  check the registration index, or simply install the package.
- **A stale local HTTP cache can report the wrong "nearest version"** for a package that is fully
  indexed, which reads exactly like a feed that has not caught up. `--no-http-cache` separates the
  two in one command.

### `TryGetFromFile` promises `[NotNull]`, and the "polish" cost more than advertised

The maintainer picked this up on 2026-11-30 out of the two API findings left after `v2026.4.1124`.
⛔ **It was recorded as "non-breaking polish", and that premise was wrong**: netstandard2.0 carries no
`System.Diagnostics.CodeAnalysis.NotNullAttribute` — it arrived with netstandard2.1 — so the
annotation needs a shim, and the shim has a collision this repository had not met before.

**What the annotation is, and why the stronger one.** `[NotNull]`, not `[NotNullWhen(true)]`: the
`out` parameter is non-null on **both** paths, since an unrecognised version still answers the
file's version parts with `BuildDateTime` at `MinValue`. That is deliberate and already asserted by
`TryGetFromFile_UnrecognisedVersion_ReturnsFalseWithoutThrowing`, so the weaker annotation would
have understated a guarantee the repository keeps — and still left a consumer reading those parts
after a `false` reaching for a `!`.

⛔ **Measured, not assumed: the shim collides inside this repository.**
`Abstractions/Compatibility/NullableAttributes.cs` declares it `internal`; the generator **links**
that directory (it compiles the same `BuildVersion.cs`) and grants `InternalsVisibleTo` to the test
project, which targets net10.0 and has the BCL's own copy. Naming the type there is:

```
error CS0433: The type 'NotNullAttribute' exists in both
  'Bennewitz.Ninja.AutoVersioning.SourceGenerators' and 'System.Runtime'
```

⭐ **It does *not* collide for a consumer, and that is tested rather than argued.**
`PackagedConsumerTests` packs this assembly and compiles a real consumer against the `.nupkg`; it
passes with the shim inside. A consumer sees only `.Abstractions`' public surface, and the generator
reaches them as an analyzer rather than a reference.

**The maintainer's decision of 2026-11-30, from three options:**

| Option | Taken |
|---|---|
| Ship it, and have the test match the attribute **by full name** | ✅ **Chosen.** The collision stays, as a loud compile error with an explicit message |
| Don't ship it; record it as ruled out | Declined |
| `#if` the attribute out of the generator's compilation | Declined — it would put `#if` into the CalVer reference implementation, the one file `VersionDerivationTests` holds against `Build.props` |

So `TryGetFromFile_PromisesItsOutParameterIsNeverNull` reads `GetCustomAttributesData` and compares
full names, and ⛔ **a test here may never write `typeof(NotNullAttribute)`** — a rule row in
`Tests/AGENTS.md` and in the root `AGENTS.md`. **Proven red** by dropping the attribute from one
overload: the test failed naming that overload and listing what the parameter does carry
(`OutAttribute`, `NullableAttribute`).

⚠ **The READMEs keep their `version!` until this ships.** Both examples are written against the
**published** `2026.4.1124`, which has no annotation, so a consumer copying a `!`-free example today
gets `CS8602` — an error under warnings-as-errors. The `!` comes out of `README.md` and
`Abstractions/README.md` in the same change as the release that carries the annotation.

112 of 112 tests, build 0 warnings 0 errors, `check` conforms.

### Step 4's finding, still open and now permanent-ish

⚠ **`BuildVersion.BuildDateTime` carries a `+00:00` offset it cannot know.** Observed in the install
above: the digits are the build machine's **local** wall clock (17:02 CST) while the offset reads
UTC. A stamp records `MMdd`/`HHmm` and no zone, so the zero offset is a claim the data does not
support, and `BuildDateTime.ToUniversalTime()` is wrong by the build machine's offset. `.Date` and
`BuildTime` are unaffected, which is why nothing caught it. **Pre-existing, not introduced by this
release**, and now shipped in a public API — so changing it is a behaviour change for a future
version, not a fix to slip in.

### Step 6, half done — the policy is widened

⛔ **The maintainer widened the policy to `Bennewitz.Ninja.AutoVersioning*` on 2026-11-19.** That
wildcard covers both ids, so the coverage gap step 0 found is closed — **and it was the one gate in
this plan that nothing could verify.** `docs/publishing.md`: *"A green preflight proves the login
works, not that the policy covers every id. The exchange succeeds before any package id is
considered, so nothing in a preflight can detect a coverage gap. Only the push can, and by then part
of the release is permanent."*

⚠ **A wildcard carries a hazard the repository had already written down.** `packages.local` states
that the policy's pattern must match **nothing** in that file, and a wildcard over the shared prefix
matches any private id by construction — so the first one added would be published permanently by
the next release. That is the `Bennewitz.Ninja.DiffView` near-miss that file exists to prevent.

📏 **The maintainer chose a tripwire over narrowing the policy.**
`PackagingTests.While_the_policy_is_a_wildcard_no_id_is_private` fails the build the moment
`packages.local` stops being empty, naming the wildcard, the consequence and the remedy. Proven to
fire by adding an id and watching it fail. `packages.local`'s own comment now says the same.
⛔ **If it ever fails, narrow the policy — do not delete the test.**

**Not done:** the blank-`version` dispatch preflight. It cannot detect coverage, but it does prove
the login still works and prints the ids a tag would publish, now two.

✅ **Every field of the policy has now been verified**, which is as far as anything short of the push
can go. Owner, repository, workflow file and a blank environment were proven by the preflight of
2026-11-11 (run `43050490199`, which logged in and published nothing); the Glob Patterns by the
maintainer's reading of 2026-11-19 and again 2026-11-24 (`Bennewitz.Ninja.AutoVersioning*`, covering
both ids); the Scopes by the maintainer 2026-11-24, both ticked. ⛔ **What no check reaches remains
unchanged:** a preflight's token exchange happens before any package id is considered, so only the
push can prove the policy admits `.Abstractions` — and by then the generator has published
permanently.

### Step 0, as read — the pattern does not cover the second id

⛔ **The policy's *Glob Patterns and Packages* field reads `Bennewitz.Ninja.AutoVersioning`, a bare
exact id with no wildcard, so it does NOT match `Bennewitz.Ninja.AutoVersioning.Abstractions`.**
Step 6's widening is mandatory, not a formality. Reported by the maintainer 2026-11-17 from
<https://www.nuget.org/account/trustedpublishing>.

**This does not invalidate the plan.** The pattern is a field the policy owner edits; what step 0
existed to catch was the opposite case — a policy that could not be made to cover both ids at all.

📏 **Two exact patterns, not a wildcard, is the form to use.** The field is plural and carries as
many patterns as needed, so `Bennewitz.Ninja.AutoVersioning` and
`Bennewitz.Ninja.AutoVersioning.Abstractions` both go in it. ⛔ A wildcard
(`Bennewitz.Ninja.AutoVersioning*`) would also match a future id — and `packages.local`'s own
comment requires that the policy's pattern match **nothing** in that file. `packages.local` is empty
today, so a wildcard is harmless today and a trap the first time a local-feed-only id is added, at
which point it would be published permanently on the next release. Exactness here matches the
repository's existing refusal to push a `*.nupkg` glob.

✅ **The policy's Scopes were confirmed by the maintainer 2026-11-24: both are ticked** — *Publish
new packages* and *Publish new versions of existing packages*, which is what `docs/publishing.md`'s
field table requires. That was the last unread field on the policy, and it mattered because **the
two ids are in different states on nuget.org.** Measured anonymously the same day, against the flat
container:

| Id | Index | What the release does to it |
|---|---|---|
| `Bennewitz.Ninja.AutoVersioning` | `200` | A new **version** of an existing id |
| `Bennewitz.Ninja.AutoVersioning.Abstractions` | `404` | A new **id**, claimed permanently |

⛔ A scope limited to new versions of existing packages would therefore have matched the generator
and **not** `.Abstractions` — publishing the first permanently and rejecting the second in the same
`dotnet nuget push`. `docs/publishing.md`: *"every id is new until the first release lands."*

⭐ It also fixes where the version floor comes from: `release-target.cs` reads the newest listed
version per id, so the floor is the generator's `2026.4.1116`, while the `404` means `.Abstractions`
has no floor at all — checked 2026-11-16 and confirmed by the probe above.

### Drift from decision 8 — `FuzzyBuildVersionComparer` is restored, and public

⛔ **The maintainer reversed part of `plans/00002` decision 8 on 2026-11-19.** The plan is approved
and frozen, so it is **not edited**; this is the record.

Decision 8 had three unused public members trimmed before the id was published, and step 1 deleted
the comparer under it. Asked why, the reasoning held — unused, and the only thing in `Versioning/`
depending on the rest of the generator — but the maintainer's call is that the type is **wanted as
public API**, with the hashing tooling behind it kept `internal`.

| Member | Decision 8 | Now |
|---|---|---|
| `DateTimeOffsetExtensions.GetQuarter` | `internal` | `internal`, unchanged |
| `BuildVersion.Generate(UInt16, UInt16)` | `internal` | `internal`, unchanged |
| `FuzzyBuildVersionComparer` | deleted | **restored, `public`** — a supported API of `.Abstractions` |
| `HashCodeUtility` | not in the decision | **`public` → `internal`** |

**`Hashing/` moved to `Abstractions/Hashing/`** and was renamespaced to
`Bennewitz.Ninja.AutoVersioning`, the same treatment `Versioning/` got, with the generator linking
its sources back. That is what lets the public comparer keep its `GetHashCode` while the machinery
stays unpublished. ⭐ It also dissolves the dead-code finding step 1 created: `Hashing/` has a
compiling caller again, so the open question about deleting it is closed by not arising.

⚠ **It carries no dependency with it.** `Hashing/` uses only BCL types — the one mention of
`HashCode.Combine` is in a comment — so `.Abstractions` still packs with an **empty dependency
group**. Checked before the move, not after.

📏 **A public API with no test is a defect here, so it has ten now.** The comparer's rule row read
*"Guarded by: Nothing automated"*, which was tolerable for unused internal code and is not for
something a consumer can depend on. `FuzzyBuildVersionComparerTests` asserts the two subtleties that
had only ever been **described** in its remarks:

- **The `HHmm` revision is not a linear scale.** 09:59 and 10:00 are one minute apart while the
  integers 959 and 1000 are 41 apart. **Proven red** by returning the revision undecoded: exactly
  one test failed, `TheRevisionIsDecodedFromHHmm_NotComparedAsAnInteger`.
- **The relation is deliberately not transitive.** With a 3-minute tolerance 10:00≡10:03 and
  10:03≡10:06 but 10:00≢10:06 — asserted, so the warning against deduplicating by sorting is a test
  rather than a sentence.

### Step 5, as built — the documents

| Document | What changed |
|---|---|
| `README.md` | A **Reading a stamp back** section after *Version Format*: the companion id, a `PackageReference`, the five-line call, and that neither package requires the other. It is the packed nuget.org description, so every link in it is absolute |
| `Abstractions/README.md` | A **Comparing two stamps** section. `FuzzyBuildVersionComparer` became public API on 2026-11-19, *after* this README was written, so the package's own page documented a surface it did not have. ⚠ The non-transitivity is stated there as a consumer-facing warning, not as a remark: a tolerance equality that a reader deduplicates with is the way this type gets misused |
| `Abstractions/AGENTS.md` | Its path table listed `Versioning/` alone and never gained `Hashing/`, which moved in on 2026-11-19. Both rows now say what is public and what is `internal`, and `README.md` has a row of its own |
| `Abstractions/Versioning/AGENTS.md` | Its closing paragraph still said these types *"reach no consumer yet"*, which step 2 made false and step 4 disproved. It now names `PackagedConsumerTests` as the proof — ⚠ **and says the surface stays changeable until step 7 publishes it**, which is the only remaining window |
| `PROGRESS.md` | This section; the step table; and the old finding *"`TryGetFromFile` is correct but unreachable by consumers"*, which still read as live and still described `plans/00002` as an unapproved draft with four open questions |

⚠ **No nuget.org badge for the new id yet.** The one in `README.md` is for the generator; a second
would render as *invalid* on every page that shows it until step 7 publishes the id, including the
packed description on nuget.org itself. It goes in after the release, not before.

**Verified:** `check` conforms, 111 of 111 tests pass, and `assert-packages` over a fresh pack of
both ids reports two packages, both declared, **both READMEs linking absolutely** — which is the
check that would have caught a relative link in either new section.

### Step 4, as built — a consumer really calls it

`Tests/fixtures/consumer/` is a one-project consumer, and
`Tests/…/Packaging/PackagedConsumerTests.cs` is the test the plan calls its whole point. One run:
pack `.Abstractions` into a feed, copy the fixture out of the repository, restore it against that
feed **alone**, build it with the generator loaded, run the built assembly, and compare the stamp it
read back through `BuildVersion.TryGetFromFile` with the `AutoVersion` that same build derived.

⛔ **It consumes the `.nupkg`, never the built DLL**, which is the plan's own prohibition and the
reason the test can fail at all: the defect `plans/00002` exists to fix is a *packaging* defect, so a
test wired the way `FixtureConsumer` wires the generator — `<Analyzer Include="…{the built dll}" />`
— would have proved nothing. The fixture gets a `NuGet.config` whose `<clear />` drops every source
the machine would otherwise contribute and leaves the packed directory as the only one, and a real
`<PackageReference>`.

**Proven red**, by packing with `-p:IncludeBuildOutput=false -p:NoWarn=NU5128`, which is what empties
an SDK-packed library: the consumer failed to build with `CS0246 — The type or namespace name
'BuildVersion' could not be found`, exactly the consumer-visible defect. ⭐ The restore still
*succeeded* there: the package resolved and delivered nothing, which is the shape of the failure
this whole plan is about.

⭐ **And the comparison is not vacuous**, which any two-sided equality risks. Built once with
`-p:BuildTimestamp=20260102030405`: the report read `2026.1.102.304` and the consumer read the same
value back out of the assembly's Win32 version resource, so both sides follow a stamp the test chose
rather than agreeing on whatever the clock gave.

**Three details that are load-bearing, not housekeeping:**

- ⚠ **The package version is unique per run and the restore gets its own packages folder**
  (`globalPackagesFolder` in the written `NuGet.config`). A fixed version would let NuGet's global
  cache serve an *earlier* run's package — one that still carried a `lib/` — in place of the one
  under test, and the mutation above would have stayed green.
- ⚠ **The built assembly is run directly, never through `dotnet run`.** A Release build takes a
  fresh `BuildTimestamp` every time, so a rebuild would restamp the assembly and compare two
  different builds.
- The fixture also calls `FuzzyBuildVersionComparer`, which **nothing else proves a consumer can
  reach**: its ten tests all call it from inside this repository, where it is reachable whether or
  not the package exposes it.

`FixtureConsumer`'s `RepositoryRoot`, `GeneratorAssembly` and `CopyDirectory` are `internal` rather
than private now, and `PackagingTests.Pack` takes extra arguments, so there is one way to find the
root and one way to pack rather than a second copy of each.

**Cost:** the whole `Packaging/` folder runs in **3.6 s for all nine tests**, measured 2026-11-19 —
the pack and the consumer round trip overlap. The suite is 111 of 111 in 72 s.

### Step 3, as built — packaging

Two ids now pack, both declared: `assert-packages` over a fresh directory reports
`2 packed, all declared in packages.push or packages.local` and both READMEs linking absolutely.

**`.Abstractions` packs the SDK's way, with no `NuspecFile`** — a deviation from the generator,
which needs one only because its layout is unusual. An ordinary library's default
`lib\netstandard2.0` placement is already right, and a hand-written file list is one more thing to
get wrong. The packed result is exactly three files: the nuspec, `README.md`, and
`lib/netstandard2.0/Bennewitz.Ninja.AutoVersioning.Abstractions.dll`. Its dependency group is
**empty**, so the private analyzers in `Directory.Build.props` do not leak into it.

**Its own README**, decision 12, written in this step rather than step 5 because packing needs the
file to exist. It describes a library — `TryGetFromFile`, the four integer parts, the midnight
behaviours — and links only absolutely.

#### How a second id gets packed, which step 2 left open

⛔ **Each packable project is NAMED, in `ci.yml`, `release.yml` and `Pack.ps1`.** There is no
solution file and none was added: `release.yml` **already named the root project**
(`dotnet pack Bennewitz.Ninja.AutoVersioning.csproj …`), so these workflows are repo-specific
already, not byte-identical template copies, and a second pack line is an ordinary local edit rather
than drift from Bennewitz.Ninja.Templates. `ci.yml`'s bare `dotnet pack` now names both too.

⚠ **In `release.yml` the failure mode of forgetting one is the expensive one**: the push names each
id from `packages.push`, so a declared-but-unpacked id fails the run on a missing file — *after* the
first id has published permanently. The comment at that step says so.

#### Two defects found in the guards themselves

⛔ **`PackagingTests.PackableIds()` could not see the new project at all.** It enumerated
`*.csproj` at the root and one level under `Tests/` — its own summary claimed that was "every
project this repository has", which step 2 made false. The test exists to catch an unclassified
packable project, and it was **blind** to the one just added: its "fails closed" design is defeated
by discovery, not by the flag. It now also sweeps every directory one level below the root. One
level only, never a recursive walk — a `.csproj` never lives in `bin/` or `obj/`.

📏 **The new content test was proven red two ways, and one of them taught something better.** The
plan asks for a case that goes red when `lib/netstandard2.0` is removed:

| Mutation | Result |
|---|---|
| `<IncludeBuildOutput>false</IncludeBuildOutput>` | **`dotnet pack` itself fails**, `NU5128` — *"Add lib or ref assemblies for the netstandard2.0 target framework"* — escalated to an error by `TreatWarningsAsErrors`. ⭐ So a `lib`-less package **cannot be produced here at all**, which is a stronger guarantee than the test |
| `PackageReadmeFile` and the `None Include` removed | Packs **cleanly**, and the test fails with its own message. ⛔ `assert-packages` would have passed that package in silence, its link check being guarded by `r.Readme is not null` |

The README half is therefore the half that was reachable, and it is the half that matters: a
README-less package is a blank page on nuget.org that every other gate accepts.

### Step 2, as built — the new project and the move

`Abstractions/` is a new top-level directory holding
`Bennewitz.Ninja.AutoVersioning.Abstractions.csproj` and `Versioning/`, moved there from the root
with `git mv` so the history follows. `IsPackable` is **`false`** until step 3: the id is not in
`packages.push`, and `assert-packages` fails the build on a packed id declared in neither list.

**Verified as the plan requires:** `dotnet build -c Release` 0 warnings 0 errors with
`TreatWarningsAsErrors`; **98 of 98 tests**, the suite run whole (97 as before, plus the new guard
below); the packed generator still carries `BuildVersion` in
`analyzers/dotnet/cs/…SourceGenerators.dll`, read out of the `.nupkg`; `assert-packages` still sees
exactly one id, and the package still has no `lib/`, which is step 3's job.

**Decision 9's fix is in.** `Architecture/AssemblyQualityTests.cs` read
`typeof(BuildVersion).Assembly`; it now anchors on `typeof(AssemblyInfoGenerator).Assembly` — the
generator cannot move — and a new test, `The_assembly_under_test_is_the_generator`, asserts the
simple name is `Bennewitz.Ninja.AutoVersioning.SourceGenerators`. That is the 98th test. Without it
the failure mode is silent: a rule reading the wrong assembly finds nothing and passes.

#### Four things step 2 needed that the plan does not mention

⛔ **1. There is no solution file, and CI builds the root project and the test project by path.** A
new project is therefore an orphan — `dotnet build` at the root would never compile it, and nothing
would notice it breaking. The root csproj now carries a `ProjectReference` to it with
`ReferenceOutputAssembly="false"` and `PrivateAssets="all"`: a build dependency that passes **no
assembly**, so the analyzer gains no reference and no `CS0436` from the same types arriving as both
source and reference. Confirmed by the build producing
`Abstractions/bin/Release/netstandard2.0/…Abstractions.dll`.

⚠ **How the second id gets PACKED was step 2's open question and step 3's first problem** — ✅ closed
there, by naming every packable project at each pack step. `dotnet pack` at the root packs the root
project alone, so "two ids" needed either a solution file or an explicit second pack; and
`release.yml` and `ci.yml` came from the bbpkg template, so editing them looked like drift from
Bennewitz.Ninja.Templates. It was not: both files already named the root csproj, so they were
repo-specific at that step already.

⛔ **2. A nested project's `obj\` is not excluded from the root glob.** `Abstractions\**` is now in
`DefaultItemExcludes`, and the sources are linked back explicitly with
`<Compile Include="Abstractions\Versioning\**\*.cs" />`. Without the exclusion the root project
would compile `Abstractions\obj\…AssemblyInfo.cs` as well and fail with `CS0579`.

⛔ **3. The friend-grant file is generated from every project's assembly name**, and `check` fails
when it differs from what `grants` would write. `dotnet run --file scripts/repo-conventions.cs --
grants` now writes three assemblies rather than two. `BNAQ1005` reads the grants compiled into the
assembly, so a missed regeneration fails there too.

📏 **4. `repo-conventions check` classifies the new project as role "other" and demanded net10.0 and
an `AutoVersioning` reference.** Both are now exemptions in `.github/repository.json` under
`props`:

| Rule | Reason recorded |
|---|---|
| `AutoVersioning` | The same as the other two projects: this is AutoVersioning itself, and a package cannot generate its own build |
| `TargetFramework` | **netstandard2.0 rather than the family's net10.0 — the maintainer's decision of 2026-11-19.** This package exists so a *consumer* can call `TryGetFromFile` at all, so reach is the point: netstandard2.0 covers .NET Framework 4.6.1+ and every modern .NET, while net10.0 would leave a consumer whose test project is on net8.0 still unable to call it. The sources are netstandard2.0-clean regardless, the analyzer compiling the same files |

⚠ **That TFM is effectively permanent once the id is published**, which is why it was put to the
maintainer rather than taken as an implementation detail. Multi-targeting `netstandard2.0;net10.0`
was offered and declined: it would put two `lib/` folders in a hand-written nuspec and oblige step
4's packaging test to assert both.

### Step 1, as built — the trim and the namespace

One commit, before anything moves, so that step 2's move stays a pure move.

**The namespace is `Bennewitz.Ninja.AutoVersioning`** on the files in `Versioning/`, while the rest
of the project stays in `…AutoVersioning.SourceGenerators`. The **assembly name does not change.**

⭐ **It cost no `using` directives at all, and that is a property of the name chosen rather than
luck.** `Bennewitz.Ninja.AutoVersioning` *encloses* both `…AutoVersioning.SourceGenerators` and
`…AutoVersioning.Tests`, so the compiler's walk up the enclosing namespaces resolves `BuildVersion`
from either without one. Both projects built with 0 warnings and 0 errors unchanged. A new top-level
namespace would have required a `using` in every call site.

**The trim**, decision 8:

| Member | Was | Now | Why |
|---|---|---|---|
| `DateTimeOffsetExtensions`, `GetQuarter` | `public` | `internal` | A public extension method on `DateTimeOffset` would land on **every `DateTimeOffset` in every consuming project**. One caller, `BuildVersion.cs` |
| `BuildVersion.Generate(UInt16, UInt16)` | `public` | `internal` | No caller anywhere. The relative-version algorithm stays public through `TryGetFromFile(FileInfo, int?, out BuildVersion)` |
| `FuzzyBuildVersionComparer` | `public` class | **deleted** | No caller; one mention in a comment |

⭐ **Deleting the comparer rather than making it internal was settled by evidence, which is why the
plan left the choice open.** It was the **only** thing in `Versioning/` that depended on the rest of
the generator — `FuzzyBuildVersionComparer.GetHashCode` called `Hashing/HashCodeUtility`. Kept, step
2 would have had to drag `Hashing/` into `.Abstractions` or link it there, which is outside the
plan's scope list. Deleted, `Versioning/` is self-contained and the move is exactly what the plan
describes.

⛔ **What that leaves behind, recorded rather than acted on: `Hashing/` now has no caller that
compiles.** `Hashing/AGENTS.md` named `FuzzyBuildVersionComparer.GetHashCode` as "the caller that
compiles on netstandard2.0"; the only others are `#else` branches in `Enums/` that do not compile on
this project's single target framework. Removing the directory is **not** in `plans/00002`'s scope,
and `xxHash32` is vendored with its verification notes, so that is a decision of its own rather than
a tidy-up inside this plan. Both `AGENTS.md` files now say so.

**Checked and not a problem:** `BNAQ1002` and `BNAQ1004` do not constrain the root namespace —
`BNAQ1002` is about serializer-DOM types reaching the public surface, `BNAQ1004` about a namespace
segment shadowing a referenced root such as `System`. Putting `BuildVersion` outside the assembly's
own name prefix breaks neither. This was checked **before** the edit, since a failure there would
have meant the namespace decision was unimplementable.

## `plans/00003` — a stamp carries its own zone

📋 [`plans/00003`](plans/00003-a-stamp-carries-its-own-zone.md), **approved 2026-12-02 and frozen**
(`fc78ace`, the plan alone). **All seven steps are done**; `v2026.4.1202` is released, and verified against the feed and a real install rather than from a green workflow.

### Step 7, as released — `v2026.4.1202`, and the zone proved from outside

Tag `v2026.4.1202` at `ab7f1f1`, pushed 2026-12-03 02:55Z on the maintainer's go-ahead; run
`47023647193` green in 86 seconds, every step of the `publish` job included — resolve, the
conventions check, build, test, pack, `assert-packages`, the trusted-publishing login, the push and
the GitHub release. `AnalyzerReleases.Unshipped.md` held **no `BNAV` rows**, so nothing moved into
`Shipped.md` and the release carried no heading-date obligation.

**Verified against the feed, and then against an install.** All three faces of nuget.org carried
`2026.4.1202` for both ids: the flat container, the registration index — the one the client resolves
`PackageReference` from, and the one that trailed longest last time — and the `.nupkg` itself.

⚠ **This release says nothing about how long indexing took.** The faces were checked **once, about
13 hours after the push**, not probed every 60 s as `v2026.4.1124` was. The ~9-minute flat-container
figure in `## plans/00002`'s step 7 remains the only measurement of the lag; this one only
establishes the end state.

📏 **A real install, which is the only evidence that counts.** A scratch console app outside the
repository, `TreatWarningsAsErrors`, a `NuGet.config` whose `<clear />` leaves nuget.org as the only
source and empties the fallback folders, both ids pinned `[2026.4.1202]`, restored
`--no-http-cache` (the stale-cache `NU1102` of last release). Both packages landed in the global
packages folder at restore time, so they were downloaded rather than reused:

```
CONSUMER-STAMP=[2026.4.1203.1017]
CONSUMER-BUILDRELEASE=[Version 2026.4.1203.1017 [built 2026-12-03 10:17:15 (UTC-06:00)]]
CONSUMER-ZONE=[-06:00]
CONSUMER-ZONEKNOWN=[True]
CONSUMER-COMPARER=[True]
```

⭐ **The plan's own condition was that this run happen on a machine whose offset is not zero, and
this one is `UTC-06:00` (Central Standard Time).** That is what makes the result mean anything, and
it is the direct before-and-after: the same scratch-consumer exercise against `v2026.4.1124`, on
this same machine, is recorded above as `built 2026-11-24 17:02:00 (UTC+00:00)` — six hours from the
instant it named. The published generator now stamps the offset it ran at, the published
`.Abstractions` reads it back off the built assembly, and the two sides of one build agree.

⚠ **The seconds differ between the two lines on purpose** — `BuildRelease` reads `10:17:15` and the
readback `10:17:00`, because a stamp is precise to `HHmm` and the reader has no seconds to recover.
Recorded here so a later reader does not take it for drift.

**Release notes written by hand, as the rule says.** ⚠ `--generate-notes` has now been useless **four
times**, and in the same way as last release: **one line, a compare link**, because all seven commits
since `v2026.4.1124` landed directly on `main` and it had no pull requests to list. The hand-written
body leads with the defect — a stamp recorded `MMdd` and `HHmm` and no zone, so the readback returned
`UTC+00:00` for every assembly — then the new member and the `[NotNull]` annotation that shipped with
it, what did not change, and the sharpened `BuildTimestamp` warning.

### Step 6, as built — the documents

| Document | What changed |
|---|---|
| `README.md` | The `DirectoryBuildInfo.BuildRelease` example shows `(UTC-06:00)`, a zone a real build west of UTC actually produces, rather than the `+00:00` no such build ever emits; the reading-a-stamp example loses its `version!` and names the new member |
| `Abstractions/README.md` | The same `version!` removals, the example gains the member, and a new **"The zone, and when to trust it"** section says plainly that a stamp records no zone and that the flag is how a recorded offset is told from an assumed one |
| `docs/MultiProjectBuildTimestamps.md` (⛔ **packed into the package**) | The override warning gains the consequence that matters now: on a machine that is not at UTC, a UTC timestamp no longer merely shifts the stamped digits — it labels them with a zone they were never in, and ⚠ **the flag cannot tell a consumer that a *recorded* zone was the wrong one** |
| `Build.props` | The same warning, at the point of use |
| `Abstractions/Versioning/AGENTS.md` | The narrowed arithmetic rule and two new rule rows went with the code in `e16561e`; the public-surface note naming the new member is here |
| `Syntax/AGENTS.md` | Also `e16561e`: the printable-ASCII rule now names `GetZoneToken` beside `GetBuildName` |

⭐ **The `version!` removals are the ones queued behind a release since `e2f9b18`.** They were held
because both examples were written against the published `2026.4.1124`, which carries no
`[NotNull]`, so a consumer copying a `!`-free example would have met `CS8602` under warnings as
errors. This release carries the annotation, so the `!` comes out in the same change rather than
waiting for another one.

⚠ **The agent-facing rules went in with the code rather than here, deliberately.** Leaving them a
commit behind would have left `Abstractions/Versioning/AGENTS.md` asserting that a stamp is never
decomposed through a string while the committed code read a zone out of one.

⚠ **What actually verified this step is a reviewer reading the diff, and the plan said so in
advance.** `check` conforms and `assert-packages` reports 2 packed, both declared, both READMEs
linking only absolutely — but **neither reads a word of the content**. The claim the documents have
to get right is decision 4's limit: which assemblies carry a trustworthy offset, and which do not.

### Steps 1 to 5, as built — the token, the reader, the guard and the member

`BuildDateTime` reported `+00:00` over digits that were the build machine's **local** wall clock, so
`ToUniversalTime()` was wrong by that machine's offset. ⭐ **The two halves of this package already
disagreed inside one assembly**: `AssemblyInfoGenerator.cs:157` writes `BuildVersion.ToString()`
into `DirectoryBuildInfo.BuildRelease` with the real local offset (`AssumeLocal`, line 77), which
`TryGetFromFile` then lost on readback. That framing is what made the fix small — the zone was
already known on one side.

| What | Where |
|---|---|
| The token, `(UTC±hh:mm)`, appended to the emitted assembly description | `Syntax/AssemblyInfoTemplate.GetZoneToken`, into the `Comments` version resource |
| The reader, `TryParseExact` over the `(UTC…)` group | `BuildVersion.TryReadZoneToken` |
| The year-boundary guard, arithmetic rather than a caught throw | `BuildVersion.TryGetBuildDateTime`, which now takes a `TimeSpan?` and reports whether the zone survived |
| `BuildVersion.BuildDateTimeZoneIsKnown` | **New public API** of `.Abstractions`, set on all five construction paths |

⛔ **Proven red four ways, every one of them a real failure rather than an argument:**

| Mutation | What failed |
|---|---|
| `GetZoneToken` hardcoded to `(UTC+00:00)` | The two non-UTC rows of `Description_CarriesTheBuildZoneAsATrailingUtcToken`. ⚠ The UTC row **passed** — the blind spot, visible inside the test |
| U+00A0 injected into the token | The character-set guard, naming `U+00A0 at index 573` of the generated source, so the heart's protection still covers the new field |
| The reader's token prefix changed so nothing matches | 5 of 40 `BuildVersionFromFileTests`, ⭐ **including the `+00:00` row**, which no offset comparison could catch and which fails only because of the member |
| The same, against a real packaged install | `PackagedConsumerTests`, with the defect stated in one line: *"The consumer read the zone '+00:00' back off the assembly this build produced, but the same build stamped '… (UTC-06:00)' into DirectoryBuildInfo.BuildRelease. One build, two zones."* |

⭐ **The maintainer's decision 5 was better than the plan's own recommendation, and the measurement
says so.** The plan recommended accepting that a CI-built `+00:00` stays indistinguishable from
"unknown"; the member refutes it, because a CI build records a **real** `+00:00` token while a
token-less assembly reads `false`. The flag differs where the offset cannot, which is why the
packaged-consumer assertion is red without the fix on `ubuntu-latest` as well as locally.

### Drift from the plan, such as it is

- ⚠ **The reader finds the `(UTC…)` group anywhere in `Comments`, not only strictly trailing.** The
  plan's word was "trailing"; its stated *reason* for a group over "the last whitespace-delimited
  field" was that a group "stays findable" if anything is ever appended. Requiring it to be last
  would have thrown that away, so the reasoning won over the adjective. It still reads everything
  the plan specifies.
- `Formats` gained `ZoneOffset`, `ZoneTokenPrefix` and `ZoneTokenSuffix`, and
  `GetDateTimeAndTimeZone` now uses the first of them — so `BuildTime` and the token share one
  definition of the format rather than two spellings of it.
- `TryGetFromFile`'s pre-validation passes **no** offset, deliberately: it asks only whether the
  parts are a stamp, and a recorded offset can never change that answer, the constructor dropping a
  zone it cannot apply rather than rejecting the stamp. So the two calls cannot disagree.

### What the plan's own review cost, and bought

Four adversarial rounds. The last two found defects **only by measuring**, which is the part worth
keeping: `ParseExact("zzz")` throws `FormatException` for every string that is not an offset, so the
plan as drafted would have put a throw back into a public `Try` over an arbitrary file; two of three
named guards were unreachable (`zzz` rejects `±15:00` itself and cannot express a sub-minute offset);
the year-boundary throw is **direction-dependent**, and the reachable half is year 1 going east via
the relative overload's `minorVersion + yearOfFirstVersion + 1`; and `TimeSpan.Parse("+06:00")`
throws while `TimeSpan.Parse("-06:00")` succeeds, so the obvious wrong parse is half-working and
would pass a suite written west of UTC.

⛔ **One carrier was mispriced as free and nearly shipped.** `LegalTrademarks` is empty in every
consumer, but `GenerateAssemblyTrademarkAttribute` **is** a real SDK property, so the suppression row
it needed would have silently replaced the trademark of any consumer who set `$(Trademark)`.
Confirmed in 10.0.404's `Microsoft.NET.GenerateAssemblyInfo.targets`.

**Checked and not a problem:** `FuzzyBuildVersionComparer` reads `Version` parts only and never
touches `BuildDateTime`, so the new member leaves the published comparer untouched — asserted in
`ARecordedUtcZoneIsNotEqualToAnAssumedOne` rather than argued. No existing test asserted the
record's own equality, so adding a field broke nothing: every `Equals` in the suite is the
comparer's. And `AnalyzerReleases.Unshipped.md` holds only its header comments, so the release
checklist's row move does not apply and the tag date carries no obligation from it.

## Two unguarded invariants, measured and closed — 2026-12-03

✅ **Closed the two `AGENTS.md` invariants whose "Guarded by" column read *Nothing automated* and
could be guarded at all.** 129 tests → 133. ⛔ **But the headline is what the measurement found on
the way**, which was not the missing guard: `FixtureConsumer` never read the consumer build's exit
code, so tests could and did pass against a consumer build that failed to compile.

### What was measured, and why that way

The invariant at issue — *every attribute `AssemblyInfoTemplate` emits that the SDK also generates
is suppressed in `Build.targets`* — fails as `CS0579` **in the consumer's compilation**, never in
ours. So it was tested the only honest way: by mutation. `AssemblyInfoSyntaxFactory` already carries
a finished `Manifest.Title` builder that the template does not call, and `AssemblyTitle` is one the
SDK generates by default, so wiring it into `GetAttributeList` is both the most natural future change
to that file and a guaranteed break. ⭐ **Three things fell out, and only the first was expected.**

| Finding | Measured |
|---|---|
| The mutation breaks every consumer | `error CS0579: Duplicate 'AssemblyTitle' attribute`, `CoreCompile` **FAILED**, in `Core.csproj` of the fixture |
| ⛔ **Tests passed against that failed build** | `StampValidationTests.AWellFormedStamp_ReportsNothing` passed, and so did **all fourteen** `AssemblyInfoTemplateTests` |
| The suite as a whole did notice | **7 of 129** went red — so the invariant was *not* unguarded, and the `AGENTS.md` row was wrong |
| ⚠ But it could not say why | The seven failures read "Leaf and the two projects it references should each reach a decision. Decided: `Core.csproj`" and "The fixture build produced no `Leaf.dll`". **Not one named `CS0579`, the attribute, or the template** |

⛔ **The cause: `Run` returned the log and never looked at `process.ExitCode`.** Every `FIXTURE-*`
value these tests parse is written by a target with `BeforeTargets="CoreCompile"` — *before* the
compiler runs — so a build that dies in `CoreCompile` still emits every string the assertions look
for, and `ReadReportedValue` finds its value in a log from a build that produced no assembly.

⭐ **The sharpest edge is the inner loop this repository recommends.** `Tests/AGENTS.md` tells a
maintainer to narrow a run with `--filter`, because the suite takes minutes. A filtered run of either
blind test is **green while CI is red** — which is the worst shape a test can have, since it is
consulted precisely when someone is iterating.

### What landed

| Change | Effect |
|---|---|
| `FixtureConsumer.Run` / `Build` assert exit code 0, via a private `Invoke` | A consumer build that fails now fails the test, with the log's `error` lines and the command in the message |
| `BuildExpectingFailure`, used by the two `StampValidationTests` cases that must fail | `BNAV05` is `DiagnosticSeverity.Error` and the `Build.props` reporter is an `<Error>`, so those two builds *must* come back non-zero. Naming it keeps them distinguishable from a blind test |
| `Contract/ShippedMSBuildFilesTests`, four tests | Both file contracts, both directions, in **under a second** |

The new tests read the **generated syntax tree**, not the template's source, so what is checked is the
emitted result rather than a restatement of how it was built. `AssemblyMetadata` is allowlisted with
its reason: it is `AllowMultiple = true`, so it cannot collide.

### Every new guard proven red by mutation

⚠ **A guard that has never failed is a guess.** Each was driven red deliberately, and the message
it produced is the point — compare any of these with "Decided: `Core.csproj`" above.

| Mutation | Result |
|---|---|
| `.Title(product)` in `GetAttributeList` | `AWellFormedStamp_ReportsNothing` now **fails**, naming `AutoVersionedAssemblyInfo.g.cs(13,12): error CS0579: Duplicate 'AssemblyTitle' attribute` and the command |
| the same | `Every_emitted_attribute_is_suppressed_in_the_shipped_targets` fails in **112 ms**: "add `<GenerateAssemblyTitleAttribute>false</GenerateAssemblyTitleAttribute>` to Build.targets in this same change" |
| `<GenerateAssemblyTitleAttribute>false</...>` with nothing emitting it | `Nothing_is_suppressed_that_the_generator_does_not_emit` fails in **28 ms** |
| `CompilerVisibleProperty Include="NobodyReadsThis"` | `Every_compiler_visible_property_is_read_by_the_generator` fails in **26 ms** |
| `CopyrightHolder` removed from `Build.props` | `Every_property_the_generator_reads_is_compiler_visible` fails in **2 ms**: the generator "will read it as absent and take its default, in silence, in every consumer" |

⚠ **One direction could not be driven red, and the reason is a guard that already existed.**
Demoting `BNAV05` to a warning — the way `BuildExpectingFailure`'s own assertion would be reached —
does not compile: `RS2001` refuses a severity change without a release-tracking row. So that half is a
**backstop over release tracking, not the primary guard**, and is recorded as such rather than
claimed.

### The trap this leaves behind, deliberately

⚠ **`AssemblyInfoSyntaxFactory` carries five finished builders the template never calls** —
`Title`, `Trademark`, `DefaultAlias`, `Culture`, `Flags`. They are not dead weight to be removed on
sight; they are the factory's surface. But `AssemblyTitle` is SDK-generated, so calling that one is a
one-line change that breaks every consumer, and `Syntax/AGENTS.md` now says so at the point of use.

### The property pairing had no expensive half at all

⛔ **This is the one that justified the work even though nothing is wrong today** (verified: 8
declared, 8 read, matching exactly). A `CompilerVisibleProperty` that stops matching the generator's
`build_property.*` key produces **no error anywhere**: `TryGetValue` returns false, the generator
takes its default — the clock for a timestamp, `"Release"` for a configuration, `null` for a company
— and the consumer ships a value nobody chose. No build fails, so no fixture build can catch it. The
contract test is the only thing that can.

✅ **No release follows.** Nothing the package ships changed: `Build.props` and `Build.targets` are
byte-identical to `v2026.4.1202`'s, and the work is confined to `Tests/` and three `AGENTS.md` files.
The release held on 2026-12-03 for `docs/MultiProjectBuildTimestamps.md` is unaffected.

## Open

### Consumer reports `BAUTOVERSIONING` "not configured" errors, seen only in CI

Not reproduced. Left open pending logs from the reporting repo.

**Ruled out** — do not re-investigate these without new evidence:

| Hypothesis | Result |
|---|---|
| Multi-project / solution build triggers it | Three-project solution, clean `obj`, builds clean |
| The reporter's exact 3-level `Directory.Build.props` chain | Reproduced verbatim (L1 root + L2 scoped + L3 with the `GetPathOfFileAbove` import); builds clean |
| Trailing `..\` backslash in an L3 import breaks on Linux | Tested on Linux via WSL; MSBuild normalises it, chain resolves |
| Platform difference generally | Windows and Linux both clean across all three levels |
| `GenerateAssemblyInfo=false` breaking their `InternalsVisibleTo` | Their attribute comes from a `<Compile Include>`'d `.cs` file, which that property cannot affect; verified present |

**The deduction that narrows it:** a broken props chain produces *silence*, not errors. If a
`Directory.Build.props` fails to chain upward, the project also loses the `PackageReference`, so the
analyzer never loads and emits nothing. For `BAUTOVERSIONING02/03` to fire, a project must have all
of: the analyzer, **and** `GenerateAutoVersionedAssemblyInfo=true`, **but** empty
`AssemblyCompany`/`AssemblyProduct`. Since those three are set in the same `PropertyGroup` in the
reporting repo's root file, they cannot arrive separately by inheritance — so something downstream
clears them, or supplies the flag by a different route.

**Diagnostic** — evaluates the chain without building:

```bash
dotnet msbuild <project>.csproj -getProperty:GenerateAutoVersionedAssemblyInfo -getProperty:AssemblyCompany -getProperty:AssemblyProduct
```

Flag `true` with empty company/product is the culprit signature. All three empty means the chain
broke, which contradicts seeing diagnostics at all and would itself be informative.

**Diagnostic IDs matter in the logs.** `TreatWarningsAsErrors` in the reporting repo promotes
`BAUTOVERSIONING00`/`04` from warnings to hard errors, which looks identical to a real failure.
`00`/`04` means the flag never arrived; `02`/`03` means it arrived but company/product did not.

⚠ **Those ids are historical: no supported release emits them.** The rename shipped in
`2026.3.928`, and every release since — `2026.4.1031`, `2026.4.1116`, `2026.4.1124`,
`2026.4.1202` — emits `BNAV0n`, with `AnalyzerReleases.Shipped.md` carrying the mapping row
for row. **So fresh logs from the reporting repo will read `BNAV02`/`BNAV03`, not
`BAUTOVERSIONING02`/`03`.** The signals are unchanged and keep their numbers, so read them that
way: `00`/`04` means the flag never arrived, `02`/`03` that it arrived while company and product
did not.

⭐ **Logs still carrying the old prefix date the report to `2026.3.916` or earlier**, the last
release that emitted it — which is itself evidence worth having, since everything from the
Debug day-hold and `BNAV05` (`2026.4.1116`) onward postdates it.

### `BuildVersion.TryGetFromFile` is correct but unreachable by consumers

✅ **Closed in code 2026-11-19, and closed for consumers at `plans/00002` step 7's release.**
`Bennewitz.Ninja.AutoVersioning.Abstractions` ships `lib/netstandard2.0`, and
`PackagedConsumerTests` proves a consumer restoring the `.nupkg` can call `TryGetFromFile`. The
section below is the finding as it stood, kept for the reasoning that chose the route; the live
state is `## plans/00002` above.

The intent is for consumers to call it from their own tests to read the stamp back off a built
binary. They cannot. `Package.nuspec` ships the assembly to `analyzers\dotnet\cs` only, with
`developmentDependency: true` and `IncludeBuildOutput=false`, so the compiler loads it and it never
enters the consumer's reference set. There is no `lib/`. Confirmed by search: nothing outside this
repo calls `TryGetFromFile` or references `Bennewitz.Ninja.AutoVersioning.SourceGenerators`.

**Decided 2026-11-16, by the maintainer: a separate `.Abstractions` package**, the first row below.
`plans/00001` scopes it out deliberately, fixing only what `TryGetFromFile` computes, not what
reaches a consumer.

📋 **[`plans/00002`](plans/00002-tryget-from-file-reaches-a-consumer.md) is the plan**, written
2026-11-16, **approved 2026-11-17 and frozen**. Its four draft questions were all settled with
evidence before approval — the public surface trimmed (decision 8), AssemblyQuality pinned to the
generator (decision 9), `Pack.ps1` naming both ids, and a README of its own (decision 12). Steps 0
to 5 are done; what remains is the preflight dispatch and the release.

⛔ **One correction to carry into that plan.** The preference list below used to say the
`.Abstractions` option needs "its own nuget.org trusted-publishing policy". It does not, and acting
on that would break the release: nuget.org mints **one API key per token exchange, scoped to one
matching policy**, so two policies matching this owner, repository and workflow would publish the
first id permanently and reject the rest `403` in the same `dotnet nuget push`. A second id needs
the **existing** policy's Glob Patterns widened to cover it — the field is plural for this reason —
plus a row in `packages.push`, which `scripts/assert-packages.cs` then requires and
`scripts/release-target.cs` resolves.

The correctness fix landed without closing this deliberately. Three ways to close it, in preference
order:

| Option | Trade-off |
|---|---|
| **A separate `.Abstractions` package with a real `lib/netstandard2.0` — chosen** | Cleanest. Keeps the analyzer a pure `developmentDependency` and ships no Roslyn. Most work. Needs the one policy's glob widened and a `packages.push` row, not a policy of its own |
| Add `lib\netstandard2.0` to this package | One nuspec line, but publishes the whole generator assembly as a runtime reference, exposing Roslyn-dependent types that fail at runtime because `SuppressDependenciesWhenPacking` strips the dependency |
| Document a `HintPath` straight at the analyzer DLL | No packaging change, but the path carries the version number and it is not a supported reference model |

## Constraints worth keeping

- **The diagnostic ids are `BNAV00`–`05`, and the prefix does not change again.** The family scheme
  is `BN` + the product's initials with the rule number kept — `BNAQ`, `BNXQ`, `BNCQ` — four letters
  because an analyzer's id shares one flat namespace with every analyzer a project loads, where a
  two-letter prefix collides and a seventeen-letter one helps nobody. The scheme and its reasoning
  are Bennewitz.Ninja.AssemblyQuality's `## Decisions`, which is the family's source for rule ids;
  neither `docs/repository-conventions.md` nor `scripts/repo-conventions.cs` says anything about
  them. `BAUTOVERSIONING00`–`04` shipped up to `2026.3.916`; `BNAV00`–`04` from `2026.3.928`, with
  the numbers unchanged. That rename is the family's **second** exception to "a prefix never changes
  once one id in it has shipped", and a far larger one than the first — AssemblyQuality took `AQ` →
  `BNAQ` with one published version used only as a test dependency, against nine public versions
  here. The maintainer took it knowingly on 2026-09-28: nothing consumes the ids by name, and
  `TreatWarningsAsErrors`, the only consumer behaviour that depends on these diagnostics, does not
  name ids. Take a new number next time, never a new prefix.
- **The history has two roots, and `v2026.2.429` sits on the abandoned one.** `326b1f6` ("Initial
  commit", 2026-04-29) is parentless, and everything `main` reaches starts there; the earlier root
  `d257c5e` carries the lineage the `v2026.2.429` tag points into, which is *not* an ancestor of
  `main`. So `git tag --contains <commit>` omits `v2026.2.429` for anything on `main`, and
  `git log --follow` reports files added at `326b1f6` that existed before it. Archaeology across that
  boundary has to read the tagged trees directly — `git show <tag>:<path>` — which is how the
  `AnalyzerReleases` rollover established that `BAUTOVERSIONING00`–`03` shipped in `2026.2.429` and
  `04` in `2026.2.521`. The nine tags do all correspond to published nuget.org versions.
- **SDK attribute suppressions belong in `Build.targets`, never `Build.props`.** A `.props` is
  imported before the consuming project body, so gating on `GenerateAutoVersionedAssemblyInfo` there
  fails for projects that enable the generator in their own `.csproj` — symptom is seven `CS0579`
  duplicate attribute errors plus an empty `BuildTimestamp`. `BuildTimestamp` and the `AutoVersion`
  derivation must stay in `Build.props` and stay ungated, so they remain reachable from the project
  body for `$(AutoPackageVersion)`.
- **The analyzer ships as a single self-contained DLL.** The nuspec packs one assembly and
  `SuppressDependenciesWhenPacking` strips dependencies, so any NuGet reference the generator code
  actually uses would be absent at runtime in consuming projects. This is why `xxHash32` is vendored
  rather than taken from `System.IO.Hashing`, which drags `System.Buffers` and `System.Memory` on
  netstandard2.0.
- **`BannedSymbols.txt` entries need full documentation-comment IDs.** Parameterless methods omit
  the parens, generic method arity takes a double backtick, and generic methods require the
  `~ReturnType` suffix. Derive them from Roslyn's `DocumentationCommentId` rather than by hand; a
  malformed entry matches nothing and fails silently.
- **`Versioning/BuildVersion.cs` and the MSBuild version derivation in `Build.props` are two
  expressions of the same CalVer algorithm** and must not drift.
- **The generator emits printable ASCII (U+0020 to U+007E) plus exactly one deliberate exception,
  U+2665.** The build name is `Built with ♥ {commitHash}`, or `Built with ♥` when no hash was
  supplied; the heart is branding, not corruption. Measured on a real consumer build, it is stored
  as UTF-16 in the Win32 `ProductVersion` resource and round-trips intact, with
  `FileVersionInfo.GetVersionInfo(...).ProductVersion` comparing byte-identical to the runtime
  `AssemblyInformationalVersion` attribute — so a consumer seeing those two disagree is looking at a
  different cause. `AssemblyInfoTemplateTests` allowlists ASCII plus U+2665 and pins the exact text,
  so any *other* character above U+007E fails the build. Two things that look like causes and are
  not: the `AddSource` calls already pass `Encoding.UTF8`, and the source files are UTF-8 without a
  BOM, which Roslyn reads correctly.
- **`BuildVersion` must never consult the ambient culture.** `GetBuildInfo` derives the Build and
  Revision version parts from `ToString("MMdd")`/`ToString("HHmm")`, which pick the *culture's
  calendar*. Measured before the fix: a 29 April timestamp produced `2026.2.1112.845` under `ar-SA`
  (Umm al-Qura) and `2026.2.209.845` under `fa-IR` (Solar Hijri) — a wrong `AssemblyVersion` and
  `AssemblyFileVersion`, not merely a cosmetic string, and a locale with non-Latin digits would have
  thrown in `Convert.ToUInt16`. The rendered build time is invariant for the same reason, since it is
  interpolated raw into `DirectoryBuildInfo.BuildRelease`, where a locale-supplied quote would break
  the generated source. `BuildVersionTests` runs every assertion under de-DE, th-TH, ar-SA, fa-IR and
  ja-JP and asserts the invariant result, so it stays correct whatever a given ICU version decides
  those cultures mean.
- **The test project needs the `test.runner` opt-in in `global.json`, and `dotnet test` must not be
  passed `--nologo`.** MSTest 4.x runs on Microsoft.Testing.Platform; the .NET 10 SDK refuses to
  drive MTP through the legacy VSTest target, and `dotnet test` forwards unrecognised flags to the
  test host, which rejects them and reports zero tests run with exit code 5 rather than failing
  loudly. Removing `global.json` reinstates the VSTest error.
- **The CalVer stamp is packed into integers, so decompose it arithmetically, never through a
  string.** `MMdd` and `HHmm` lose their leading zero once stored as `Version` parts: 08:45 is
  stamped as `0845` and read back as `845`. `TryGetFromFile` used to feed that to
  `DateTime.TryParseExact` against the four-character `"HHmm"` format and discard the returned
  `bool`, so **every build between 01:00 and 09:59 silently read back as midnight** — on any
  machine, not just an exotic locale. The same round-trip let the ambient culture pick the digits,
  and an out-of-range value reached the `DateTimeOffset` constructor and threw
  `ArgumentOutOfRangeException` straight out of a `Try` method (month 13, 30 February). It is now
  `buildNumber / 100` and `buildNumber % 100` with explicit range validation, and
  `TryGetFromFile` validates before constructing so an unrecognised version returns false rather
  than throwing. `BuildVersionFromFileTests` emits real assemblies carrying chosen file versions —
  `Compilation.Emit(path)` writes no Win32 version resource, so the probe must call
  `CreateDefaultWin32Resources` and use the stream overload, or `FileVersionInfo` reads nothing.
- **The generator's `.csproj` sits at the repository root**, so its default `**/*.cs` glob would
  compile `Tests/` into the netstandard2.0 analyzer assembly. `DefaultItemExcludes` holds it back.
  Keeping the test project in a subdirectory also leaves `dotnet build` at the root unambiguous,
  which is what both workflows invoke.
