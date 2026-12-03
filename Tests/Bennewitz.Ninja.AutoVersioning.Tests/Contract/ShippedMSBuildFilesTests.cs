using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bennewitz.Ninja.AutoVersioning.SourceGenerators;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bennewitz.Ninja.AutoVersioning.Tests.Contract;

/// <summary>
/// Guards the two files NuGet imports into a consumer — <c>Build.props</c> and
/// <c>Build.targets</c> — against the generator they exist to serve. Both contracts below are
/// pairings that this repository's own build can satisfy while a consumer's cannot, which is why
/// neither had a guard before 2026-12-03.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>These are the cheap half of two invariants.</b> The expensive half is
/// <c>Incremental/</c>, which builds a real consumer and now holds it to its exit code, so a missed
/// attribute suppression surfaces there as the <c>CS0579</c> it really is. That is the honest guard;
/// these run in milliseconds and name the offending attribute or property directly, so the inner
/// loop does not have to wait two minutes to learn which one it was.
/// </para>
/// <para>
/// ⛔ <b>The property pairing has no expensive half at all.</b> A <c>CompilerVisibleProperty</c>
/// that no longer matches the key the generator reads produces no error anywhere: the generator
/// simply sees the property as absent and takes its default. Nothing fails, nothing is logged, and
/// the consumer is stamped with a default it never asked for. This test is the only thing that can
/// catch it.
/// </para>
/// </remarks>
[TestClass]
public sealed class ShippedMSBuildFilesTests
{
    /// <summary>
    /// Attributes the generator emits that the SDK has no <c>GenerateAssembly*Attribute</c> switch
    /// for, so there is nothing to suppress and no collision to cause.
    /// </summary>
    /// <remarks>
    /// <c>AssemblyMetadata</c> is <c>AllowMultiple = true</c>, so even if the SDK did emit one it
    /// could not produce <c>CS0579</c>. Anything added here needs that same kind of reason: the
    /// default for an emitted attribute is that it must be suppressed.
    /// </remarks>
    private static readonly string[] AttributesTheSdkNeverGenerates = ["AssemblyMetadata"];

    /// <summary>
    /// Every attribute the generator puts in the consumer's compilation is turned off in
    /// <c>Build.targets</c>, so the SDK does not also generate it.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>Measured 2026-12-03:</b> <c>AssemblyInfoSyntaxFactory</c> carries finished builders for
    /// five attributes the template does not currently emit — <c>AssemblyTitle</c>,
    /// <c>AssemblyTrademark</c>, <c>AssemblyDefaultAlias</c>, <c>AssemblyCulture</c> and
    /// <c>AssemblyFlags</c> — and <c>AssemblyTitle</c> is one the SDK generates by default. Wiring
    /// it into <c>GetAttributeList</c>, the single most natural future change to that file, breaks
    /// <b>every consumer's build</b> with <c>CS0579 Duplicate 'AssemblyTitle' attribute</c> while
    /// this repository's own build stays green, because the collision happens in the consumer's
    /// compilation and not in ours.
    /// </remarks>
    [TestMethod]
    public void Every_emitted_attribute_is_suppressed_in_the_shipped_targets()
    {
        HashSet<string> emitted = EmittedAttributeNames();
        HashSet<string> suppressed = SuppressedAttributeNames();

        Assert.IsTrue(emitted.Count > 0, "No attribute was read out of the generated source, so nothing here was checked.");

        string[] unsuppressed =
        [
            .. emitted
                .Except(suppressed)
                .Except(AttributesTheSdkNeverGenerates, StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
        ];

        if (unsuppressed.Length > 0)
        {
            Assert.Fail(
                "The generator emits " + string.Join(", ", unsuppressed) + ", which Build.targets does "
                + "not turn off. If the SDK generates it too, add <Generate" + unsuppressed[0]
                + "Attribute>false</Generate" + unsuppressed[0] + "Attribute> to Build.targets in this "
                + "same change: every consumer would otherwise fail with CS0579. If the SDK has no "
                + "switch for it, add it to AttributesTheSdkNeverGenerates with the reason.");
        }
    }

    /// <summary>
    /// Nothing is turned off that the generator does not replace, which would leave the consumer
    /// with neither attribute.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>This direction fails silently and in the consumer only.</b> An over-broad suppression
    /// strips an SDK attribute and puts nothing in its place, so the consumer's assembly simply
    /// lacks it — no error, no warning, and nothing this repository builds would notice.
    /// </remarks>
    [TestMethod]
    public void Nothing_is_suppressed_that_the_generator_does_not_emit()
    {
        HashSet<string> emitted = EmittedAttributeNames();
        HashSet<string> suppressed = SuppressedAttributeNames();

        Assert.IsTrue(suppressed.Count > 0, "Build.targets suppresses nothing, so nothing here was checked.");

        string[] orphaned = [.. suppressed.Except(emitted).Order(StringComparer.Ordinal)];

        Assert.IsTrue(
            orphaned.Length == 0,
            "Build.targets turns off " + string.Join(", ", orphaned) + ", which the generator does not "
            + "emit. The consumer therefore gets neither the SDK's attribute nor ours — silently, in "
            + "its assembly only. Either emit it or stop suppressing it.");
    }

    /// <summary>
    /// Every property <c>Build.props</c> makes compiler-visible is one the generator actually reads.
    /// </summary>
    [TestMethod]
    public void Every_compiler_visible_property_is_read_by_the_generator()
    {
        HashSet<string> declared = CompilerVisibleProperties();
        HashSet<string> read = PropertiesTheGeneratorReads();

        Assert.IsTrue(declared.Count > 0, "Build.props declares no CompilerVisibleProperty, so nothing here was checked.");

        string[] unread = [.. declared.Except(read).Order(StringComparer.Ordinal)];

        Assert.IsTrue(
            unread.Length == 0,
            "Build.props makes " + string.Join(", ", unread) + " compiler-visible, but no "
            + "build_property.<name> in AssemblyInfoGenerator reads it. Either the generator lost the "
            + "read or the declaration is stale.");
    }

    /// <summary>
    /// Every <c>build_property.*</c> the generator reads is declared in <c>Build.props</c>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>This is the silent one, and it is the reason this file exists.</b> A key the generator
    /// reads without a matching <c>CompilerVisibleProperty</c> is simply absent from
    /// <c>GlobalOptions</c>: <c>TryGetValue</c> returns false and the generator takes its default —
    /// the clock for a timestamp, <c>"Release"</c> for a configuration, <c>null</c> for a company.
    /// No diagnostic, no warning, nothing in any log. The consumer is stamped with a default it
    /// never chose, and the only symptom is a wrong value in a shipped assembly.
    /// </remarks>
    [TestMethod]
    public void Every_property_the_generator_reads_is_compiler_visible()
    {
        HashSet<string> declared = CompilerVisibleProperties();
        HashSet<string> read = PropertiesTheGeneratorReads();

        Assert.IsTrue(read.Count > 0, "No build_property key was found in the generator, so nothing here was checked.");

        string[] undeclared = [.. read.Except(declared).Order(StringComparer.Ordinal)];

        Assert.IsTrue(
            undeclared.Length == 0,
            "AssemblyInfoGenerator reads " + string.Join(", ", undeclared) + ", which Build.props does "
            + "not declare as a CompilerVisibleProperty. The generator will read it as absent and take "
            + "its default, in silence, in every consumer.");
    }

    /// <summary>
    /// The attribute names in the source the generator hands a consumer's compiler, as it names them
    /// — <c>Attribute&lt;T&gt;</c> emits <c>T</c> without its <c>Attribute</c> suffix.
    /// </summary>
    /// <remarks>
    /// Read from the generated syntax tree rather than from the template's source, so it is the
    /// emitted result that is checked and not a restatement of how it was built.
    /// </remarks>
    private static HashSet<string> EmittedAttributeNames()
    {
        // Every optional argument supplied, so an attribute emitted only on one branch is still seen.
        CompilationUnitSyntax generated = AssemblyInfoTemplate.Generate(
            BuildVersion.Generate(new DateTimeOffset(2026, 4, 29, 8, 45, 0, TimeSpan.Zero)),
            buildConfiguration: "Release",
            company: "Acme Corp",
            product: "Acme App",
            commitHash: "2eee1a72cec7d15e725f0433bee374fd7b682c1e",
            publicVersion: "1.2.3",
            copyrightHolder: "Acme Corp");

        return
        [
            .. generated.AttributeLists
                .SelectMany(attributeList => attributeList.Attributes)
                .Select(attribute => attribute.Name.ToString())
        ];
    }

    /// <summary>
    /// The attributes <c>Build.targets</c> turns off, named as the generated source names them:
    /// <c>GenerateAssemblyTitleAttribute</c> answers for <c>AssemblyTitle</c>.
    /// </summary>
    private static HashSet<string> SuppressedAttributeNames()
    {
        MatchCollection matches = Regex.Matches(
            Read("Build.targets"),
            @"<Generate(?<name>\w+)Attribute>\s*false\s*</Generate\k<name>Attribute>",
            RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

        return [.. matches.Select(match => match.Groups["name"].Value)];
    }

    /// <summary>The properties <c>Build.props</c> makes visible to the compiler.</summary>
    private static HashSet<string> CompilerVisibleProperties()
    {
        MatchCollection matches = Regex.Matches(
            Read("Build.props"),
            @"<CompilerVisibleProperty\s+Include=""(?<name>[^""]+)""",
            RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

        return [.. matches.Select(match => match.Groups["name"].Value)];
    }

    /// <summary>
    /// The <c>build_property.*</c> keys <c>AssemblyInfoGenerator</c> reads, from its source.
    /// </summary>
    /// <remarks>
    /// The identifier after the dot is required, so the file's own comment about the
    /// <c>"build_property."</c> prefix is not mistaken for a read.
    /// </remarks>
    private static HashSet<string> PropertiesTheGeneratorReads()
    {
        MatchCollection matches = Regex.Matches(
            Read("AssemblyInfoGenerator.cs"),
            @"""build_property\.(?<name>\w+)""",
            RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

        return [.. matches.Select(match => match.Groups["name"].Value)];
    }

    private static string Read(string fileName)
    {
        string path = Path.Combine(RepoRoot(), fileName);
        Assert.IsTrue(File.Exists(path), fileName + " is missing, so nothing here was checked.");

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Walks up from the test assembly to the directory holding <c>packages.push</c>, so the tests do
    /// not depend on the working directory a runner happens to choose. A private copy rather than a
    /// shared helper, because the one in <c>PackagingTests</c> came from the bbpkg template and is
    /// kept comparable to it.
    /// </summary>
    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "packages.push")))
        {
            directory = directory.Parent;
        }

        Assert.IsNotNull(directory, "No directory above the test assembly holds packages.push.");
        return directory.FullName;
    }
}
