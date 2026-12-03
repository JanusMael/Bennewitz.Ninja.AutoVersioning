# 00003 — a stamp carries its own zone

> Status: **approved 2026-12-02**. Supersedes nothing.

`BuildVersion.BuildDateTime` reports a `+00:00` offset over digits that are the build machine's **local** wall
clock. Measured 2026-11-24 against the published `2026.4.1124`, installed from nuget.org on a CST machine:
`built = 2026-11-24 17:02:00 (UTC+00:00)`, where 17:02 was local and UTC was 23:02. So
`BuildDateTime.ToUniversalTime()` is wrong by the machine's offset, and the type asserts a zone its data cannot
support. `TryGetBuildDateTime` ends `new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero)`.

⭐ **The two halves of this package already disagree inside the same assembly.** The generator writes
`BuildVersion.ToString()` into `DirectoryBuildInfo.BuildRelease` (`AssemblyInfoGenerator.cs:157`), and on that
side the offset is the **real local one** — `AssemblyInfoGenerator.cs:77` parses `BuildTimestamp` with
`DateTimeStyles.AssumeLocal`, and the no-timestamp path is `DateTimeOffset.Now`. So a consumer built on a CST
machine already carries `[built … (UTC-06:00)]` as a compiled constant while `TryGetFromFile` reads
`(UTC+00:00)` back off the same file. The zone is not a new thing to invent; it is a thing this package
already publishes on one side and loses on the other.

The maintainer chose, on 2026-11-30, to **record the build machine's offset so a stamp carries its zone**, and
on 2026-12-02 settled the two questions this plan had tabled — the carrier, and whether a consumer may ask
whether the zone was recorded at all.

## Where the offset can live

⛔ **Not the version number.** `FileVersionInfo`'s four parts are 16-bit integers, all four consumed by
`CalculateAbsoluteVersion`/`GetBuildInfo`, and the minor part is load-bearing for the relative algorithm
(`GetStampedYear`), so it is not the spare it looks like.

⛔ **Not an `AssemblyMetadataAttribute`.** Not for the reason an earlier draft gave — `Assembly.LoadFrom` plus
`GetCustomAttributes` does compile on netstandard2.0 with no package — but for a better one: **a `Try` method
over an arbitrary `FileInfo` must not load that file's code into the caller's process.** Recorded so the
decision is not reopened by someone holding a working snippet.

⛔ **Not `DirectoryBuildInfo.BuildRelease`, although it already holds the offset.** It is a `const string` in
the consumer's own compiled code, so it is reachable by that consumer and invisible to `FileVersionInfo`, which
reads the Win32 resource of an arbitrary file. It is the proof that the offset is knowable, not a carrier.

⭐ **The Win32 version resource holds strings, and `FileVersionInfo` already reads them** — the same API
`TryGetFromFile` uses, no dependency. Measured 2026-11-30, both through a Roslyn probe shaped like
`BuildVersionFromFileTests`' harness and through a real `dotnet build -c Release`, read back on Windows **and**
on Linux: `ProductVersion` → `Built with ♥ {sha} +06:00`, `Comments` → `Assembly Version: … -03:30`,
`LegalTrademarks` → `+05:45`. Sign, colon and non-whole-hour minutes all survive.

⚠ **`PROGRESS.md` is where this round trip was previously recorded, as a one-off manual measurement.** An
earlier draft of this plan credited `AssemblyInfoTemplateTests` with guarding it; that test walks the **syntax
tree** and never reads a built file. The misattribution is what let step 2 below be too weak in that draft.

| Candidate carrier | Field | What it holds today | Verdict |
|---|---|---|---|
| `AssemblyDescription` | `Comments` | `Assembly Version: {version}` — **this package's own boilerplate, not the consumer's prose**: `Build.targets` already suppresses the SDK's attribute, so a consumer's `<Description>` never reaches it (it still reaches the nuspec, a different field) | ⭐ **Chosen 2026-12-02.** The only candidate that risks no consumer input and needs no new MSBuild property, and the one field this generator already owns outright |
| `AssemblyTrademark` | `LegalTrademarks` | Nothing — this generator never emits it, and the SDK emits it only when a consumer sets `$(Trademark)` | ⛔ **Dismissed.** It looked free and is not: `GenerateAssemblyTrademarkAttribute` **is** an SDK property (confirmed in 10.0.404's `Microsoft.NET.GenerateAssemblyInfo.targets`), so the suppression row it needs would **silently replace the trademark of any consumer who sets one** |
| `AssemblyInformationalVersion` | `ProductVersion` | `Built with ♥ {commitSha}` — this package's branding, pinned exactly by `AssemblyInfoTemplateTests`, and what Explorer shows as *Product version* | ⛔ **Dismissed.** Changes the most conspicuous string the package owns, and one this repository asserts on |

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | ⭐ **The token is appended to `AssemblyDescription` → `Comments`**, giving `Assembly Version: {version} (UTC±hh:mm)` | The maintainer's decision, 2026-12-02. The table above is the pricing: this is the one carrier where nothing a consumer supplies is at risk, and `GenerateAssemblyDescriptionAttribute=false` is **already** in `Build.targets`, so no suppression row and no `CS0579` exposure is added |
| 2 | **The token is a trailing `(UTC±hh:mm)` group**, its inner `±hh:mm` read with `DateTimeOffset.TryParseExact(token, "zzz", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)` — ⛔ `Try`, never `ParseExact` | Measured 2026-12-01. `ParseExact` **throws `FormatException` on every string that is not an offset** — `""`, `"Z"`, and the whole of any other tool's description — and `TryGetFromFile` is public over an **arbitrary** file, so `ParseExact` would put a throw back into the `Try` that `Abstractions/Versioning/AGENTS.md` records as a fixed defect. ⚠ And the obvious `TimeSpan` parse is worse than failing: `TimeSpan.Parse("+06:00")` throws while `TimeSpan.Parse("-06:00")` **succeeds** — half-working, so it passes a suite written west of UTC. `zzz` read every valid offset and rejects `+15:00` outright |
| 2a | ⛔ **The token is a self-identifying `(UTC…)` group, not merely "the last field"** | Three reasons, and the first is a defect the weaker grammar would have shipped: a bare trailing offset makes a **false positive** possible — a foreign assembly whose version parts happen to decode as a CalVer stamp and whose description ends in something `zzz` reads would be reported with a **confident wrong offset** and `BuildDateTimeZoneIsKnown` true, which is worse than the defect being fixed. Remote, but free to remove. Second, `BuildTime` **already** renders an offset as `(UTC{zzz})`, so a bare offset would be a gratuitous second format for the same value in a sibling field. Third, "the last whitespace-delimited field" is a weak specification for a format that is published forever — anything a future change appends silently breaks it, while a `(UTC…)` group stays findable. ⚠ The 2026-11-30 round trip measured a bare `±hh:mm`; `(` and `)` are the same printable-ASCII class, and step 2(a) is what confirms them rather than assumption |
| 3 | ⛔ **The construction is still guarded, for the one case the parse cannot catch: the year boundary** | Measured 2026-12-01, and ⚠ **direction-dependent, which an earlier draft got wrong**: `new DateTimeOffset(9999,12,31,23,59,0, -06:00)` throws `ArgumentOutOfRangeException` (the **UTC** instant leaves range) while `+06:00` at the same stamp is fine, and `new DateTimeOffset(1,1,1,0,0,0, +06:00)` throws while west is fine. ⭐ The other two guards an earlier draft named are **unreachable**: `zzz` rejects `±15:00` at the parse, and `zzz` cannot express a sub-minute offset at all. Today's `year < 1 \|\| year > 9999` check is sufficient **only** at offset zero |
| 4 | **An assembly with no readable token keeps today's behaviour** — the digits, with `TimeSpan.Zero` — **and now says so** | Every assembly built before this release lacks a token, and there is nothing truthful to say about them. With decision 2 this is also the path for a `Comments` holding something else entirely. ⭐ Decision 5 is what stops the fallback being a silent guess |
| 5 | ⭐ **Reopened 2026-12-02: one new public member, `BuildVersion.BuildDateTimeZoneIsKnown`**, true when a token was read or the value was generated in-process, false on the fallback | The maintainer's decision, over this plan's own recommendation to accept the ambiguity — and it is the better call for a reason the recommendation missed. A CI-built assembly gets a **real** `+00:00` token, so the flag is `true` there while a token-less assembly reads `false`: **the flag differs even where the offset cannot**, which removes this plan's one accepted cost instead of documenting it, and is the only thing that makes step 2(b) and step 6 red-without-the-fix on `ubuntu-latest`. ⚠ The name and shape were settled 2026-12-02 against a `DateTimeOffset? BuildDateTimeUtc` alternative: a `bool` describes the data rather than deriving a second copy of it, and this name sorts beside `BuildDateTime` in a consumer's completion list. **Permanent the moment it publishes**, which the maintainer accepted against `plans/00002` decision 8's standard |
| 6 | **The offset is the building machine's** | ⭐ Not a preference: it is the offset this package **already publishes** in `DirectoryBuildInfo.BuildRelease`, so any other choice makes the two halves disagree on purpose. And `AssumeLocal` resolves it **at the stamp's own date** — measured, `20260115…` → `-06:00`, `20260715…` → `-05:00` on one CST machine — so a held Debug stamp's token is byte-stable across a DST boundary, costing no extra `CoreCompile` |
| 7 | **The version number, the CalVer shape, `Build.props`'s derivation and the Debug day-hold are untouched** | ⭐ What keeps this small: no version moves, no day or year rolls, no release-convention collision |
| 8 | ⛔ **`ToString()` and `DirectoryBuildInfo.BuildRelease` are not changed** | `ToString()` already renders the offset through `BuildTime`, is pinned by `BuildVersionTests.ToString_IsPrintableAsciiAndSafeToEmbed`, and is interpolated raw into every consumer's generated source. It gets more truthful for free when `BuildDateTime` does; touching its shape would change a string already shipped everywhere |
| 9 | **No new dependency and no multi-targeting** | Ruled out above and by a locked decision; only the single member of decision 5 is added |

⚠ **One consequence of decision 5 worth stating before it surprises someone:** `BuildVersion` is a
`public sealed record`, so its synthesized `Equals` compares every instance field. Adding the member means two
instances with the same `Version` and the same `BuildDateTime` but different `BuildDateTimeZoneIsKnown` are
**no longer equal** — reachable exactly in the case the member exists to expose, a true UTC zero against a
fallback zero. That is the honest answer rather than a regression, and `FuzzyBuildVersionComparer` is
unaffected: it compares `Version` parts only and never reads `BuildDateTime` (verified 2026-12-01).

⚠ **What still cannot be fixed:** an assembly built before this release carries no token, so its offset stays
a guess. Decision 5 makes the guess *visible* and never makes it *right*. That includes the published
`2026.4.1124`.

### Dismissed

- **Stamp UTC instead**, making the existing `TimeSpan.Zero` true. Cheaper — three one-line changes, no parsing — but it **discards** the local build time rather than recording it, which is the opposite of the ask; ⛔ it would also have to change `DirectoryBuildInfo.BuildRelease`, a string already shipped to every consumer, or leave the two halves disagreeing in the other direction. And it moves every version: a Release build at 19:00 CST on the 30th stamps `2026.4.1201.0100`; ⛔ on 31 December the **year and quarter** roll, so a local evening build carries next year's package version; a tag then packs `2026.4.1130` around an assembly stamped `2026.4.1201` and **nothing here catches it**, `VersionDerivationTests` comparing the two derivations to each other while both move together; and the Debug hold rolls mid-evening, costing an extra full rebuild each evening west of UTC.
- **Document the lie, or leave it documented without a member** — declined 2026-11-30 and again 2026-12-02.
- **Taking a whole empty field** (`LegalTrademarks`), and **composing with a consumer's `$(Trademark)`** through a new `CompilerVisibleProperty` — both dismissed 2026-12-02 with the carrier table's reasoning. The second also buys none of the first's parsing simplicity, since the token would not be alone in its field either.

## Scope

**In:** `Syntax/AssemblyInfoTemplate.cs` (the token appended to the description it already emits, line ~56);
`BuildVersion` — `TryGetFromFile`, both `FileVersionInfo` constructors, `TryGetBuildDateTime`, and the new
member on all five construction paths; `AssemblyInfoTemplateTests`; `BuildVersionFromFileTests`;
**`Packaging/PackagedConsumerTests.cs` and `Tests/fixtures/consumer/Program.cs`**, which are the only place
writer → real build → resource → reader is joined; ⛔ **`Abstractions/Versioning/AGENTS.md`'s rule *"A stamp is
decomposed arithmetically …, never through a string"***, which this plan narrows rather than breaks — the
version **parts** stay arithmetic and only the **zone** comes from a string, there being nowhere else to put
it, plus that file's public-surface table, which decision 5 adds a row to; `Build.props`'s `BuildTimestamp`
zone warning and **`docs/MultiProjectBuildTimestamps.md`'s copy of it, which is packed into the package**;
`README.md` and `Abstractions/README.md`, whose examples both show `(UTC+00:00)` that a real build west of UTC
never produces, and which document the member; `PROGRESS.md`.

⭐ **Also in, because it is queued behind a release and this is that release:** the `version!` in both READMEs'
examples, which `e2f9b18`'s `[NotNull]` makes unnecessary and which must not be removed until the annotation
ships, or a consumer on `2026.4.1124` copying the example gets `CS8602`.

**Smaller than an earlier draft said, now that the carrier is the description:** no `Build.targets` row is
added at all — `GenerateAssemblyDescriptionAttribute=false` is already there. `Syntax/AssemblyInfoSyntaxFactory.cs`
needs no change either (its `Trademark(string)` at line 83 stays unused), nor does `AssemblyInfoGenerator.cs`:
`AssemblyInfoTemplate.Generate` already receives the `BuildVersion`, whose `BuildDateTime.Offset` is already
the local one on that side.

**Out:** the CalVer shape and `Build.props`'s derivation; `ToString()` and `BuildRelease`; any dependency or
target framework; any public member beyond decision 5's; making old assemblies truthful, which is impossible
since they carry no zone.

## Steps

| # | Step | Verified by |
|---|---|---|
| 1 | Append the token to the emitted description, and extend `AssemblyInfoTemplateTests` | The exact emitted text asserted, and ⛔ **the character-set rule still enforced** — printable ASCII plus the one U+2665. `(UTC±hh:mm)` is ASCII, but the test must be shown to still reject mojibake, since relaxing that guard is how the heart's protection would be lost |
| 2 | Read it in `TryGetFromFile`, with the real offset in `BuildDateTime` | **Two tests, because one of them cannot fail for the right reason.** (a) A probe round trip in `BuildVersionFromFileTests` — emit an assembly carrying a known offset, read it back, assert it; proven possible 2026-11-30 against that file's own harness. ⛔ (b) **An assertion in `PackagedConsumerTests`** that the offset `TryGetFromFile` read equals the offset in that same build's `DirectoryBuildInfo.BuildRelease` — ⭐ the two sides of the actual defect, so it needs no expectation of its own — **and that `BuildDateTimeZoneIsKnown` is true**, which is the half that is also red on `ubuntu-latest`. (a) hand-writes the attribute, so the generator, `Build.props`, `Build.targets` and the SDK are all absent from it — and the shipped defect was found in an installed package, not a unit test. The fixture prints `CONSUMER-DESCRIPTION` already; it must also print `BuildRelease` and the flag |
| 3 | Decision 2's `Try` fallback and decision 3's year-boundary guard | Rejecting rows in `BuildVersionFromFileTests`, each **falling back to `TimeSpan.Zero`, never throwing**, which is the existing `TryGetFromFile_UnrecognisedVersion_ReturnsFalseWithoutThrowing` contract: a `Comments` holding arbitrary prose, an empty one, a bare trailing offset with no `(UTC…)` group, a trailing `(UTC+15:00)`, and **both** year-boundary directions — a year-9999 stamp with a western offset, and ⛔ **a year-1 stamp with an eastern one, which is the reachable half**: the relative overload computes `minorVersion + yearOfFirstVersion + 1`, so a consumer passing a small `yearOfFirstVersion` reaches year 1 on an assembly this package stamped, token and all. ⚠ Proven red against a `ParseExact` form, which throws `FormatException` out of a `Try` for the first two |
| 4 | Decision 5's member, set on all five construction paths | A row per path in `BuildVersionFromFileTests`: a token read (`true`), no token (`false`), an unreadable token (`false`), and an unrecognised version (`false`, alongside `DateTimeOffset.MinValue`); plus `Generate()` and `Generate(timestamp)` reporting `true`. ⚠ **And one asserting the record-equality consequence above** — a true `+00:00` and a fallback `+00:00` are not equal — so it is a recorded decision rather than a surprise. ⭐ Nothing existing breaks: every `Equals` in the suite is `FuzzyBuildVersionComparer`'s, never the record's own, audited 2026-12-02 |
| 5 | An assembly without the token still reads as it does today | The existing rows of `BuildVersionFromFileTests` unchanged and passing — decision 4 made visible rather than asserted |
| 6 | The documents: the packed timestamps doc, both READMEs' zero-offset examples and their new member, the narrowed `AGENTS.md` rule and its surface table, and the two `version!` removals | `check` conforms and `assert-packages` reports both READMEs linking absolutely — ⚠ **neither reads content**, so what actually verifies this step is a reviewer reading the diff against decision 4's limit: which assemblies carry a trustworthy offset, and which do not |
| 7 | A release, on the maintainer's word | nuget.org lists both ids, and ⛔ **the scratch consumer that verified `v2026.4.1124` is rebuilt on a machine whose local offset is NOT zero**, asserting the offset equals that machine's. ⭐ Unlike every earlier draft, this step is now meaningful on `ubuntu-latest` too: `BuildDateTimeZoneIsKnown` is `false` for everything published to date and `true` for anything this release stamps. ⚠ The release checklist's row move does not apply here — `AnalyzerReleases.Unshipped.md` holds only its header comments (checked 2026-12-02) and this plan adds no diagnostic, so no `## Release` heading is created and the tag date carries no obligation from it |

⛔ **Two irreversibilities beyond the release itself.** The token's shape becomes a published format
`.Abstractions` must parse forever, and the `Comments` string a consumer may display gains a suffix. And
decision 5's member is **a supported API from the moment it publishes** — removable never, which is the cost
the maintainer accepted on 2026-12-02 against the standard `plans/00002` decision 8 set.
