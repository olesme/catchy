using Catchy;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Core
{
    /// <summary>
    /// Tests for soft assertion accumulation and soft state management.
    /// Verifies error accumulation, checkpointing, and rollback.
    /// </summary>
    public class SoftAssertionAccumulationTests
    {
        [Fact]
        public async Task SoftAsserter_SingleFailure_Accumulated()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            // Act
            await verify.That(false).IsTrue();

            // Verify
            await Check.That(verify.HasFailures).IsTrue();
            await Check.That(verify.ErrorCount).Is(1);
            await Check.That(verify.Errors).HasCount(1);
        }

        [Fact]
        public async Task SoftAsserter_MultipleFailures_AllAccumulated()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            // Act
            await verify.That(false).IsTrue();      // Fail 1
            await verify.That(true).IsFalse();      // Fail 2
            await verify.That("a").Is("b");         // Fail 3
            await verify.That(1).IsGreaterThan(5);  // Fail 4

            // Verify
            await Check.That(verify.ErrorCount).Is(4);
            await Check.That(verify.Errors).HasCount(4);
        }

        [Fact]
        public async Task SoftAsserter_MixedPassAndFail_OnlyFailuresAccumulated()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            // Act
            await verify.That(true).IsTrue();       // Pass
            await verify.That(false).IsTrue();      // Fail
            await verify.That("a").Is("a");         // Pass
            await verify.That(5).IsGreaterThan(3);  // Pass
            await verify.That(2).IsGreaterThan(5);  // Fail

            // Verify
            await Check.That(verify.ErrorCount).Is(2);
        }

        [Fact]
        public async Task SoftAsserter_Clear_RemovesAccumulatedErrors()
        {
            // Arrange
            var verify = Asserter.NewSoft();
            await verify.That(false).IsTrue();  // Fail
            await Check.That(verify.ErrorCount).Is(1);

            // Act
            verify.Clear();

            // Verify
            await Check.That(verify.HasFailures).IsFalse();
            await Check.That(verify.ErrorCount).Is(0);
        }

        [Fact]
        public async Task SoftAsserter_Checkpoint_SavesState()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            // Act
            var checkpoint = verify.Checkpoint();

            // Verify
            await Check.That(checkpoint).Is(0);  // First checkpoint is 0
        }

        [Fact]
        public async Task SoftAsserter_Revert_RollsBackToCheckpoint()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            // Act
            await verify.That(false).IsTrue();  // Fail 1
            var checkpoint = verify.Checkpoint();

            await verify.That(false).IsTrue();  // Fail 2
            await Check.That(verify.ErrorCount).Is(2);

            verify.Revert(checkpoint);  // Roll back to after first failure

            // Verify
            await Check.That(verify.ErrorCount).Is(1);  // Only first failure remains
        }

        [Fact]
        public async Task SoftAsserter_RevertNoArg_RolleBackToLastCheckpoint()
        {
            // Arrange
            var verify = Asserter.NewSoft();

            await verify.That(false).IsTrue();  // Fail 1
            verify.Checkpoint();

            await verify.That(false).IsTrue();  // Fail 2
            await Check.That(verify.ErrorCount).Is(2);

            // Act
            verify.Revert();  // Revert to last checkpoint (after fail 1)

            // Verify
            await Check.That(verify.ErrorCount).Is(1);
        }

        [Fact]
        public async Task SoftAsserter_ExceptionCatching_CatchesSpecificTypes()
        {
            // Arrange
            var verify = Asserter.NewSoft<TimeoutException>();

            // Act & Verify
            // This would normally throw, but is caught by verify mode
            await verify.That(() => ThrowTimeout()).Throws<TimeoutException>();

            // Error is accumulated, not thrown
            await Check.That(verify.HasFailures).IsFalse();  // Check passed (exception was thrown as expected)
        }

        [Fact]
        public async Task SoftAsserter_ExceptionCatching_AllExceptions()
        {
            // Arrange
            var verify = Asserter.NewSoft(allExceptions: true);

            // Act & Verify
            await verify.That(false).IsTrue();  // Caught and accumulated

            await Check.That(verify.ErrorCount).Is(1);
        }

        private static Task ThrowTimeout()
        {
            throw new TimeoutException("Operation timed out");
        }
    }
}



