using Catchy;

namespace CatchyCoreTests.Core
{
    // What hooks receive: the chain as written, the value under test, and the value compared against.
    public class AssertionInfoTests
    {
        private static async Task<AssertionInfo> CaptureAsync(Func<StatefulAsserter, Task> assertion)
        {
            AssertionInfo? captured = null;
            var assert = Asserter.NewStateful(s => s.OnAssertion = [info => { captured = info; return default; }]);
            try { await assertion(assert); } catch (AssertionException) { }
            return captured!;
        }

        [Fact]
        public async Task Chain_is_the_assertion_as_written()
        {
            var total = 41;
            var info = await CaptureAsync(async assert => await assert.That(total).Is(42).Because("totals are rounded"));

            Assert.Equal("assert.That(total).Is(42).Because(\"totals are rounded\")", info.Chain);
        }

        [Fact]
        public async Task Chain_is_not_truncated()
        {
            var aVeryLongVariableNameThatGoesOnAndOnAndOnPastTheTruncationLimitOfTheMessage = 1;
            var info = await CaptureAsync(async assert =>
                await assert.That(aVeryLongVariableNameThatGoesOnAndOnAndOnPastTheTruncationLimitOfTheMessage).Is(1));

            Assert.Contains("aVeryLongVariableNameThatGoesOnAndOnAndOnPastTheTruncationLimitOfTheMessage", info.Chain);
        }

        [Fact]
        public async Task Is_reports_actual_and_expected()
        {
            var info = await CaptureAsync(async assert => await assert.That(41).Is(42));

            Assert.Equal(AssertionStatus.Failed, info.Status);
            Assert.Equal(41, info.Actual);
            Assert.Equal(42, info.Expected);
        }

        [Fact]
        public async Task String_Is_reports_actual_and_expected()
        {
            var info = await CaptureAsync(async assert => await assert.That("draft").Is("paid"));

            Assert.Equal("draft", info.Actual);
            Assert.Equal("paid", info.Expected);
        }

        [Fact]
        public async Task Comparison_reports_the_threshold_as_expected()
        {
            var info = await CaptureAsync(async assert => await assert.That(5).IsGreaterThan(10));

            Assert.Equal(5, info.Actual);
            Assert.Equal(10, info.Expected);
        }

        [Fact]
        public async Task A_passing_assertion_reports_its_values_too()
        {
            var info = await CaptureAsync(async assert => await assert.That(7).Is(7));

            Assert.Equal(AssertionStatus.Passed, info.Status);
            Assert.Equal(7, info.Actual);
            Assert.Equal(7, info.Expected);
        }

        [Fact]
        public async Task A_check_without_a_compared_value_reports_actual_only()
        {
            var info = await CaptureAsync(async assert => await assert.That(3).IsEven());

            Assert.Equal(3, info.Actual);
            Assert.Null(info.Expected);
        }

        [Fact]
        public async Task Soft_failure_hook_receives_the_same_data()
        {
            AssertionInfo? captured = null;
            var verify = Asserter.NewSoft(s => s.OnSoftFailure = [info => { captured = info; return default; }]);

            await verify.That(41).Is(42);

            Assert.Equal(41, captured!.Actual);
            Assert.Equal(42, captured.Expected);
            Assert.Equal("verify.That(41).Is(42)", captured.Chain);
        }
    }
}
