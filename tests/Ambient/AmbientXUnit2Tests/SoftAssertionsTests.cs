using Catchy.XUnit;
using Catchy;
using CatchyTestHelpers;
using static Catchy.AmbientAlias;

namespace AmbientXUnit2Tests
{
    public class SoftAssertionsTests: AmbientTestBase
    {
        [Fact]
        public async Task SoftAsserter_HardFlush_throws_aggregate()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            try
            {
                await Check.That(Check.Soft).HasNoErrors();
            }
            catch (AggregateAssertionException ex)
            {
                Assert.Equal(2, ex.InnerExceptions.Count);
            }
            // Auto flush will not throw since we already flushed manually
        }

        [Fact]
        public async Task SoftAsserter_no_failures_TryFlush_does_not_throw()
        {
            await Check.Soft.That(42).Is(42);
            var ex = Check.Soft.SoftState.AggregateException;
            Assert.Null(ex);
        }

        [Fact]
        public async Task SoftAsserter_Clear_resets_failures()
        {
            await Check.Soft.That(1).Is(2);
            Check.Soft.Clear();
            Assert.False(Check.Soft.HasFailures);
            Assert.Equal(0, Check.Soft.ErrorCount);
        }

        // Ambient Stateless Asserter tests
        [Fact]
        public async Task Ambient_Hard_throws_on_assertion()
        {
            var msg = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(1).Is(2)
            );
            Assert.Contains("Assertion failed", msg);
        }

        [Fact]
        public async Task Ambient_Hard_passes_valid_assertion()
        {
            await Check.That(1).Is(1);
            // Should pass
        }
    }
}
