"""Generate a consumer solution for measuring how far apart BuildTimestamp lands across a build.

The question this exists to answer, and the discipline it enforces: every number taken from it must
name its PROJECT COUNT, SHAPE, SOURCE WEIGHT and BUILD MODE. Three editions of
`docs/MultiProjectBuildTimestamps.md` each generalised from a measurement whose configuration they
never stated, and each was wrong in a different direction. The axes are therefore explicit
parameters rather than things a caller can leave implied.

Two shapes, because they answer different questions:

    star     P0 <-- L01 .. LNN      every leaf hangs off P0; a parallel build can evaluate the
                                    whole graph up front, so this shape ALONE cannot tell whether
                                    compile time reaches the stamp
    chain    P0 <-- L01 <-- L02 ..  each project waits on the one before it, so the build is
             (--chain)              serialised by its own dependency graph even under default
                                    parallelism - which is what makes the star's result
                                    attributable rather than merely true

Two source weights:

    trivial  one near-empty type per project
    slow     many generic, LINQ-heavy types, which Roslyn must actually bind

⛔ NOTHING IS DELAYED ARTIFICIALLY, and that is a finding rather than a preference. `plans/00001`
tried a 4-second `Exec` delay and it "could not separate them" across 6 builds, because a delay
postpones a project's BUILD while the stamp is taken at its EVALUATION. Only real source will do.

Usage:
    py gen.py <outdir> <weight: trivial|slow> <leaves> [classes] [--chain]

`outdir` defaults under the platform's temp directory when given as a bare name. See the refusal in
`resolve_outdir` for why it must never land inside this repository.
"""
import pathlib
import shutil
import sys
import tempfile

# The version a generated fixture consumes. A fixture must exercise a REAL package, not this
# working tree, or it would measure MSBuild logic that no consumer has.
PACKAGE_VERSION = "2026.4.1202"

REPOSITORY_ROOT = pathlib.Path(__file__).resolve().parents[2]

DIRECTORY_BUILD_PROPS = """<Project>
  <!--
    The generator configured the way README.md tells a consumer to, and nothing else. In particular
    NO BuildTimestamp override: the whole point is to let every project take the clock on its own
    and measure how far apart the values land.
  -->
  <PropertyGroup>
    <GenerateAutoVersionedAssemblyInfo>true</GenerateAutoVersionedAssemblyInfo>
    <AssemblyCompany>Bennewitz.Ninja</AssemblyCompany>
    <AssemblyProduct>SpreadFixture</AssemblyProduct>
  </PropertyGroup>
</Project>
"""

NUGET_CONFIG = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <!--
    `clear` comes first and is the point of this file: no local feed, no packages/ directory from
    the repository, no fallback folder. If the package resolves, it resolved from nuget.org.
  -->
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
  <fallbackPackageFolders>
    <clear />
  </fallbackPackageFolders>
</configuration>
"""

CSPROJ = """<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>disable</Nullable>
    <LangVersion>latest</LangVersion>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Bennewitz.Ninja.AutoVersioning" Version="[{version}]" />
  </ItemGroup>
{references}
</Project>
"""

REFERENCE_BLOCK = """
  <ItemGroup>
    <ProjectReference Include="..\\{target}\\{target}.csproj" />
  </ItemGroup>
"""

TRIVIAL_SOURCE = """namespace {ns}
{{
    /// <summary>One near-empty type: the control's whole compilation unit.</summary>
    public static class Marker
    {{
        public static string Name => "{ns}";
    }}
}}
"""


def slow_source(ns: str, count: int) -> str:
    """One deliberately expensive compilation unit.

    Line count is a poor proxy for compile time - Roslyn's cost is in binding, type inference and
    overload resolution - so the work here is generic-heavy rather than merely long. At 400 types
    this measures ~3 s per project on a 2026-era desktop; calibrate before trusting that figure on
    other hardware, because the whole design depends on slow being genuinely slower than trivial.
    """
    lines = [
        "using System;",
        "using System.Collections.Generic;",
        "using System.Linq;",
        "",
        f"namespace {ns}",
        "{",
    ]
    for i in range(count):
        lines.append(f"""
    public interface IShape{i}<T> where T : IComparable<T>
    {{
        T Value {{ get; }}
        IEnumerable<T> Expand(IEnumerable<T> source);
    }}

    public sealed class Shape{i}<T> : IShape{i}<T> where T : IComparable<T>
    {{
        public Shape{i}(T value) => Value = value;

        public T Value {{ get; }}

        public IEnumerable<T> Expand(IEnumerable<T> source) =>
            source.Where(x => x.CompareTo(Value) >= 0)
                  .Select(x => new {{ Key = x, Rank = x.CompareTo(Value) }})
                  .OrderBy(p => p.Rank)
                  .ThenByDescending(p => p.Key)
                  .GroupBy(p => p.Rank)
                  .SelectMany(g => g.Select(p => p.Key))
                  .Distinct()
                  .ToList();

        public Dictionary<string, List<T>> Fold(IEnumerable<IShape{i}<T>> others) =>
            others.SelectMany(o => o.Expand(new[] {{ o.Value, Value }}))
                  .GroupBy(v => v.CompareTo(Value) > 0 ? "above" : "below")
                  .ToDictionary(g => g.Key, g => g.OrderBy(v => v).ToList());
    }}""")
    lines += ["}", ""]
    return "\n".join(lines)


def resolve_outdir(raw: str) -> pathlib.Path:
    """Place the fixture, refusing anywhere inside this repository.

    ⛔ A fixture is a tree of C# projects. This repository's root project sits at the repository
    root and compiles `**/*.cs`, and `DefaultItemExcludes` cannot save a path nobody anticipated -
    so a fixture generated in the working tree would compile its 13 projects' sources INTO the
    netstandard2.0 analyzer, and its nested `obj\\` directories would add generated
    assembly-attribute files on top, failing with CS0579. `Harnesses\\**` is excluded for that
    reason, but a refusal here is what makes the trap impossible rather than merely unlikely.

    Paths are resolved on both sides before comparing: macOS temp directories are symlinks
    (/var -> /private/var), so an unresolved comparison answers the wrong question.
    """
    candidate = pathlib.Path(raw)

    if not candidate.is_absolute():
        # ⚠ A BARE NAME means "put it under temp". A relative path WITH separators is ambiguous -
        # someone typing `Harnesses/StampSpread/fixture` means the repository, and silently
        # relocating it to temp would hide the mistake rather than correct it. Measured
        # 2026-12-03: the first version of this function did exactly that, so the negative control
        # for the refusal below passed and proved nothing.
        if len(candidate.parts) != 1:
            sys.exit(
                f"refusing: {raw!r} is a relative path with separators, so what it means is\n"
                "ambiguous. Pass a BARE NAME to place the fixture under the platform's temp\n"
                "directory, or an ABSOLUTE path outside the repository."
            )
        candidate = pathlib.Path(tempfile.gettempdir()) / "autoversioning-spread" / raw

    candidate = candidate.resolve()

    if candidate == REPOSITORY_ROOT or REPOSITORY_ROOT in candidate.parents:
        sys.exit(
            f"refusing: {candidate} is inside the repository at {REPOSITORY_ROOT}.\n"
            "A fixture is a tree of C# projects; generating one here would compile it into the\n"
            "analyzer and fail with CS0579. Pass a bare name to place it under the platform's\n"
            "temp directory, or an absolute path outside the repository."
        )

    return candidate


def main() -> int:
    if len(sys.argv) < 4:
        sys.exit(__doc__)

    outdir = resolve_outdir(sys.argv[1])
    weight = sys.argv[2]
    leaves = int(sys.argv[3])
    chain = "--chain" in sys.argv
    positional = [a for a in sys.argv[4:] if not a.startswith("--")]
    classes = int(positional[0]) if positional else 400

    if weight not in ("trivial", "slow"):
        sys.exit(f"refusing: weight must be trivial or slow, got {weight!r}")
    if leaves < 1:
        sys.exit(f"refusing: leaves must be at least 1, got {leaves}")

    if outdir.exists():
        shutil.rmtree(outdir)
    outdir.mkdir(parents=True)

    (outdir / "Directory.Build.props").write_text(DIRECTORY_BUILD_PROPS, encoding="utf-8")
    (outdir / "NuGet.config").write_text(NUGET_CONFIG, encoding="utf-8")

    names = ["P0"] + [f"L{n:02d}" for n in range(1, leaves + 1)]

    for position, name in enumerate(names):
        project = outdir / name
        project.mkdir()
        if position == 0:
            references = ""
        else:
            target = names[position - 1] if chain else "P0"
            references = REFERENCE_BLOCK.format(target=target)
        (project / f"{name}.csproj").write_text(
            CSPROJ.format(version=PACKAGE_VERSION, references=references), encoding="utf-8"
        )
        source = (
            TRIVIAL_SOURCE.format(ns=name) if weight == "trivial" else slow_source(name, classes)
        )
        (project / "Types.cs").write_text(source, encoding="utf-8")

    # .slnx, the SDK's XML solution format. A .sln written by hand is error-prone and buys nothing.
    entries = "\n".join(f'  <Project Path="{n}/{n}.csproj" />' for n in names)
    (outdir / "Fixture.slnx").write_text(f"<Solution>\n{entries}\n</Solution>\n", encoding="utf-8")

    shape = f"chain of {len(names)}" if chain else f"{leaves} leaves over P0"
    detail = f", {classes} generic types each" if weight == "slow" else ""
    print(f"generated {weight}: {len(names)} projects ({shape}){detail}", flush=True)
    print(f"  at {outdir}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
