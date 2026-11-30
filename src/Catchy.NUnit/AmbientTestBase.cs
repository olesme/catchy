using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Catchy.NUnit
{
    /// <summary>
    /// Base class for NUnit tests that use Ambient assertions.
    /// Automatically flushes soft assertions after each test.
    /// </summary>
    public abstract class AmbientTestBase
    {
        [OneTimeSetUp]
        public static void AmbientOneTimeSetUp()
        {
            NUnitAmbientProvider.Register();
        }

        [TearDown]
        public async Task AmbientTearDown()
        {
            var softAsserter = Ambient.Assert.Soft;
            AmbientAsserterSource.Clear();
            await softAsserter.SoftState.FlushIfNeeded();
        }
    }
}
