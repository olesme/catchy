using Catchy.NUnit;
using Catchy;
using static Catchy.AmbientAlias;
using static CatchyTestHelpers.Entries;

namespace AmbientNUnitTests
{
    [TestFixture]
    public class SoftAssertionTests : AmbientNUnitBase
    {
        [Test]
        public async Task XFAIL_SoftAsserter_collects_failures_without_throwing()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            await Check.Soft.That(true).IsTrue();
            Assert.That(Check.Soft.HasFailures, Is.True);
            Assert.That(Check.Soft.ErrorCount, Is.EqualTo(2));
            // Should autofail on cleanup (autoflush)
        }

        [Test]
        public async Task XFAIL_SoftAsserter_AggregateException()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            AggregateAssertionException ex = Check.Soft.SoftState.AggregateException!;
            Assert.That(ex.InnerExceptions.Count, Is.EqualTo(2));
            // Should autofail on cleanup (autoflush)
        }

        [Test]
        public async Task XFAIL_With_SoftAsserter_routes_to_shared_state()
        {
            await Expect.That(1).Is(999).With(Check.Soft);
            Assert.That(Check.Soft.HasFailures, Is.True);
            // Should autofail on cleanup (autoflush)
        }
    }
}
