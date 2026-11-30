using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;

namespace Catchy
{
    public static partial class AsserterExtensions
    {
        /// <summary>Starts assertions for a <see cref="Guid"/> value.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<Guid> That(this Asserter a, Guid value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);
    }

    public static class GuidAssertExtensions
    {
        /// <summary>Asserts that the value is <see cref="Guid.Empty"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<Guid> IsEmpty(this ValueAssertions<Guid> a)
        {
            a.Link("IsEmpty");
            a.Op(x => CheckOperation.Sync(() => x.GetValue() == Guid.Empty, () => $"Expected an empty Guid, but was {x.GetValue()}", x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the value is not <see cref="Guid.Empty"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<Guid> IsNotEmpty(this ValueAssertions<Guid> a)
        {
            a.Link("IsNotEmpty");
            a.Op(x => CheckOperation.Sync(() => x.GetValue() != Guid.Empty, () => "Expected a non-empty Guid, but it was empty", x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the RFC 4122 version of the value (4 for <see cref="Guid.NewGuid"/>, 7 for time-ordered ones).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<Guid> HasVersion(this ValueAssertions<Guid> a, int version,
            [CallerArgumentExpression(nameof(version))] string? expr = null)
        {
            a.Link("HasVersion", expr);
            a.Op(x => CheckOperation.Sync(
                () => VersionOf(x.GetValue()) == version,
                () => $"Expected a version {version} Guid, but {x.GetValue()} is version {VersionOf(x.GetValue())}",
                x.IsSkipped(), expected: version));
            return a;
        }

        // The version is the high nibble of time_hi_and_version, which ToByteArray stores little-endian at bytes 6-7.
        private static int VersionOf(Guid value) => value.ToByteArray()[7] >> 4;
    }
}
