using Catchy;
using static Catchy.AmbientAlias;
using static CatchyTestHelpers.Entries;

namespace AmbientTUnitTests
{
    public class SoftAssertionsTests
    {
        [Test]
        public async Task XFAIL_SoftAsserter_collects_failures_without_throwing()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            await Check.Soft.That(true).IsTrue();
            await Assert.That(Check.Soft.HasFailures).IsTrue();
            await Assert.That(Check.Soft.ErrorCount).IsEqualTo(2);
            // Should autofail on cleanup (autoflush)
        }

        [Test]
        public async Task XFAIL_SoftAsserter_AggregateException()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            AggregateAssertionException ex = Check.Soft.SoftState.AggregateException!;
            await Assert.That(ex.InnerExceptions.Count).IsEqualTo(2);
            // Should autofail on cleanup (autoflush)
        }

        [Test]
        public async Task XFAIL_With_SoftAsserter_routes_to_shared_state()
        {
            await Expect.That(1).Is(999).With(Check.Soft);
            await Assert.That(Check.Soft.HasFailures).IsTrue();
            // Should autofail on cleanup (autoflush)
        }
    }
}

