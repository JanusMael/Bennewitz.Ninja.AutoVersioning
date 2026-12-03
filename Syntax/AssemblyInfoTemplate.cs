using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Bennewitz.Ninja.AutoVersioning.SourceGenerators;

public static class AssemblyInfoTemplate
{
    public static CompilationUnitSyntax Generate(
        BuildVersion buildVersion,
        string buildConfiguration,
        string company,
        string product,
        string? commitHash,
        string? publicVersion,
        string? copyrightHolder = null
    ) =>
        SyntaxFactory.CompilationUnit()
            .WithUsings(
                SyntaxExtensions.UsingNamespaces(
                    SyntaxExtensions.GeneratedCodeHeaderComment(product, buildVersion.Version),
                    typeof(AssemblyVersionAttribute).Namespace ?? string.Empty,
                    typeof(GeneratedCodeAttribute).Namespace ?? string.Empty,
                    typeof(InternalsVisibleToAttribute).Namespace ?? string.Empty
                    )
            )
            .WithAttributeLists(
                GetAttributeList(
                    buildVersion,
                    buildConfiguration,
                    company,
                    product,
                    commitHash,
                    publicVersion,
                    copyrightHolder
                )
            );

    private static SyntaxList<AttributeListSyntax> GetAttributeList(
        BuildVersion buildVersion,
        string buildConfiguration,
        string company,
        string product,
        string? commitHash,
        string? publicVersion,
        string? copyrightHolder = null)
    {
        var list = new List<AttributeListSyntax>(
            new[]
            {
                AssemblyInfoSyntaxFactory.Manifest
                    .Description($"Assembly Version: {buildVersion.Version} {GetZoneToken(buildVersion)}"),
                AssemblyInfoSyntaxFactory.Manifest
                    .Configuration(buildConfiguration),
                AssemblyInfoSyntaxFactory.Informational
                    .Company(company),
                AssemblyInfoSyntaxFactory.Informational
                    .Product($"{product} v{buildVersion.Version}"),
                AssemblyInfoSyntaxFactory.Informational
                    .Copyright($"Copyright {buildVersion.BuildDateTime.Year}{(string.IsNullOrWhiteSpace(copyrightHolder) ? "" : $" {copyrightHolder}")} [{buildConfiguration}]"),
                AssemblyInfoSyntaxFactory.Identity
                    .Version(buildVersion.Version),
                AssemblyInfoSyntaxFactory.Informational
                    .FileVersion(buildVersion.Version),
                AssemblyInfoSyntaxFactory.Informational
                    .Version(GetBuildName(commitHash)),
            });

        if (commitHash != null && !string.IsNullOrWhiteSpace(commitHash))
        {
            list.Add(
                AssemblyInfoSyntaxFactory.Informational
                        .Metadata("CommitSha", commitHash)
                );
            list.Add(
                AssemblyInfoSyntaxFactory.Informational
                        .Metadata("GITHUB_SHA", commitHash)
                );
        }

        // 'publicVersion' receives the value of the PublicVersion MSBuild property, which consumers
        // map from their own CI environment variable in Directory.Build.props.
        if (!string.IsNullOrWhiteSpace(publicVersion))
        {
#pragma warning disable CS8604 // Possible null reference argument.
            list.Add(
                AssemblyInfoSyntaxFactory.Informational
                        .Metadata("PublicVersion", publicVersion)
#pragma warning restore CS8604 // Possible null reference argument.
            );
        }

        return list.ToSyntaxList();
    }

    /// <summary>
    /// Renders the build machine's UTC offset as the <c>(UTC±hh:mm)</c> token that
    /// <c>BuildVersion.TryGetFromFile</c> reads back out of the Win32 <c>Comments</c> resource.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A self-identifying <c>(UTC…)</c> group, never a bare trailing offset.</b> A stamp
    /// records <c>MMdd</c>/<c>HHmm</c> and no zone, so without this the reader can only assume
    /// <see cref="System.TimeSpan.Zero" /> — which is what <c>plans/00003</c> exists to fix. A bare
    /// offset would make the reader's rule "the last whitespace-delimited field", and then a foreign
    /// assembly whose description merely ends in something <c>zzz</c> parses would be reported with
    /// a confident wrong offset. The parenthesised form also matches how
    /// <c>BuildVersion.BuildTime</c> already renders an offset, rather than inventing a second
    /// format for the same value in a sibling field.
    ///
    /// ⚠ <see cref="CultureInfo.InvariantCulture" /> is load-bearing, as everywhere else on this
    /// path: the digits must not come from the build machine's culture.
    /// </remarks>
    private static string GetZoneToken(BuildVersion buildVersion) =>
        $"(UTC{buildVersion.BuildDateTime.ToString("zzz", CultureInfo.InvariantCulture)})";

    /// <summary>
    /// Builds the <see cref="AssemblyInformationalVersionAttribute" /> value:
    /// <c>Built with (heart) {commitHash}</c>, or just <c>Built with (heart)</c> when no commit
    /// hash was supplied.
    /// </summary>
    /// <remarks>
    /// The U+2665 is deliberate branding, not corruption. It is stored as UTF-16 in the Win32
    /// <c>ProductVersion</c> resource and round-trips intact through
    /// <c>FileVersionInfo.GetVersionInfo(...).ProductVersion</c>, which compares equal to the runtime
    /// attribute. Guarded by <c>AssemblyInfoTemplateTests</c>, which pins the exact text and rejects
    /// control characters, replacement characters and lone surrogates, so genuine mojibake still
    /// fails the build while the heart is allowed through.
    /// </remarks>
    private static string GetBuildName(string? commitHash)
    {
        // IsNullOrWhiteSpace, not IsNullOrEmpty, to match the guard on the CommitSha/GITHUB_SHA
        // metadata attributes above: a CI variable that expanded to blanks must take the same
        // branch in both places, rather than emitting a heart trailed by the blank value.
        if (string.IsNullOrWhiteSpace(commitHash))
        {
            return "Built with ♥";
        }

        return $"Built with ♥ {commitHash}";
    }
}
