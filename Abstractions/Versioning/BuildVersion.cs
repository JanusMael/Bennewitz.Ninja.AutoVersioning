using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Bennewitz.Ninja.AutoVersioning;

/// <summary>
/// Assembly <see cref="Version"/> information that is calculated at build time and the static algorithms to calculate it
/// </summary>
[SuppressMessage("ReSharper", "UnusedMember.Global")]
public sealed record BuildVersion
{
    public Version Version { get; }

    public DateTimeOffset BuildDateTime { get; }

    /// <summary>
    /// Whether <see cref="BuildDateTime" />'s offset is the one the build actually ran at, rather
    /// than an assumed <see cref="TimeSpan.Zero" />.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Check this before calling <c>BuildDateTime.ToUniversalTime()</c>.</b> A stamp records
    /// <c>MMdd</c> and <c>HHmm</c> and no zone at all, so for an assembly carrying no zone token
    /// this type can only report the digits with a zero offset — a guess, and a silent one until
    /// <c>plans/00003</c>. This is <c>false</c> for every assembly built before that release, and
    /// for any file whose token is absent or unreadable.
    ///
    /// ⚠ Because this type is a <c>record</c>, the member takes part in equality: an assembly
    /// genuinely built at UTC is not equal to one whose zero offset is merely assumed, even though
    /// both report the same <see cref="BuildDateTime" />. That distinction is the whole purpose of
    /// this member, so it is deliberate rather than a side effect.
    /// </remarks>
    public bool BuildDateTimeZoneIsKnown { get; }

    public string BuildTime =>
        GetDateTimeAndTimeZone(BuildDateTime);

    public override string ToString() =>
        $"Version {Version} [built {BuildTime}]";

    /// <summary>
    /// Calculates a version based on the current build year, quarter, date, and time
    /// </summary>
    private BuildVersion()
    {
        Version = CalculateAbsoluteVersion(out var buildDateTimeOffset);
        BuildDateTime = buildDateTimeOffset;
        // Generated in this process, so the offset is this machine's rather than a guess. The same
        // holds for the two constructors below: one is handed a DateTimeOffset, which carries its
        // own offset, and the other reads the clock.
        BuildDateTimeZoneIsKnown = true;
    }

    /// <summary>
    /// Calculates a version from a pre-captured timestamp (e.g. from the BuildTimestamp MSBuild property)
    /// </summary>
    private BuildVersion(DateTimeOffset timestamp)
    {
        Version = CalculateAbsoluteVersion(out var buildDateTimeOffset, timestamp);
        BuildDateTime = buildDateTimeOffset;
        BuildDateTimeZoneIsKnown = true;
    }

    /// <summary>
    /// Calculates a version based on the specified `major version` with the remaining version parts relative to
    /// the specified `year of the first version` and the current build date and time
    /// </summary>
    private BuildVersion(UInt16 majorVersion, UInt16 yearOfFirstVersion)
    {
        Version = CalculateRelativeVersion(majorVersion, yearOfFirstVersion, out var buildDateTimeOffset);
        BuildDateTime = buildDateTimeOffset;
        BuildDateTimeZoneIsKnown = true;
    }

    /// <summary>
    /// Reads an version from the specified binary file when it is known that the version was auto-generated
    /// </summary>
    private BuildVersion(FileVersionInfo fileVersionInfo, int? yearOfFirstVersion)
    {
        var majorVersion = fileVersionInfo.FileMajorPart;
        var minorVersion = fileVersionInfo.FileMinorPart;
        var buildNumber = fileVersionInfo.FileBuildPart; //aka Build Number
        var buildRevision = fileVersionInfo.FilePrivatePart; //aka Revision

        var recordedOffset = TryReadZoneToken(fileVersionInfo.Comments, out var tokenOffset)
            ? tokenOffset
            : (TimeSpan?) null;

        if (!TryGetBuildDateTime(
                GetStampedYear(majorVersion, minorVersion, yearOfFirstVersion),
                buildNumber,
                buildRevision,
                recordedOffset,
                out var buildDateTime,
                out var zoneIsKnown))
        {
            throw new ArgumentException(
                $"The specified file version info does not contain a valid build number and/or revision: {fileVersionInfo}",
                nameof(fileVersionInfo));
        }

        Version = new Version(majorVersion, minorVersion, buildNumber, buildRevision);
        BuildDateTime = buildDateTime;
        BuildDateTimeZoneIsKnown = zoneIsKnown;
    }

    /// <summary>
    /// Recovers the calendar year the version was stamped in.
    /// </summary>
    private static int GetStampedYear(int majorVersion, int minorVersion, int? yearOfFirstVersion) =>
        yearOfFirstVersion.HasValue
            //the 'relative' algorithm was used
            ? minorVersion + yearOfFirstVersion.Value + 1
            //the 'absolute' algorithm was used
            : majorVersion;

    /// <summary>
    /// Decomposes the <c>MMdd</c> build number and <c>HHmm</c> revision back into a build date and
    /// time, returning false when they are not a stamp this type could have produced.
    /// </summary>
    /// <remarks>
    /// Arithmetic, not string parsing, and that is the whole point. Both parts are stored as
    /// integers, so any value below 1000 loses its leading zero: 08:45 is stamped as 0845 and comes
    /// back as 845. The previous implementation round-tripped through ToString() and
    /// DateTime.TryParseExact against the four-character "HHmm" format, so every build between
    /// 01:00 and 09:59 failed to parse; the result was discarded, so those builds silently read back
    /// as midnight. Going through a string also let the machine's culture choose the digits, and an
    /// out-of-range value reached the DateTimeOffset constructor and threw out of a Try method.
    /// </remarks>
    private static bool TryGetBuildDateTime(
        int year,
        int buildNumber,
        int buildRevision,
        TimeSpan? recordedOffset,
        out DateTimeOffset buildDateTime,
        out bool zoneIsKnown)
    {
        buildDateTime = default;
        zoneIsKnown = false;

        if (year < 1 || year > 9999
            || buildNumber < Constants.MinimumValueOfMMdd
            || buildRevision < Constants.MinimumValueOfHHmm)
        {
            return false;
        }

        var month = buildNumber / 100;
        var day = buildNumber % 100;
        var hour = buildRevision / 100;
        var minute = buildRevision % 100;

        if (month < 1 || month > 12
            || hour > 23
            || minute > 59)
        {
            return false;
        }

        if (day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return false;
        }

        var stamped = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        var offset = recordedOffset ?? TimeSpan.Zero;

        // The DateTimeOffset constructor validates the UTC instant, not the stamped one, so a stamp
        // at either end of the calendar throws once an offset moves that instant out of range.
        // Measured 2026-12-01 and DIRECTION-dependent: year 9999 going west throws while going east
        // does not, and year 1 the reverse. Year 1 is the reachable half - the relative overload
        // computes minorVersion + yearOfFirstVersion + 1, so a caller's small yearOfFirstVersion
        // reaches it on an assembly this package stamped, token and all. A Try method must not
        // throw, so the ZONE is dropped rather than the stamp; that also keeps this in agreement
        // with the lighter check in TryGetFromFile, which passes no offset at all.
        var utcTicks = stamped.Ticks - offset.Ticks;
        if (utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks)
        {
            offset = TimeSpan.Zero;
        }
        else
        {
            zoneIsKnown = recordedOffset.HasValue;
        }

        buildDateTime = new DateTimeOffset(stamped, offset);
        return true;
    }

    /// <summary>
    /// Reads the <c>(UTC±hh:mm)</c> token that <c>AssemblyInfoTemplate</c> appends to the assembly
    /// description, and so to the Win32 <c>Comments</c> resource this type reads back.
    /// </summary>
    /// <remarks>
    /// ⛔ <c>TryParseExact</c>, never <c>ParseExact</c>. Measured 2026-12-01: <c>ParseExact</c>
    /// throws <c>FormatException</c> for every string that is not an offset — an empty field,
    /// <c>"Z"</c>, or any other tool's description — and
    /// <see cref="TryGetFromFile(FileInfo, int?, out BuildVersion)" /> is public over an
    /// <b>arbitrary</b> file, so that would put a throw back into a <c>Try</c>.
    ///
    /// ⚠ The obvious <c>TimeSpan</c> parse is worse than failing outright:
    /// <c>TimeSpan.Parse("+06:00")</c> throws while <c>TimeSpan.Parse("-06:00")</c> <b>succeeds</b>,
    /// so it is half-working and would pass a suite written west of UTC. <c>zzz</c> reads both signs
    /// and rejects <c>+15:00</c> at the parse, which is why no range check follows it here.
    ///
    /// ⭐ The token is sought as a <c>(UTC…)</c> group rather than as the last whitespace-delimited
    /// field. A bare trailing offset would let a foreign assembly whose description merely ends in
    /// something <c>zzz</c> parses be reported with a confident wrong offset, and would break the
    /// moment anything were appended after it. A group stays findable either way.
    /// </remarks>
    private static bool TryReadZoneToken(string? comments, out TimeSpan offset)
    {
        offset = TimeSpan.Zero;

        if (string.IsNullOrEmpty(comments))
        {
            return false;
        }

        var prefixIndex = comments!.LastIndexOf(Formats.ZoneTokenPrefix, StringComparison.Ordinal);
        if (prefixIndex < 0)
        {
            return false;
        }

        var valueStart = prefixIndex + Formats.ZoneTokenPrefix.Length;
        var suffixIndex = comments.IndexOf(Formats.ZoneTokenSuffix, valueStart);
        if (suffixIndex < 0)
        {
            return false;
        }

        if (!DateTimeOffset.TryParseExact(
                comments.Substring(valueStart, suffixIndex - valueStart),
                Formats.ZoneOffset,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            return false;
        }

        offset = parsed.Offset;
        return true;
    }

    /// <summary>
    /// Reads an version from the specified binary file when the version was NOT auto-generated
    /// </summary>
    private BuildVersion(FileVersionInfo fileVersionInfo)
    {
        var majorVersion = fileVersionInfo.FileMajorPart;
        var minorVersion = fileVersionInfo.FileMinorPart;
        var buildNumber = fileVersionInfo.FileBuildPart; //aka Build Number
        var buildRevision = fileVersionInfo.FilePrivatePart; //aka Revision

        Version = new Version(majorVersion, minorVersion, buildNumber, buildRevision);
        BuildDateTime = DateTimeOffset.MinValue;
        // Not a stamp this type produced, so there is nothing truthful to say about its zone - and
        // MinValue's own offset is zero, which is exactly the assumption this member exists to flag.
        BuildDateTimeZoneIsKnown = false;
    }

    /// <inheritdoc cref="BuildVersion()" />
    public static BuildVersion Generate() => new();

    /// <inheritdoc cref="BuildVersion(DateTimeOffset)" />
    public static BuildVersion Generate(DateTimeOffset timestamp) => new(timestamp);

    /// <inheritdoc cref="BuildVersion(UInt16,UInt16)" />
    /// <remarks>
    /// ⛔ <c>internal</c> deliberately, per <c>plans/00002</c> decision 8: it has no caller, and a
    /// public member becomes a supported API the moment this assembly ships a <c>lib/</c>. The
    /// relative-version algorithm it reaches is still public through
    /// <see cref="TryGetFromFile(FileInfo, int?, out BuildVersion)" />.
    /// </remarks>
    internal static BuildVersion Generate(UInt16 majorVersion, UInt16 yearOfFirstVersion) => new(majorVersion, yearOfFirstVersion);

    /// <remarks>
    /// ⛔ <c>[NotNull]</c>, not <c>[NotNullWhen(true)]</c>: the value is non-null on <b>both</b>
    /// paths. A version this type does not recognise still answers the file's version parts, with
    /// <c>BuildDateTime</c> at <see cref="DateTimeOffset.MinValue"/> — deliberate, and asserted by
    /// <c>TryGetFromFile_UnrecognisedVersion_ReturnsFalseWithoutThrowing</c>. The weaker annotation
    /// would understate a guarantee already kept, and still leave a consumer reading those parts
    /// after a <c>false</c> reaching for a <c>!</c>. ⚠ The attribute itself comes from
    /// <c>../Compatibility/NullableAttributes.cs</c>, netstandard2.0 having none.
    /// </remarks>
    public static bool TryGetFromFile(FileInfo fileInfo, [NotNull] out BuildVersion? buildVersion) =>
        TryGetFromFile(fileInfo, null, out buildVersion);

    /// <inheritdoc cref="BuildVersion(FileVersionInfo,Nullable{int})" />
    /// <inheritdoc cref="TryGetFromFile(FileInfo, out BuildVersion)" path="/remarks" />
    public static bool TryGetFromFile(FileInfo fileInfo, int? yearOfFirstVersion, [NotNull] out BuildVersion? buildVersion)
    {
        if (fileInfo == null || !fileInfo.Exists)
        {
            throw new FileNotFoundException(fileInfo?.FullName ?? nameof(fileInfo));
        }
        var fileVersionInfo = FileVersionInfo.GetVersionInfo(fileInfo.FullName);

        // Validate before constructing rather than inside: the strict constructor throws, and a
        // Try method must report an unrecognised version by returning false, not by throwing.
        // No offset is passed here on purpose: this asks only whether the parts are a stamp, and a
        // recorded offset can never change that answer - the constructor drops a zone it cannot
        // apply rather than rejecting the stamp, so the two calls cannot disagree.
        var isAutoGenerated = TryGetBuildDateTime(
            GetStampedYear(fileVersionInfo.FileMajorPart, fileVersionInfo.FileMinorPart, yearOfFirstVersion),
            fileVersionInfo.FileBuildPart,
            fileVersionInfo.FilePrivatePart,
            recordedOffset: null,
            out _,
            out _);

        if (!isAutoGenerated)
        {
            buildVersion = new BuildVersion(fileVersionInfo);
            return false;
        }

        buildVersion = new BuildVersion(fileVersionInfo, yearOfFirstVersion);
        return true;
    }

    /// <summary>
    /// ISO-ordered date, 24-hour time, and a numeric UTC offset, all culture-invariant.
    /// </summary>
    /// <remarks>
    /// This string is embedded in the generated DirectoryBuildInfo.BuildRelease constant, which the
    /// README points consumers at for health and diagnostic endpoints. The previous
    /// ToShortDateString/ToLongTimeString pair and TimeZoneInfo.Local.StandardName were all
    /// locale-dependent, so the same commit produced a different string per build machine, that
    /// string could be non-ASCII on a non-English system, and a quote character from some locale
    /// would have broken the generated source outright, since the value is interpolated raw.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetDateTimeAndTimeZone(DateTimeOffset dateTimeOffset)
    {
        var date = dateTimeOffset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var time = dateTimeOffset.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        var utcOffset = dateTimeOffset.ToString(Formats.ZoneOffset, CultureInfo.InvariantCulture);
        return $"{date} {time} (UTC{utcOffset})";
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Version CalculateAbsoluteVersion(out DateTimeOffset buildTime, DateTimeOffset? timestamp = null)
    {
        buildTime = timestamp ?? DateTimeOffset.Now;

        //even though Version ctor accepts Int32 parameters,
        //each part must actually be 0-65535 (aka UInt16 or ushort)
        var majorVersion = buildTime.Year;
        var minorVersion = buildTime.GetQuarter();
        var (buildNumber, buildRevision) = GetBuildInfo(buildTime);

        return new Version(majorVersion, minorVersion, buildNumber, buildRevision);
    }

    /// <summary>
    /// Uses the specified `major version` and calculates the remaining version parts relative to the year of the first version
    /// and the current build date and time
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Version CalculateRelativeVersion(UInt16 majorVersion, UInt16 yearOfFirstVersion, out DateTimeOffset buildTime)
    {
        buildTime = DateTimeOffset.Now;

        if (yearOfFirstVersion > buildTime.Year)
        {
            throw new ArgumentException(
                $"'{nameof(yearOfFirstVersion)}' ({yearOfFirstVersion}) must not be in the future (current year: {buildTime.Year})",
                nameof(yearOfFirstVersion));
        }

        //even though Version ctor accepts Int32 parameters,
        //each part must actually be 0-65535 (aka UInt16 or ushort)
        var minorVersion = buildTime.Year - yearOfFirstVersion - 1;
        var (buildNumber, buildRevision) = GetBuildInfo(buildTime);

        return new Version(majorVersion, minorVersion, buildNumber, buildRevision);
    }

    /// <remarks>
    /// InvariantCulture is load-bearing, not tidiness: these two values become the Build and
    /// Revision parts of the assembly version. Without it the machine's culture chooses the
    /// calendar and the digits, so a non-Gregorian locale would derive a different month and day,
    /// and a locale with non-Latin digits would hand Convert.ToUInt16 something it cannot parse.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static VersionBuildInfo GetBuildInfo(DateTimeOffset buildTime) =>
        new(Convert.ToUInt16(buildTime.ToString(Formats.MonthAndDay, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
            Convert.ToUInt16(buildTime.ToString(Formats.HourAndMinute, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));

    private sealed record VersionBuildInfo(UInt16 Number, UInt16 Revision)
    {
        public UInt16 Number { get; } = Number;
        public UInt16 Revision { get; } = Revision;
    }

    private static class Constants
    {
        //0 is the minimum VALID value for the UInt16 of `HHmm`: midnight is 0000, and the whole
        //midnight hour runs 0 to 59. This was 100 under a comment claiming 0100 was the minimum,
        //which made every build made between 00:00 and 00:59 unreadable - TryGetFromFile returned
        //false for one and the strict constructor threw. The hour and minute ranges below are what
        //actually reject a revision that is not a time, 60 to 99 among them.
        public const UInt16 MinimumValueOfHHmm = 0;
        //101 is the minimum VALID value for the UInt16 of `MMdd` is 0101 (January 1st)
        public const UInt16 MinimumValueOfMMdd = 101;
    }
    private static class Formats
    {
        public const string MonthAndDay = "MMdd";
        public const string HourAndMinute = "HHmm";

        /// <summary>
        /// The <c>±hh:mm</c> numeric offset, which <see cref="GetDateTimeAndTimeZone" /> renders
        /// and <see cref="TryReadZoneToken" /> parses.
        /// </summary>
        public const string ZoneOffset = "zzz";

        //The zone token is "(UTC±hh:mm)": written by AssemblyInfoTemplate.GetZoneToken into the
        //assembly description, read back from the Win32 Comments resource by TryReadZoneToken. The
        //two must agree, and plans/00003 makes the shape a published format - the same group
        //BuildTime already renders, rather than a second spelling of one value.
        public const string ZoneTokenPrefix = "(UTC";
        public const char ZoneTokenSuffix = ')';
    }
}