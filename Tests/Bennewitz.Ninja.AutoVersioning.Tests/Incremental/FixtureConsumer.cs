using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Bennewitz.Ninja.AutoVersioning.SourceGenerators;

namespace Bennewitz.Ninja.AutoVersioning.Tests.Incremental;

/// <summary>
/// A copy of <c>Tests/fixtures/incremental</c> outside the repository, completed and built the way
/// NuGet would arrange this package for a consumer, with each project's <c>CoreCompile</c> decision
/// read back out of MSBuild's own detailed log.
/// </summary>
/// <remarks>
/// The copy has to leave the repository: the root <c>Directory.Build.props</c>,
/// <c>Directory.Packages.props</c> and <c>Directory.Build.targets</c> would otherwise reach it, and
/// the fixture would measure this repository's build rather than a consumer's.
/// </remarks>
internal sealed class FixtureConsumer : IDisposable
{
    /// <summary>Every project in the fixture, by the name MSBuild logs it under.</summary>
    internal static readonly string[] AllProjects = ["Core.csproj", "Model.csproj", "App.csproj", "Leaf.csproj"];

    private FixtureConsumer(string root) => Root = root;

    internal string Root { get; }

    internal string Solution => Path.Combine(Root, "incremental.slnx");

    internal string LeafProject => Path.Combine(Root, "src", "Leaf", "Leaf.csproj");

    /// <summary>
    /// Copies the fixture out, renames every <c>.template</c> away, and writes the two files NuGet
    /// would import: the props where <c>Microsoft.Common.props</c> reads them, before the SDK gives
    /// <c>Configuration</c> its default, and the targets after the project body.
    /// </summary>
    internal static FixtureConsumer Create()
    {
        var destination = Path.Combine(
            Path.GetTempPath(),
            "bnav-incremental-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..8]);

        CopyDirectory(FixtureSource, destination);

        foreach (var template in Directory.GetFiles(destination, "*.template", SearchOption.AllDirectories))
        {
            File.Move(template, template[..^".template".Length]);
        }

        // The fixture's own AI-facing files are documentation, not part of a consumer.
        foreach (var name in new[] { "AGENTS.md", "CLAUDE.md" })
        {
            var path = Path.Combine(destination, name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        File.WriteAllText(Path.Combine(destination, "Directory.Build.props"), DirectoryBuildProps());
        File.WriteAllText(Path.Combine(destination, "Directory.Build.targets"), DirectoryBuildTargets());

        return new FixtureConsumer(destination);
    }

    /// <summary>
    /// Runs <c>dotnet</c> over the fixture and returns everything it wrote, failing the test unless
    /// the invocation succeeded. Node reuse is off so no state survives between builds, and a single
    /// node keeps the log sequential, which is what makes a decision attributable to the project
    /// whose header preceded it.
    /// </summary>
    internal string Run(string verb, string target, params string[] extraArguments) =>
        Invoke(verb, target, mustSucceed: true, extraArguments);

    /// <summary>
    /// Builds the whole fixture solution, which must succeed.
    /// </summary>
    internal string Build(params string[] extraArguments) =>
        Invoke("build", Solution, mustSucceed: true, extraArguments);

    /// <summary>
    /// Builds the whole fixture solution, which must <b>fail</b> — for the two cases that exist to
    /// prove a malformed <c>BuildTimestamp</c> is refused rather than accepted.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Naming the expected outcome is not ceremony; it is the whole guard.</b> Both reporters
    /// are errors — <c>BNAV05</c> is <c>DiagnosticSeverity.Error</c> and the <c>Build.props</c>
    /// reporter is an <c>&lt;Error&gt;</c> task — so these two builds must come back non-zero. If
    /// one ever succeeds, the refusal silently stopped working and the assertions below it would
    /// still find their strings in the log.
    /// </remarks>
    internal string BuildExpectingFailure(params string[] extraArguments) =>
        Invoke("build", Solution, mustSucceed: false, extraArguments);

    /// <summary>
    /// Runs <c>dotnet</c> over the fixture and holds it to <paramref name="mustSucceed" />.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>The exit code is checked here because nothing above it can.</b> Every <c>FIXTURE-*</c>
    /// value these tests read is reported by a target with <c>BeforeTargets="CoreCompile"</c>, so it
    /// is printed <b>before</b> the compiler runs: a consumer build that dies in <c>CoreCompile</c>
    /// still writes every string the assertions look for, and the test passes.
    /// </para>
    /// <para>
    /// ⚠ <b>Measured 2026-12-03</b>, by wiring the already-written <c>AssemblyTitle</c> builder into
    /// <c>AssemblyInfoTemplate</c> — the most natural future change to that file, and one the SDK
    /// also generates. The fixture consumer failed with <c>CS0579 Duplicate 'AssemblyTitle'</c>, and
    /// <c>AWellFormedStamp_ReportsNothing</c> passed anyway, as did all fourteen
    /// <c>AssemblyInfoTemplateTests</c>. Seven other tests did go red, so the suite as a whole
    /// noticed — but with messages about undecided projects and a missing <c>Leaf.dll</c> that name
    /// neither the compiler error nor its cause. ⭐ <b>That is the cost this pays down:</b> the
    /// inner loop the project's own <c>Tests/AGENTS.md</c> recommends is <c>--filter</c>, and a
    /// filtered run of a blind test is green while CI is red.
    /// </para>
    /// </remarks>
    private string Invoke(string verb, string target, bool mustSucceed, string[] extraArguments)
    {
        var arguments = new List<string> { verb, target, "-v:detailed", "-nodeReuse:false", "-m:1" };
        arguments.AddRange(extraArguments);

        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        // MSBUILDDISABLENODEREUSE belts the -nodeReuse:false braces; a reused node can hold a stale
        // evaluation of Build.props, which is exactly the file under test.
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("dotnet did not start.");

        var output = new StringBuilder();
        output.Append(process.StandardOutput.ReadToEnd());
        output.Append(process.StandardError.ReadToEnd());
        process.WaitForExit();

        var log = output.ToString();
        var command = "dotnet " + verb + " " + string.Join(' ', extraArguments);

        if (mustSucceed && process.ExitCode != 0)
        {
            Assert.Fail(
                $"The fixture consumer build failed (exit code {process.ExitCode}), so whatever this "
                + "test read next came from a build that never finished compiling. Reported errors:"
                + Environment.NewLine + Errors(log)
                + Environment.NewLine + "The command was: " + command);
        }

        if (!mustSucceed && process.ExitCode == 0)
        {
            Assert.Fail(
                "The fixture consumer build SUCCEEDED, and this test exists because it must fail: a "
                + "malformed BuildTimestamp has to be refused rather than accepted. The command was: "
                + command);
        }

        return log;
    }

    /// <summary>
    /// The error lines of a build log, which is what makes a failure here diagnosable rather than a
    /// wall of <c>-v:detailed</c> output.
    /// </summary>
    private static string Errors(string log)
    {
        string[] errors =
        [
            .. log.Split('\n')
                .Select(line => line.Trim())
                .Where(line =>
                    line.Contains(": error ", StringComparison.Ordinal)
                    || line.StartsWith("error ", StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .Take(10)
        ];

        return errors.Length == 0
            ? "  (nothing in the log matched an MSBuild or compiler error line.)"
            : string.Join(Environment.NewLine, errors.Select(error => "  " + error));
    }

    /// <summary>
    /// Reads a property by evaluation alone — <c>dotnet msbuild -getProperty</c> runs no target, so
    /// this is what tooling sees, and what a check living only in a target would never reach.
    /// </summary>
    internal string Evaluate(string property, params string[] extraArguments) =>
        EvaluateMany([property], extraArguments)[property];

    /// <summary>
    /// The same evaluation, answering several properties from one invocation of <c>dotnet</c>.
    /// </summary>
    /// <remarks>
    /// Starting the process is nearly all an evaluation costs, and <c>-getProperty</c> may be
    /// repeated: MSBuild then answers them together under one <c>Properties</c> object. A test
    /// wanting two properties for one stamp should ask once rather than twice.
    /// </remarks>
    internal Dictionary<string, string> EvaluateMany(
        IReadOnlyList<string> properties,
        params string[] extraArguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(LeafProject);

        foreach (var property in properties)
        {
            startInfo.ArgumentList.Add("-getProperty:" + property);
        }

        startInfo.ArgumentList.Add("-nologo");

        foreach (var argument in extraArguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("dotnet did not start.");

        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();

        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var property in properties)
        {
            // The name is anchored to its opening quote, so asking for AutoVersion never reads the
            // value of AutoPackageVersion, which ends with the same characters.
            var match = Regex.Match(
                output,
                "\"" + Regex.Escape(property) + "\":\\s*\"(?<value>[^\"]*)\"",
                RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

            values[property] = match.Success ? match.Groups["value"].Value : output.Trim();
        }

        return values;
    }

    /// <summary>
    /// The projects MSBuild compiled, and every project it reached a <c>CoreCompile</c> decision for.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three line shapes carry a decision and <b>none of them names its project</b>, so the log is
    /// read in order and each decision belongs to the project named most recently:
    /// </para>
    /// <list type="bullet">
    /// <item><c>Building target "CoreCompile" completely.</c> — it ran</item>
    /// <item><c>Skipping target "CoreCompile" because all output files are up-to-date…</c> — the
    /// ordinary skip, and the one that matters here</item>
    /// <item><c>Target "CoreCompile" skipped. Previously built successfully.</c> — a second request
    /// for a project already built in this same build</item>
    /// </list>
    /// <para>
    /// Only the first of those is preceded by a <c>Target "CoreCompile" in file … from project "X"</c>
    /// header, because MSBuild writes that header only when a target actually runs. So the project is
    /// tracked from <i>any</i> line naming one, which at detailed verbosity is almost every line.
    /// A project can be asked twice in one build, which is why this answers in sets rather than
    /// counts: what matters is whether a project compiled at all.
    /// </para>
    /// </remarks>
    internal static (HashSet<string> Compiled, HashSet<string> Decided) ReadCompileDecisions(string log)
    {
        // No closing quote in the pattern: [^"]+ already stops at one, and a trailing quote would
        // collide with the raw string's own delimiter.
        var projectNamed = new Regex(
            """project "(?<project>[^"]+\.csproj)""",
            RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

        var compiled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var decided = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = (string?)null;

        foreach (var line in log.Split('\n'))
        {
            var match = projectNamed.Match(line);
            if (match.Success)
            {
                current = Path.GetFileName(match.Groups["project"].Value);
            }

            if (current is null)
            {
                continue;
            }

            if (line.Contains("Building target \"CoreCompile\" completely", StringComparison.Ordinal))
            {
                compiled.Add(current);
                decided.Add(current);
            }
            else if (line.Contains("Skipping target \"CoreCompile\" because", StringComparison.Ordinal)
                  || line.Contains("Target \"CoreCompile\" skipped", StringComparison.Ordinal))
            {
                decided.Add(current);
            }
        }

        return (compiled, decided);
    }

    /// <summary>Reads the value a report target printed, so a missing report fails rather than reading as empty.</summary>
    internal static string ReadReportedValue(string log, string key)
    {
        var match = Regex.Match(
            log,
            Regex.Escape(key) + @"=\[(?<value>[^\]]*)\]",
            RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant);

        return match.Success
            ? match.Groups["value"].Value
            : throw new InvalidOperationException($"The fixture never reported '{key}'. The build output was:{Environment.NewLine}{log}");
    }

    private static string FixtureSource
    {
        get
        {
            var path = Path.Combine(RepositoryRoot, "Tests", "fixtures", "incremental");
            return Directory.Exists(path)
                ? path
                : throw new DirectoryNotFoundException($"The incremental fixture is missing from '{path}'.");
        }
    }

    /// <summary>Walks up from the test assembly until the generator's own project file appears.</summary>
    /// <remarks>
    /// <c>internal</c> rather than private because <c>Packaging/PackagedConsumerTests.cs</c> builds
    /// its own fixture and needs the same three things this class needs: the repository root, the
    /// generator assembly, and a directory copy. A third walk up the tree is a third thing to get
    /// wrong when the layout moves.
    /// </remarks>
    internal static string RepositoryRoot
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Bennewitz.Ninja.AutoVersioning.csproj")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException(
                $"Walked up from '{AppContext.BaseDirectory}' without finding Bennewitz.Ninja.AutoVersioning.csproj.");
        }
    }

    /// <summary>The generator this test run built, loaded by the fixture's compiler as a consumer would.</summary>
    internal static string GeneratorAssembly =>
        typeof(AssemblyInfoGenerator).Assembly.Location;

    private static string DirectoryBuildProps() =>
        $"""
        <Project>

          <!-- Where NuGet imports this package's props: before the SDK's Configuration default. -->
          <Import Project="{Path.Combine(RepositoryRoot, "Build.props")}" />

          <PropertyGroup>
            <!-- Captured here, so it is what Build.props itself saw rather than the SDK's default. -->
            <ConfigurationAtPackagePropsTime>$(Configuration)</ConfigurationAtPackagePropsTime>

            <GenerateAutoVersionedAssemblyInfo>true</GenerateAutoVersionedAssemblyInfo>
            <AssemblyCompany>FixtureCo</AssemblyCompany>
            <AssemblyProduct>FixtureProduct</AssemblyProduct>
          </PropertyGroup>

          <ItemGroup>
            <Analyzer Include="{GeneratorAssembly}" />
          </ItemGroup>

          <Target Name="ReportFixtureProperties" BeforeTargets="CoreCompile">
            <Message Importance="High" Text="FIXTURE-CONFIGURATION=[$(ConfigurationAtPackagePropsTime)]" />
            <Message Importance="High" Text="FIXTURE-STAMP=[$(BuildTimestamp)]" />
            <Message Importance="High" Text="FIXTURE-AUTOVERSION=[$(AutoVersion)]" />
            <Message Importance="High" Text="FIXTURE-AUTOPACKAGEVERSION=[$(AutoPackageVersion)]" />
          </Target>

        </Project>
        """;

    private static string DirectoryBuildTargets() =>
        $"""
        <Project>

          <!-- Where NuGet imports this package's targets: after the project body. -->
          <Import Project="{Path.Combine(RepositoryRoot, "Build.targets")}" />

        </Project>
        """;

    internal static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);

        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        }

        foreach (var directory in Directory.GetDirectories(source))
        {
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A build server can still hold a handle. A temp directory left behind is not a failure.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
