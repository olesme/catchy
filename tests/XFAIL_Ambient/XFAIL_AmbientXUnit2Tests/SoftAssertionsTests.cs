using Catchy.XUnit;
using Catchy;
using static Catchy.AmbientAlias;
using static CatchyTestHelpers.Entries;

namespace AmbientXUnit2Tests
{
    public class SoftAssertionsTests: AmbientTestBase
    {
        [Fact]
        public async Task XFAIL_SoftAsserter_collects_failures_without_throwing()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            await Check.Soft.That(true).IsTrue();
            Assert.True(Check.Soft.HasFailures);
            Assert.Equal(2, Check.Soft.ErrorCount);
            // Should autofail on cleanup (autoflush)
        }

        [Fact]
        public async Task XFAIL_SoftAsserter_AggregateException()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            AggregateAssertionException ex = Check.Soft.SoftState.AggregateException!;
            Assert.Equal(2, ex.InnerExceptions.Count);
            // Should autofail on cleanup (autoflush)
        }

        [Fact]
        public async Task XFAIL_With_SoftAsserter_routes_to_shared_state()
        {
            await Expect.That(1).Is(999).With(Check.Soft);
            Assert.True(Check.Soft.HasFailures);
            // Should autofail on cleanup (autoflush)
        }
    }
}
