using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Catchy.MSTest
{
    /// <summary>
    /// Base class for MSTest tests that use Ambient assertions.
    /// Automatically flushes soft assertions after each test.
    /// </summary>
    public abstract class AmbientTestBase
    {
        public TestContext TestContext { get; set; } = null!;

        [TestInitialize]
        public void AmbientTestSetup()
        {
            MSTestAmbientProvider.Register(); // once per process; later calls keep the registered provider
            MSTestAmbientProvider.Init(TestContext);
        }

        [TestCleanup]
        public async Task AmbientTestCleanup()
        {
            var softAsserter = Ambient.Assert.Soft;
            AmbientAsserterSource.Clear();
            await softAsserter.SoftState.FlushIfNeeded();
        }
    }
}
