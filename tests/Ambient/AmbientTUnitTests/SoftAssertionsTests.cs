using Catchy;
using CatchyTestHelpers;
using static Catchy.AmbientAlias;

namespace AmbientTUnitTests
{
    public class SoftAssertionsTests
    {
        [Test]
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
                await Assert.That(ex.InnerExceptions.Count).IsEqualTo(2);
            }
        }

        [Test]
        public async Task SoftAsserter_no_failures_TryFlush_does_not_throw()
        {
            await Check.Soft.That(42).Is(42);
            var ex = Check.Soft.SoftState.AggregateException;
            await Assert.That(ex).IsNull();
        }

        [Test]
        public async Task SoftAsserter_Clear_resets_failures()
        {
            await Check.Soft.That(1).Is(2);
            Check.Soft.Clear();
            await Assert.That(Check.Soft.HasFailures).IsFalse();
            await Assert.That(Check.Soft.ErrorCount).IsEqualTo(0);
        }

        // Ambient Stateless Asserter tests
        [Test]
        public async Task Ambient_Hard_throws_on_assertion()
        {
            var msg = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(1).Is(2)
            );
            await Assert.That(msg).Contains("Assertion failed");
        }

        [Test]
        public async Task Ambient_Hard_passes_valid_assertion()
        {
            await Check.That(1).Is(1);
            // Should pass
        }
    }
}

