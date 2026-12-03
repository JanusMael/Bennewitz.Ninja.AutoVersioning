# AGENTS.md — Bennewitz.Ninja.AutoVersioning

> For anyone changing this repository, human or agent. The invariants a change must not break, the
> commands, and the checklists for recurring work. Each top-level directory has an `AGENTS.md` of
> its own. Work state is [`PROGRESS.md`](PROGRESS.md). The family's conventions are prescribed in
> [`docs/repository-conventions.md`](https://github.com/JanusMael/Bennewitz.Ninja.Templates/blob/main/docs/repository-conventions.md)
> in Bennewitz.Ninja.Templates.

## What this repository is

The NuGet package `Bennewitz.Ninja.AutoVersioning`: a Roslyn incremental source generator,
`AssemblyInfoGenerator`, that stamps a consumer's assembly attributes with a CalVer version
(`YEAR.QUARTER.MMdd.HHmm`) and emits `DirectoryBuildInfo.BuildRelease`. It ships as a single
netstandard2.0 analyzer assembly plus two MSBuild files NuGet imports into the consuming project.
[`README.md`](README.md) is the consumer's documentation and, packed, the nuget.org description;
the constraints learned the hard way are in `PROGRESS.md` under "Constraints worth keeping".

This repository was not generated from the `bbpkg` template. The project sits at the root and the
layout is flat: one top-level directory per group of generator source.

## Layout

| Path | What it holds |
|---|---|
| `Bennewitz.Ninja.AutoVersioning.csproj` | The generator project: netstandard2.0, `IsRoslynComponent`, assembly `Bennewitz.Ninja.AutoVersioning.SourceGenerators`, packed through `Package.nuspec` |
| `AssemblyInfoGenerator.cs` | The `IIncrementalGenerator`: reads `build_property.*`, reports `BNAV00`–`05`, adds `AutoVersionedAssemblyInfo.g.cs` and `DirectoryBuildInfo.g.cs` |
| `Build.props` | Shipped to consumers as `Bennewitz.Ninja.AutoVersioning.props`: the `CompilerVisibleProperty` items, `BuildTimestamp`, `AutoVersion` / `AutoPackageVersion`, and the setup-reminder target. Not imported by this repository's own build |
| `Build.targets` | Shipped as `Bennewitz.Ninja.AutoVersioning.targets`: turns off the SDK attributes the generator emits |
| `Package.nuspec` | What the package contains, file by file |
| `Pack.ps1` | Interactive local build and pack of Debug and Release into `packages/`. ⛔ Names **each** packable project; there is no solution file and so no glob to inherit |
| `packages.push`, `packages.local` | The package ids `release.yml` publishes, by name, and the ids that pack but must never be published. `scripts/assert-packages.cs` fails CI and the release on a packed id in neither |
| `BannedSymbols.txt` | Roslyn APIs banned by `RS0030`; see `Syntax/AGENTS.md` |
| `AnalyzerReleases.Shipped.md`, `AnalyzerReleases.Unshipped.md` | Analyzer release tracking for the `BNAV` diagnostics, and the `BAUTOVERSIONING` ids they were renamed from |
| `Directory.Build.props.template`, `Build.ps1.template`, `Build.sh.template` | Files for consumers to copy, packed at the package root. The README links each on GitHub, since nuget.org resolves no relative link |
| `Directory.Build.targets` | Links the friend-grant files into every project. Not to be confused with `Build.targets`, which consumers get |
| `AssemblyInfo.InternalsVisibleTo.cs`, `AssemblyInfo.InternalsVisibleTo.External.cs` | The family's solution-wide friend grants: the first written by `repo-conventions.cs grants`, the second for grants to other repositories, by hand |
| `global.json` | Opts `dotnet test` into Microsoft.Testing.Platform |
| `Abstractions/` | The second project, `Bennewitz.Ninja.AutoVersioning.Abstractions`: netstandard2.0, and the `lib\` that lets a consumer call `BuildVersion.TryGetFromFile`. Holds `Versioning/` (the CalVer algorithm, and `FuzzyBuildVersionComparer`, which is **public API**) `Hashing/` (`HashCodeUtility` and a vendored `xxHash32`, both **`internal`**) and `Compatibility/` (an `internal` `NotNullAttribute`, netstandard2.0 having none), whose ⛔ **`namespace Bennewitz.Ninja.AutoVersioning` is unlike the rest of this repository** (`plans/00002` decision 11 — `Compatibility/` excepted, since a BCL shim must carry the BCL's namespace). ⛔ The generator **links all three directories' sources** rather than referencing the project, and the test project must never reference it |
| `Syntax/` | The Roslyn syntax builders behind `AssemblyInfoTemplate` |
| `Enums/` | Reflection helpers over enum types, used by `AssemblyInfoSyntaxFactory.Identity.Flags` |
| `Tests/` | `Bennewitz.Ninja.AutoVersioning.Tests`, MSTest on Microsoft.Testing.Platform |
| `scripts/` | `repo-conventions.cs`, a copy of the family's conventions check |
| `docs/` | `MultiProjectBuildTimestamps.md`, packed into the package |
| `Harnesses/` | Measurement harnesses, run by hand when a claim needs a number: `StampSpread/` measures how far apart `BuildTimestamp` lands across a build, by project count, graph shape, source weight and build mode, and backs the tables in `docs/MultiProjectBuildTimestamps.md`. ⚠ **Not tests and not in CI** — they measure wall time, so a gate over them would be flaky by construction. Not packed |
| `plans/` | Numbered plans, `NNNNN-slug.md`. A draft is edited in place; an approved one is committed on its own and never edited again, drift going to `PROGRESS.md`. Not packed |
| `.github/` | CI, the release workflow, and `repository.json` |

## Invariants

| Invariant | Failure if broken | Guarded by |
|---|---|---|
| The project sits at the root, so its default `**/*.cs` glob would compile every C# file beneath it. `DefaultItemExcludes` keeps `Tests\**`, `scripts\**`, `Abstractions\**`, `Harnesses\**` and the root friend-grant files, which `Directory.Build.targets` links in, out. A new top-level directory holding C# that is not generator source is added there — ⛔ **and so is one that GENERATES C#, which is why `Harnesses\**` is there although it holds none: a harness writes consumer solutions, and a fixture left under the repository would arrive in this glob with its projects' sources and their `obj\` directories** | Test sources compile into the netstandard2.0 analyzer and fail it; a file-based app's `#!` line fails the build with `CS9314`; a grant file is compiled twice; **a nested project's `obj\` is not excluded automatically, so its generated assembly-attribute file would be compiled here too and fail with `CS0579`** | `DefaultItemExcludes` in `Bennewitz.Ninja.AutoVersioning.csproj`; CI's `build` job |
| ⛔ **The generator LINKS `Abstractions\Versioning\**\*.cs`, `Abstractions\Hashing\**\*.cs` and `Abstractions\Compatibility\**\*.cs`; it never references the `.Abstractions` project, and the test project never references it either** | A reference would make the analyzer carry a dependency, which a consumer's compiler cannot supply, and `CS0436` where the same types arrive from source and a reference. In the test project it is `CS0433`, `BuildVersion` existing in two referenced assemblies. `plans/00002` decisions 4 and 10 | The three `<Compile Include>` items in the root csproj; `Abstractions/AGENTS.md`; nothing automated |
| ⚠ **A test may not name `System.Diagnostics.CodeAnalysis.NotNullAttribute`** — match it by full name instead | netstandard2.0 has none, so `Abstractions\Compatibility\` declares an `internal` one that the generator links and therefore exports to its friends; the test project targets net10.0, where the BCL has its own. `typeof(NotNullAttribute)` there is **`CS0433`**, measured. The maintainer accepted this on 2026-11-30: a loud compile error over `#if` in the CalVer reference implementation | `BuildVersionFromFileTests.TryGetFromFile_PromisesItsOutParameterIsNeverNull`, which matches by name and says why |
| ⚠ **While the nuget.org policy matches ids by the wildcard `Bennewitz.Ninja.AutoVersioning*`, `packages.local` must stay empty** | That wildcard matches a private id too, so the next release would publish one permanently — what `packages.local` exists to prevent. Nothing here can read the policy | `PackagingTests.While_the_policy_is_a_wildcard_no_id_is_private`; the comment in `packages.local` |
| ⛔ **There is no solution file, and CI builds the root project and the test project by path.** `.Abstractions` is compiled only because the root csproj carries a `ProjectReference` to it with `ReferenceOutputAssembly="false"` | Remove that and nothing in CI ever compiles the second project; it would break silently while every check stayed green | The `ProjectReference` and its comment in the root csproj |
| The package carries one assembly, in `analyzers\dotnet\cs`, and no dependencies (`IncludeBuildOutput` false, `SuppressDependenciesWhenPacking`). Code on the generator's path uses only what the compiler host supplies: Roslyn and the BCL | A type from a NuGet dependency is missing in the consumer's compiler, and the generator fails there, never here | `Package.nuspec`; nothing automated |
| The SDK attribute suppressions stay in `Build.targets`; `BuildTimestamp` and the `AutoVersion` derivation stay in `Build.props`, ungated | A consumer enabling the generator in its own `.csproj` gets `CS0579` duplicate attributes and an empty `BuildTimestamp` | Comments in both files; `StampValidationTests.WithTheGeneratorDisabled_OnlyMSBuildReports` covers the ungated case |
| Every attribute `AssemblyInfoTemplate` emits that the SDK also generates has its `GenerateAssembly*Attribute` set to false in `Build.targets`, and nothing is suppressed that the generator does not emit | `CS0579` in every consumer; or, the other way, the consumer silently loses an SDK attribute and gets nothing in its place | `Contract/ShippedMSBuildFilesTests`, both directions, which also names the fix; and the `Incremental/` fixture builds, which now fail on the real `CS0579` |
| Each `CompilerVisibleProperty` in `Build.props` matches a `build_property.*` key read in `AssemblyInfoGenerator.Initialize` | The generator reads the property as absent, silently | `Contract/ShippedMSBuildFilesTests`, both directions. ⛔ **Nothing else can:** this failure produces no error anywhere — the generator takes its default and the consumer is stamped with a value nobody chose |
| ⛔ **`FixtureConsumer` asserts every consumer build's exit code**, through `Build` / `Run` (must succeed) or `BuildExpectingFailure` (must fail) | Every `FIXTURE-*` value the tests read is reported `BeforeTargets="CoreCompile"`, so a consumer build that dies in `CoreCompile` still writes every string they assert on and the test passes. Measured 2026-12-03 | `FixtureConsumer.Invoke`, and the two `StampValidationTests` cases that opt out by name |
| `Build.props` and `Build.targets` are packed under the package id, into both `build\` and `buildMultiTargeting\` | NuGet never imports them, or a multi-targeting consumer misses them, and the generator reports `BNAV00` although enabled | `Package.nuspec` |
| The `AutoVersion` derivation in `Build.props` computes what `BuildVersion.CalculateAbsoluteVersion`, `GetQuarter` and `GetBuildInfo` compute | A package's version disagrees with the assembly stamped inside it | `VersionDerivationTests`, which compares the two over a table of stamps and once end to end against a built assembly's `AssemblyFileVersion`; the warning in `Build.props` |
| A **Debug** build holds `BuildTimestamp` to its day, and every other configuration takes one per build. An empty `Configuration` counts as Debug, because the package props are imported before `Microsoft.NET.Sdk.props` applies the default | Every consumer recompiles every project on every build, the stamp being a `CoreCompile` input and a recompiled project a new reference assembly; or Release ships a version that is not the moment it was built | `IncrementalBuildTests`, which builds a four-project consumer and counts MSBuild's own `CoreCompile` decisions |
| A `BuildTimestamp` that is set and does not parse is **reported, never replaced in silence**, and the two reporters stay apart: `BNAV05` where the generator runs, the `Build.props` target where it does not, and neither message names the other's id | The consumer asked for a stamp and got the clock, while MSBuild derived a version from the same bad value — one input, two versions, and a package that disagrees with its own assembly | `StampValidationTests`; `RS2000`/`RS2001` for the release-tracking row |
| Every `DiagnosticDescriptor` id in `AssemblyInfoGenerator` has a row in `AnalyzerReleases.Shipped.md` or `AnalyzerReleases.Unshipped.md` | Release tracking loses the rule's history | `RS2000` / `RS2001` from Microsoft.CodeAnalysis.Analyzers, reading the `AdditionalFiles` in the csproj |
| Consumer files keep their `.template` suffix and stay in `Package.nuspec` | As `Directory.Build.props`, MSBuild would import it into this repository's own build | `Package.nuspec` |
| The packed `README.md` links only absolutely | It is the package's page on nuget.org, where a relative link resolves against nuget.org and goes nowhere | `scripts/assert-packages.cs` in CI's `build` job and before the push in `release.yml` |
| `release.yml` pushes the ids `scripts/release-target.cs` resolves from `packages.push`, by name, never a `*.nupkg` glob, and every id `dotnet pack` produces is in `packages.push` or `packages.local` | A glob publishes whatever pack produced, and a nuget.org version is permanent | `PackagingTests`; `scripts/assert-packages.cs` in CI's `build` job and before the push in `release.yml` |
| ⛔ **Every packable project is NAMED at each pack step — `ci.yml`, `release.yml`, `Pack.ps1` — because there is no solution file.** Adding an id to `packages.push` means adding its pack line to all three | A bare `dotnet pack` binds to the root project alone, so the id never packs. In `release.yml` the push then fails on a missing file **after the first id has published permanently** | `scripts/assert-packages.cs`, which compares packed to declared; the comment at each pack step |
| ⚠ **A package carrying no README passes `assert-packages` silently** — its absolute-link check is guarded by `r.Readme is not null` | A blank page on nuget.org, and a green run | `PackagingTests.The_abstractions_package_carries_a_lib_and_a_readme` |
| The version is the tag, `vYYYY.Q.MMDD`, three parts with the quarter of its date | The package and the tag disagree, or a version sorts where nobody meant it to; a published version can never be replaced | `scripts/release-target.cs resolve`, the first step of `release.yml`, before anything is built |
| A release's version is never below the newest nuget.org lists for one of its ids, unless nuget.org already lists it (a re-run, whose push is skipped) | nuget.org takes the lower version without a word, and it is permanent | `scripts/release-target.cs resolve`, which reads nuget.org's flat container and refuses when it cannot |
| The compiled generator passes AssemblyQuality's BNAQ1001, BNAQ1002, BNAQ1004 and BNAQ1005 | A consumer's compiler loads the compiled shape, which a source analyser does not see | `Tests/…/Architecture/AssemblyQualityTests.cs` |
| `README.md`, `Directory.Build.props.template` and the `BNAV04` message describe the same setup | A consumer follows one and gets another | Nothing automated |

## Commands

```bash
dotnet build -c Release --nologo
dotnet test Tests/Bennewitz.Ninja.AutoVersioning.Tests/Bennewitz.Ninja.AutoVersioning.Tests.csproj -c Release
dotnet pack -c Release --no-build --nologo -p:Version=<version> --output ./packages/Release
dotnet run --file scripts/assert-packages.cs -- ./packages/Release
dotnet run --file scripts/release-target.cs -- resolve --event push --ref v<version>
dotnet run --file scripts/repo-conventions.cs -- check
```

- These are the steps `ci.yml` and `release.yml` run. Spell the property `-p:Version`: Git Bash on
  Windows rewrites `/p:Version` into a path.
- `dotnet test` must not be passed `--nologo`: Microsoft.Testing.Platform rejects it and reports
  zero tests run.
- A script run from this root passes `--file`; without it, `dotnet run` binds to the root project.
- `pwsh -NoProfile -File Pack.ps1` prompts for a version and packs Debug and Release locally.

## Checklists

**Releasing:** CI green on the commit to release. **One release per calendar day**, and the version
is the date: a package version is the three-part `YYYY.Q.MMDD`, so a same-day second release has
nowhere to go. A four-part tag is not the answer — that segment already means `HHmm` in
`AutoVersion`, so `2026.4.1116.1` reads as that day at 00:01. Decided family-wide through
Bennewitz.Ninja.Templates. Move the rows of `AnalyzerReleases.Unshipped.md` into
`AnalyzerReleases.Shipped.md` under `## Release <version>`. ⚠ **That heading is the tag's date, so
moving the rows commits you to tagging that day** — tag later and the heading must be corrected with
it. Tag `vYYYY.Q.MMDD` and push;
`release.yml` resolves the tag through `scripts/release-target.cs`, which refuses any other shape or
a quarter that is not the date's, and pushes exactly the ids in `packages.push`. A dispatch with
`version` blank is a dry run: it logs in and lists those ids. A version on nuget.org can never be
replaced, so tag only with the maintainer's go-ahead. Then confirm the version on nuget.org, not
only a green run. The runbook is `docs/publishing.md`.

**Adding a diagnostic:** a `DiagnosticDescriptor` in `AssemblyInfoGenerator.cs` with the next
`BNAVnn` id, a row in `AnalyzerReleases.Unshipped.md`, and a row in the README's
Diagnostics table. A multi-line message keeps its first line self-contained; `RS1032` is off for
that reason.

The prefix is `BN` plus the product's initials, fixed family-wide — `BNAQ` in
Bennewitz.Ninja.AssemblyQuality, `BNXQ` in XamlQuality, `BNCQ` in CodeQuality — and **a prefix never
changes once one id in it has shipped**, because every rename breaks consumers' suppressions
silently. Take a new number, never a new prefix. The family's reasoning is AssemblyQuality's
`## Decisions`; `PROGRESS.md` records why `BAUTOVERSIONING` → `BNAV` was nonetheless taken.

**Adding an MSBuild property the generator reads:** a `CompilerVisibleProperty` in `Build.props`, a
`build_property.<Name>` read in `AssemblyInfoGenerator.Initialize`, and a row in the README's
Configuration Reference. A property consumers must set also goes into `Directory.Build.props.template`,
the `BNAV04` message and the reminder target in `Build.props`.

**Adding a top-level directory:** give it an `AGENTS.md` and a `CLAUDE.md` containing `@AGENTS.md`,
or exempt it in `.github/repository.json` under `undocumented` with the reason. If it holds C# that
is not generator source, add it to `DefaultItemExcludes` in the csproj.

**Every change:** update `PROGRESS.md` in the same commit. Commits are Conventional Commits.
