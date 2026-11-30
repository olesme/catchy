using Catchy.MSTest;
using Catchy;
using static Catchy.AmbientAlias;
using static CatchyTestHelpers.Entries;

namespace AmbientMSTestTests
{
    [TestClass]
    public class SoftAssertionsTests : AmbientMSTestBase
    {
        [TestMethod]
        public async Task XFAIL_SoftAsserter_collects_failures_without_throwing()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            await Check.Soft.That(true).IsTrue();
            Assert.IsTrue(Check.Soft.HasFailures);
            Assert.AreEqual(2, Check.Soft.ErrorCount);
            // Should autofail on cleanup (autoflush)
        }

        [TestMethod]
        public async Task XFAIL_SoftAsserter_AggregateException()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            AggregateAssertionException ex = Check.Soft.SoftState.AggregateException!;
            Assert.HasCount(2, ex.InnerExceptions);
            // Should autofail on cleanup (autoflush)
        }

        [TestMethod]
        public async Task XFAIL_With_SoftAsserter_routes_to_shared_state()
        {
            await Expect.That(1).Is(999).With(Check.Soft);
            Assert.IsTrue(Check.Soft.HasFailures);
            // Should autofail on cleanup (autoflush)
        }
    }
}
