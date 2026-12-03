using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Bennewitz.Ninja.AutoVersioning.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bennewitz.Ninja.AutoVersioning.Tests;

/// <summary>
/// Covers <see cref="BuildVersion.TryGetFromFile(FileInfo, out BuildVersion)" />, which consumers
/// use from their own tests to read back the stamp on a built binary.
/// </summary>
/// <remarks>
/// Each case emits a real assembly carrying a chosen AssemblyFileVersion, so the version is read
/// out of an actual Win32 version resource by FileVersionInfo rather than from a stub.
///
/// The case that matters most is the morning build. Both halves of the stamp are stored as
/// integers, so 08:45 is written as 0845 and read back as 845. The previous implementation fed that
/// through DateTime.TryParseExact against the four-character "HHmm" format, discarded the resulting
/// bool, and so reported midnight for every build between 01:00 and 09:59.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class BuildVersionFromFileTests
{
    private static string _workDirectory = string.Empty;

    [ClassInitialize]
    public static void CreateWorkDirectory(TestContext context)
    {
        _workDirectory = Path.Combine(Path.GetTempPath(), "autoversioning-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workDirectory);
    }

    [ClassCleanup]
    public static void RemoveWorkDirectory()
    {
        try
        {
            if (Directory.Exists(_workDirectory))
            {
                Directory.Delete(_workDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A still-loaded probe assembly is not worth failing a green run over.
        }
    }

    [TestMethod]
    [DataRow("2026.2.429.845", 2026, 4, 29, 8, 45, DisplayName = "08:45 - three-digit revision")]
    [DataRow("2026.2.429.0", 2026, 4, 29, 0, 0, DisplayName = "00:00 - the midnight hour, revision 0")]
    [DataRow("2026.2.429.1", 2026, 4, 29, 0, 1, DisplayName = "00:01 - inside the midnight hour")]
    [DataRow("2026.2.429.59", 2026, 4, 29, 0, 59, DisplayName = "00:59 - last minute of the midnight hour")]
    [DataRow("2026.4.1116", 2026, 11, 16, 0, 0, DisplayName = "a three-part version reads as midnight that day")]
    [DataRow("2026.2.429.100", 2026, 4, 29, 1, 0, DisplayName = "01:00 - what used to be the lowest accepted revision")]
    [DataRow("2026.2.429.959", 2026, 4, 29, 9, 59, DisplayName = "09:59 - last three-digit minute")]
    [DataRow("2026.2.429.1000", 2026, 4, 29, 10, 0, DisplayName = "10:00 - first four-digit revision")]
    [DataRow("2026.2.429.1435", 2026, 4, 29, 14, 35, DisplayName = "14:35 - four-digit revision")]
    [DataRow("2026.4.1231.2359", 2026, 12, 31, 23, 59, DisplayName = "23:59 on 31 December")]
    [DataRow("2026.1.101.100", 2026, 1, 1, 1, 0, DisplayName = "01:00 on 1 January")]
    public void TryGetFromFile_RecoversTheStampedDateAndTime(
        string fileVersion,
        int year,
        int month,
        int day,
        int hour,
        int minute)
    {
        var path = EmitAssemblyWithFileVersion(fileVersion);

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

        Assert.IsTrue(recognised, "Expected " + fileVersion + " to be recognised as an auto-generated stamp.");
        Assert.IsNotNull(buildVersion);
        Assert.AreEqual(
            new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero),
            buildVersion.BuildDateTime,
            "Recovered build date/time for " + fileVersion);
    }

    /// <summary>
    /// A version that is not one of ours must come back as false, never as an exception: these
    /// reached the DateTimeOffset constructor and threw straight out of the Try method.
    /// </summary>
    [TestMethod]
    [DataRow("1.0.1332.1435", DisplayName = "month 13")]
    [DataRow("1.0.0031.1435", DisplayName = "month 0")]
    [DataRow("2026.1.230.1200", DisplayName = "30 February")]
    [DataRow("2026.1.132.1200", DisplayName = "32 January")]
    [DataRow("2026.2.429.60", DisplayName = "minute 60 - above the midnight hour, not a time")]
    [DataRow("2026.2.429.99", DisplayName = "minute 99 - still not a time")]
    [DataRow("2026.2.429.2499", DisplayName = "hour 24, minute 99")]
    [DataRow("2026.2.429.9999", DisplayName = "revision out of clock range")]
    [DataRow("1.0.0.0", DisplayName = "unstamped default")]
    public void TryGetFromFile_UnrecognisedVersion_ReturnsFalseWithoutThrowing(string fileVersion)
    {
        var path = EmitAssemblyWithFileVersion(fileVersion);

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

        Assert.IsFalse(recognised, "Expected " + fileVersion + " to be rejected as a stamp.");
        Assert.IsNotNull(buildVersion, "The version parts should still be reported even when unrecognised.");
        Assert.AreEqual(DateTimeOffset.MinValue, buildVersion.BuildDateTime);
        Assert.IsFalse(
            buildVersion.BuildDateTimeZoneIsKnown,
            "An unrecognised version has no zone to report, and MinValue's own offset is zero.");
    }

    /// <summary>
    /// The stamp is decomposed arithmetically, so the ambient culture cannot reach it. Asserting the
    /// invariant result keeps this correct whatever a given ICU version decides these cultures mean.
    /// </summary>
    [TestMethod]
    [DataRow("de-DE", DisplayName = "German")]
    [DataRow("th-TH", DisplayName = "Thai")]
    [DataRow("ar-SA", DisplayName = "Saudi Arabic")]
    [DataRow("fa-IR", DisplayName = "Persian")]
    public void TryGetFromFile_IsUnaffectedByAmbientCulture(string cultureName)
    {
        var path = EmitAssemblyWithFileVersion("2026.2.429.845");

        var originalCulture = Thread.CurrentThread.CurrentCulture;
        var originalUiCulture = Thread.CurrentThread.CurrentUICulture;

        try
        {
            var culture = new CultureInfo(cultureName);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

            Assert.IsTrue(recognised);
            Assert.IsNotNull(buildVersion);
            Assert.AreEqual(
                new DateTimeOffset(2026, 4, 29, 8, 45, 0, TimeSpan.Zero),
                buildVersion.BuildDateTime);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = originalCulture;
            Thread.CurrentThread.CurrentUICulture = originalUiCulture;
        }
    }

    /// <summary>
    /// The 'relative' algorithm encodes the year as an offset from a first-version year, so the
    /// recovered year comes from the minor part rather than the major one.
    /// </summary>
    [TestMethod]
    public void TryGetFromFile_WithYearOfFirstVersion_UsesTheRelativeAlgorithm()
    {
        // minor 3 + first-version year 2022 + 1 == 2026
        var path = EmitAssemblyWithFileVersion("7.3.429.845");

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), yearOfFirstVersion: 2022, out var buildVersion);

        Assert.IsTrue(recognised);
        Assert.IsNotNull(buildVersion);
        Assert.AreEqual(
            new DateTimeOffset(2026, 4, 29, 8, 45, 0, TimeSpan.Zero),
            buildVersion.BuildDateTime);
    }

    /// <summary>
    /// Both overloads promise their <c>out</c> parameter is never null, with <c>[NotNull]</c> — a
    /// part of the public API that only a compiler observes, so nothing else here would notice it
    /// being dropped.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ The promise is <c>[NotNull]</c>, not <c>[NotNullWhen(true)]</c>, because the value is
    /// non-null on <b>both</b> paths: an unrecognised version still answers the file's version
    /// parts with <c>BuildDateTime</c> at <see cref="DateTimeOffset.MinValue"/>, which
    /// <c>TryGetFromFile_UnrecognisedVersion_ReturnsFalseWithoutThrowing</c> asserts. The weaker
    /// annotation would understate a guarantee the repository already keeps.
    /// </para>
    /// <para>
    /// ⛔ <b>The attribute is matched by NAME, and it has to be.</b> netstandard2.0 carries no
    /// <c>NotNullAttribute</c>, so <c>Abstractions/Compatibility/NullableAttributes.cs</c> declares
    /// an <c>internal</c> one and the generator links it; the generator befriends this project,
    /// which targets net10.0 and has the BCL's own copy. So <c>typeof(NotNullAttribute)</c> here is
    /// <c>CS0433: The type 'NotNullAttribute' exists in both
    /// 'Bennewitz.Ninja.AutoVersioning.SourceGenerators' and 'System.Runtime'</c> — measured
    /// 2026-11-30, and the reason this reads <c>GetCustomAttributesData</c> instead.
    /// </para>
    /// <para>
    /// ⚠ Matching by name also makes the test honest about what it checks: the attribute the
    /// <b>compiler</b> will look for is the one with that full name, whichever assembly declared it.
    /// </para>
    /// </remarks>
    [TestMethod]
    public void TryGetFromFile_PromisesItsOutParameterIsNeverNull()
    {
        const string NotNull = "System.Diagnostics.CodeAnalysis.NotNullAttribute";

        var overloads = typeof(BuildVersion)
            .GetMethods()
            .Where(method => method.Name == nameof(BuildVersion.TryGetFromFile))
            .ToArray();

        Assert.AreEqual(2, overloads.Length, "Expected both TryGetFromFile overloads to be public.");

        foreach (var overload in overloads)
        {
            var parameters = overload.GetParameters();
            var outParameter = parameters[parameters.Length - 1];

            Assert.IsTrue(outParameter.IsOut, $"The last parameter of '{overload}' is not an out parameter.");

            var annotations = outParameter
                .GetCustomAttributesData()
                .Select(attribute => attribute.AttributeType.FullName)
                .ToArray();

            Assert.IsTrue(
                annotations.Contains(NotNull, StringComparer.Ordinal),
                $"'{overload}' does not carry [NotNull] on its out parameter, so every consumer who "
                + "reads the value gets a nullable warning and reaches for a '!' that is not needed. "
                + "Nothing at runtime depends on the attribute, so only this test guards it. It "
                + "carries: " + (annotations.Length == 0 ? "nothing" : string.Join(", ", annotations)));
        }
    }

    /// <summary>
    /// The zone a build recorded, read back off the file: <c>plans/00003</c>. A stamp holds
    /// <c>MMdd</c> and <c>HHmm</c> and no zone, so before the token existed this read back as
    /// <see cref="TimeSpan.Zero" /> over digits that were a local wall clock.
    /// </summary>
    [TestMethod]
    [DataRow("-06:00", -6, 0, DisplayName = "west of UTC")]
    [DataRow("+05:45", 5, 45, DisplayName = "east of UTC, and not a whole hour")]
    [DataRow("+14:00", 14, 0, DisplayName = "the furthest offset there is")]
    [DataRow("+00:00", 0, 0, DisplayName = "UTC, recorded rather than assumed")]
    public void TryGetFromFile_RecoversTheZoneTheBuildRecorded(string token, int hours, int minutes)
    {
        var path = EmitAssemblyWithFileVersion(
            "2026.2.429.845",
            "Assembly Version: 2026.2.429.845 (UTC" + token + ")");

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

        Assert.IsTrue(recognised);
        Assert.IsTrue(
            buildVersion.BuildDateTimeZoneIsKnown,
            "The file carries a readable zone token, so the zone is not an assumption.");
        Assert.AreEqual(
            new DateTimeOffset(2026, 4, 29, 8, 45, 0, new TimeSpan(hours, minutes, 0)),
            buildVersion.BuildDateTime);
    }

    /// <summary>
    /// Everything that is not a readable token falls back to <see cref="TimeSpan.Zero" /> and says
    /// so, rather than throwing out of a <c>Try</c> over an arbitrary file.
    /// </summary>
    /// <remarks>
    /// ⚠ Proven red against a <c>ParseExact</c> reader, which throws <c>FormatException</c> for the
    /// prose and empty rows. ⛔ The bare-offset row is why the token is a <c>(UTC…)</c> group: under
    /// a "last whitespace-delimited field" rule that row would be <b>accepted</b>, and any foreign
    /// assembly whose description happened to end in an offset would be reported with a confident
    /// wrong zone.
    /// </remarks>
    [TestMethod]
    [DataRow("Some other tool's assembly, described by its author", DisplayName = "arbitrary prose")]
    [DataRow("", DisplayName = "an empty description")]
    [DataRow("Assembly Version: 2026.2.429.845 -06:00", DisplayName = "a bare offset with no (UTC) group")]
    [DataRow("Assembly Version: 2026.2.429.845 (UTC+15:00)", DisplayName = "an offset zzz rejects")]
    [DataRow("Assembly Version: 2026.2.429.845 (UTC)", DisplayName = "an empty group")]
    [DataRow("Assembly Version: 2026.2.429.845 (UTCZ)", DisplayName = "Z, which zzz does not read")]
    public void TryGetFromFile_WithNoReadableZone_FallsBackToUtcAndSaysSo(string description)
    {
        var path = EmitAssemblyWithFileVersion("2026.2.429.845", description);

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

        Assert.IsTrue(recognised, "The stamp is still a stamp; only its zone is unreadable.");
        Assert.IsFalse(
            buildVersion.BuildDateTimeZoneIsKnown,
            "Nothing here is a readable token, so the zero offset is an assumption and must report itself as one.");
        Assert.AreEqual(
            new DateTimeOffset(2026, 4, 29, 8, 45, 0, TimeSpan.Zero),
            buildVersion.BuildDateTime);
    }

    /// <summary>
    /// A stamp at either end of the calendar, where applying the offset would move the <b>UTC</b>
    /// instant out of range: the zone is dropped, never the stamp, and never by throwing.
    /// </summary>
    /// <remarks>
    /// ⛔ Direction-dependent, measured 2026-12-01: year 9999 throws going west and is fine going
    /// east, year 1 the reverse. ⭐ <b>Year 1 is the reachable half</b> — the relative overload
    /// computes <c>minorVersion + yearOfFirstVersion + 1</c>, so a caller's small
    /// <c>yearOfFirstVersion</c> reaches it on an assembly this package stamped, token and all.
    /// </remarks>
    [TestMethod]
    [DataRow("9999.4.1231.2359", "-06:00", DisplayName = "year 9999, where a WESTERN offset leaves the range")]
    [DataRow("1.0.101.0", "+06:00", DisplayName = "year 1, where an EASTERN offset does")]
    public void TryGetFromFile_WhenTheOffsetWouldLeaveTheRange_DropsTheZoneNotTheStamp(
        string fileVersion,
        string token)
    {
        var path = EmitAssemblyWithFileVersion(
            fileVersion,
            "Assembly Version: " + fileVersion + " (UTC" + token + ")");

        var recognised = BuildVersion.TryGetFromFile(new FileInfo(path), out var buildVersion);

        Assert.IsTrue(recognised, "The parts are a stamp; an offset that cannot be applied does not change that.");
        Assert.IsFalse(buildVersion.BuildDateTimeZoneIsKnown);
        Assert.AreEqual(TimeSpan.Zero, buildVersion.BuildDateTime.Offset);
    }

    /// <summary>
    /// A version generated in this process knows its own zone, on every <c>Generate</c> path.
    /// </summary>
    [TestMethod]
    public void Generate_RecordsItsOwnZone()
    {
        Assert.IsTrue(BuildVersion.Generate().BuildDateTimeZoneIsKnown);
        Assert.IsTrue(
            BuildVersion
                .Generate(new DateTimeOffset(2026, 4, 29, 8, 45, 0, TimeSpan.FromHours(-6)))
                .BuildDateTimeZoneIsKnown);
    }

    /// <summary>
    /// ⚠ The consequence of putting the zone flag on a <c>record</c>: a genuine UTC build and an
    /// assumed one are no longer equal, although they report the same instant. That is the
    /// distinction the member exists to make, so it is asserted rather than discovered.
    /// </summary>
    [TestMethod]
    public void ARecordedUtcZoneIsNotEqualToAnAssumedOne()
    {
        var recordedPath = EmitAssemblyWithFileVersion(
            "2026.2.429.845",
            "Assembly Version: 2026.2.429.845 (UTC+00:00)");
        var assumedPath = EmitAssemblyWithFileVersion("2026.2.429.845");

        Assert.IsTrue(BuildVersion.TryGetFromFile(new FileInfo(recordedPath), out var recorded));
        Assert.IsTrue(BuildVersion.TryGetFromFile(new FileInfo(assumedPath), out var assumed));

        Assert.AreEqual(
            recorded.BuildDateTime,
            assumed.BuildDateTime,
            "The fixture is wrong: both must report the same instant for this to be about the zone flag.");
        Assert.AreNotEqual(recorded, assumed, "Record equality compares the zone flag, and these differ in it.");
        Assert.IsTrue(
            FuzzyBuildVersionComparer.Default.Equals(recorded, assumed),
            "The published comparer reads Version parts only, so the new member must leave it untouched.");
    }

    /// <summary>
    /// Compiles a throwaway assembly whose only content is an AssemblyFileVersion attribute. The C#
    /// compiler synthesises the Win32 version resource from it, which is what FileVersionInfo reads.
    /// </summary>
    private static string EmitAssemblyWithFileVersion(string fileVersion, string? description = null)
    {
        var assemblyName = "VersionProbe_" + Guid.NewGuid().ToString("N");
        var source = "[assembly: System.Reflection.AssemblyFileVersion(\"" + fileVersion + "\")]";

        if (description != null)
        {
            // AssemblyDescription becomes the Comments field of the version resource, which is
            // where the zone token travels. ⚠ Interpolated raw into a C# literal, so a description
            // containing a quote or a backslash would break the probe rather than fail an assert -
            // every caller here passes plain ASCII.
            source += "\n[assembly: System.Reflection.AssemblyDescription(\"" + description + "\")]";
        }

        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        var compilation = CSharpCompilation.Create(
            assemblyName,
            new[] { CSharpSyntaxTree.ParseText(source) },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(Path.Combine(runtimeDirectory, "System.Runtime.dll")),
            },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var path = Path.Combine(_workDirectory, assemblyName + ".dll");

        // Emit(path) writes no Win32 version resource, and FileVersionInfo reads nothing else, so
        // the probe has to ask for one explicitly and emit through the stream overload.
        using var win32Resources = compilation.CreateDefaultWin32Resources(
            versionResource: true,
            noManifest: true,
            manifestContents: null,
            iconInIcoFormat: null);

        using (var peStream = File.Create(path))
        {
            var result = compilation.Emit(peStream, win32Resources: win32Resources);

            Assert.IsTrue(
                result.Success,
                "Could not emit the probe assembly: " + string.Join("; ", result.Diagnostics));
        }

        return path;
    }
}
