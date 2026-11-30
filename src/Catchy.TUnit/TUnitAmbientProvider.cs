using System.Diagnostics.CodeAnalysis;
using System.Threading;
using TUnit.Core;

namespace Catchy.TUnit
{
    /// <summary>
    /// Keeps one ambient <see cref="StatefulAsserter"/> per TUnit test, in the test's <see cref="TestContext.StateBag"/>.
    /// The test's hooks and body, and every thread they continue on after an await, see the same asserter.
    /// Code that runs outside a test (assembly or class hooks) gets an asserter scoped to its async flow.
    /// </summary>
    public sealed class TUnitAmbientProvider : IAmbientAsserterProvider
    {
        private const string StateBagKey = "Catchy.StatefulAsserter";

        private readonly AsyncLocal<StatefulAsserter?> _outsideTest = new();

        public StatefulAsserter GetOrCreateStateful()
        {
            var test = TestContext.Current;
            if (test is null)
                return _outsideTest.Value ??= AmbientAsserterSource.Stateful.Factory();
            return test.StateBag.GetOrAdd(StateBagKey, _ => AmbientAsserterSource.Stateful.Factory());
        }

        public StatefulAsserter? TryGetStateful()
        {
            var test = TestContext.Current;
            if (test is null)
                return _outsideTest.Value;
            return test.StateBag.TryGetValue<StatefulAsserter>(StateBagKey, out var asserter) ? asserter : null;
        }

        public void ClearStateful()
        {
            var test = TestContext.Current;
            if (test is null)
                _outsideTest.Value = null;
            else
                test.StateBag.TryRemove(StateBagKey, out _);
        }

        [SuppressMessage("Usage", "CA2255:The 'ModuleInitializer' attribute is only intended to be used in application code or advanced source generator scenarios", Justification = "Library-level ambient provider registration must run once at module load for TUnit integration.")]
        [System.Runtime.CompilerServices.ModuleInitializer]
        public static void Register()
        {
            var provider = new TUnitAmbientProvider();
            AmbientAsserterSource.Stateful.Register(provider);
        }
    }
}
