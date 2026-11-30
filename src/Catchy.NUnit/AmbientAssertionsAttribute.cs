using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace Catchy.NUnit
{
    /// <summary>
    /// The ambient asserter for NUnit without a base class: put <c>[assembly: AmbientAssertions]</c> in the test project
    /// (or the attribute on a fixture) and each test gets its own ambient asserter, with its soft failures flushed after
    /// the test, as with <see cref="AmbientTestBase"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class, AllowMultiple = false)]
    public sealed class AmbientAssertionsAttribute : Attribute, ITestAction
    {
        public ActionTargets Targets => ActionTargets.Test;

        public void BeforeTest(ITest test) => NUnitAmbientProvider.Register();

        public void AfterTest(ITest test)
        {
            var softAsserter = Ambient.Assert.Soft;
            AmbientAsserterSource.Clear();
            // ITestAction is synchronous; NUnit runs it without a synchronization context, so waiting here is safe.
            softAsserter.SoftState.FlushIfNeeded().GetAwaiter().GetResult();
        }
    }
}
