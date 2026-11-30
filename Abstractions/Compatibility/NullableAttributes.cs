using System;

namespace System.Diagnostics.CodeAnalysis
{
    /// <summary>
    /// The BCL's <c>NotNullAttribute</c>, declared here because <b>netstandard2.0 does not carry
    /// it</b> — it arrived with .NET Core 3.0 / netstandard2.1. The compiler recognises these
    /// attributes by full name from any assembly, an <c>internal</c> copy included, which is what
    /// gives <c>BuildVersion.TryGetFromFile</c>'s nullable contract to consumers without taking a
    /// dependency.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b><c>internal</c>, and that is load-bearing.</b> Declared <c>public</c>, this would put a
    /// second <c>System.Diagnostics.CodeAnalysis.NotNullAttribute</c> on the compile-time surface of
    /// every consumer whose framework already has one — and two accessible types of the same full
    /// name are <c>CS0433</c>. Internal keeps it invisible to consumers: they see only
    /// <c>.Abstractions</c>' public surface, and the generator is an analyzer rather than a
    /// reference.
    /// </para>
    /// <para>
    /// ⚠ <b>It DOES collide inside this repository, and the test project is where.</b> Measured
    /// 2026-11-30, not assumed: the generator links this file (see the <c>Compile Include</c> items
    /// in the root csproj, which it needs because it compiles the same <c>BuildVersion.cs</c>) and
    /// grants <c>InternalsVisibleTo</c> to the test project, which targets net10.0 and so has the
    /// BCL's own copy. Naming the type there is
    /// <c>CS0433: The type 'NotNullAttribute' exists in both
    /// 'Bennewitz.Ninja.AutoVersioning.SourceGenerators' and 'System.Runtime'</c>.
    /// </para>
    /// <para>
    /// ⛔ <b>So a test may not write <c>typeof(NotNullAttribute)</c>.</b>
    /// <c>BuildVersionFromFileTests.TryGetFromFile_PromisesItsOutParameterIsNeverNull</c> matches the
    /// attribute by its full name instead, and says so. The maintainer accepted this collision on
    /// 2026-11-30, over the alternatives of dropping the annotation or guarding it with <c>#if</c>
    /// in the CalVer reference implementation: it is a loud compile error with an explicit message,
    /// not a silent trap.
    /// </para>
    /// <para>
    /// ⭐ Only the one attribute this repository uses is declared. Mirroring the whole family
    /// (<c>MaybeNull</c>, <c>NotNullWhen</c>, <c>MemberNotNull</c> …) would be a maintenance surface
    /// for contracts nothing here states.
    /// </para>
    /// </remarks>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue,
        Inherited = false)]
    internal sealed class NotNullAttribute : Attribute
    {
    }
}
