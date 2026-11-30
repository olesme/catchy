using Catchy.MSTest;
using Catchy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using CatchyTestHelpers;
using static Catchy.AmbientAlias;

namespace AmbientMSTestTests
{
    /// <summary>
    /// Expected-to-fail tests for soft assertion combinations (MSTest version).
    /// These tests intentionally fail to verify error accumulation and callback behavior.
    /// Tests in this file are expected to throw during lifecycle cleanup (DisposeAsync).
    /// 
    /// Pattern: Do NOT use bare try-catch. Instead:
    /// - Use Assert.ThrowsException/Assert.ThrowsExceptionAsync for expected hard exceptions
    /// - For soft errors, verify state, then let DisposeAsync auto-flush and fail
    /// - All these tests MUST fail when run by the test runner
    /// </summary>
    [TestClass]
    public class CombinationErrorTests : AmbientMSTestBase
    {
        /// <summary>
        /// XFAIL: Soft accumulates multiple errors in state
        /// Fails: Auto-flush in DisposeAsync will throw with all accumulated errors
        /// </summary>
        [TestMethod]
        public async Task XFAIL_SoftAccumulates_Multiple_Errors_FailsOnFlush()
        {
            // Accumulate three soft errors
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That("a").Is("b");
            await Check.Soft.That(true).Is(false);

            Assert.AreEqual(3, Check.Soft.ErrorCount);
            // DisposeAsync will flush and throw AggregateAssertionException with all 3 errors
        }

        /// <summary>
        /// XFAIL: Hard and soft errors are independent
        /// Fails: Soft accumulates despite hard exception
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Hard_Throws_But_Soft_Accumulates()
        {
            // Soft error
            await Check.Soft.That(1).Is(2);

            // Hard should throw immediately without affecting soft
            _ = await TestHelpers.ShouldFailWithMessageAsync(async () => 
                await Check.That(3).Is(4)
            );

            // Soft still has its error; DisposeAsync will flush it
        }

        /// <summary>
        /// XFAIL: Soft errors are instance-specific
        /// Fails: Soft state accumulates in the stateful ambient instance
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Soft_Errors_Are_Instance_Specific()
        {
            // Add soft error to ambient
            await Check.Soft.That(1).Is(2);

            // Verify it's there
            Assert.IsTrue(Check.Soft.HasFailures);
            Assert.AreEqual(1, Check.Soft.ErrorCount);
            // DisposeAsync will flush it
        }

        /// <summary>
        /// XFAIL: Soft errors accumulate - verify they're there before flush
        /// Fails: Soft accumulated errors will be flushed on DisposeAsync
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Callbacks_Fire_On_Soft_Failures()
        {
            await Check.Soft.That(1).Is(2);
            await Check.Soft.That(3).Is(4);

            Assert.AreEqual(2, Check.Soft.ErrorCount);
            // DisposeAsync will flush the 2 accumulated soft errors
        }

        /// <summary>
        /// XFAIL: Hard exception caught, but soft continues accumulating
        /// Fails: Soft state preserved despite hard exception
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Hard_Throw_Caught_But_Soft_Continues()
        {
            // Add soft errors
            await Check.Soft.That(2).Is(999);
            await Check.Soft.That(3).Is(999);

            // Throw hard (caught in test)
            _ = await TestHelpers.ShouldFailWithMessageAsync(async () => 
                await Check.That(5).Is(6)
            );

            // Soft errors are still there
            Assert.IsTrue(Check.Soft.HasFailures);
            // DisposeAsync will auto-flush them
        }

        /// <summary>
        /// XFAIL: Soft state persists across multiple accesses
        /// Fails: Multiple accesses accumulate in same state
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Soft_State_Persists_Across_Access()
        {
            var soft1 = Check.Soft;
            await soft1.That(1).Is(2);

            var soft2 = Check.Soft;
            await soft2.That(3).Is(4);

            // Same assert, same error count
            Assert.AreSame(soft1, soft2);
            Assert.AreEqual(2, Check.Soft.ErrorCount);
            // DisposeAsync will flush both
        }

        /// <summary>
        /// XFAIL: Single soft error is flushed
        /// Fails: Single soft error throws on flush
        /// </summary>
        [TestMethod]
        public async Task XFAIL_Single_Soft_Error_Flush()
        {
            await Check.Soft.That(42).Is(43);
            // DisposeAsync will flush this single error
        }
    }
}
