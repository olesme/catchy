using Catchy;

namespace CatchyCoreTests.Core
{
    // A hook that throws is never silent: without OnHookError handlers it surfaces as a HookException that also
    // carries the assertion's own failure; with handlers, they receive the error and the assertion carries on.
    public class HookErrorTests
    {
        private static ValueTask Throw(AssertionInfo _) => throw new InvalidOperationException("reporter down");

        [Fact]
        public async Task Failing_OnAssertion_hook_on_a_passing_assertion_throws_HookException()
        {
            var assert = Asserter.NewStateful(s => s.OnAssertion = [Throw]);

            var ex = await Assert.ThrowsAsync<HookException>(async () => await assert.That(1).Is(1));

            Assert.Equal("OnAssertion", ex.Hook);
            Assert.Null(ex.AssertionFailure);
            Assert.IsType<InvalidOperationException>(ex.InnerException);
            Assert.Contains("OnAssertion hook failed: InvalidOperationException: reporter down", ex.Message);
        }

        [Fact]
        public async Task Failing_OnAssertion_hook_on_a_failing_assertion_keeps_the_assertion_failure()
        {
            var assert = Asserter.NewStateful(s => s.OnAssertion = [Throw]);

            var ex = await Assert.ThrowsAsync<HookException>(async () => await assert.That(1).Is(2));

            Assert.NotNull(ex.AssertionFailure);
            Assert.Contains("Expected value to be 2, but was 1", ex.AssertionFailure!.Message);
            Assert.Contains("Expected value to be 2, but was 1", ex.Message);
        }

        [Fact]
        public async Task Every_hook_runs_even_after_one_fails()
        {
            var ran = new List<string>();
            var assert = Asserter.NewStateful(s => s.OnAssertion =
            [
                _ => { ran.Add("first"); throw new InvalidOperationException("one"); },
                _ => { ran.Add("second"); throw new InvalidOperationException("two"); },
                _ => { ran.Add("third"); return default; }
            ]);

            var ex = await Assert.ThrowsAsync<HookException>(async () => await assert.That(1).Is(1));

            Assert.Equal(["first", "second", "third"], ran);
            Assert.Equal(2, ex.Errors.Count);
            Assert.Contains("2 OnAssertion hooks failed", ex.Message);
        }

        [Fact]
        public async Task OnHookError_handlers_receive_the_error_and_the_assertion_carries_on()
        {
            var handled = new List<HookError>();
            var assert = Asserter.NewStateful(s =>
            {
                s.OnAssertion = [Throw];
                s.OnHookError = [e => { handled.Add(e); return default; }];
            });

            await assert.That(1).Is(1);                                                          // passes, no throw
            var failure = await Assert.ThrowsAsync<AssertionException>(async () => await assert.That(1).Is(2));

            Assert.Equal(2, handled.Count);
            Assert.All(handled, e => Assert.Equal("OnAssertion", e.Hook));
            Assert.Equal(AssertionStatus.Failed, handled[1].Info!.Status);
            Assert.Contains("Expected value to be 2, but was 1", failure.Message);
        }

        [Fact]
        public async Task Failing_OnSoftFailure_hook_throws_and_the_soft_failure_stays_collected()
        {
            var verify = Asserter.NewSoft(s => s.OnSoftFailure = [Throw]);

            var ex = await Assert.ThrowsAsync<HookException>(async () => await verify.That(1).Is(2));

            Assert.Equal("OnSoftFailure", ex.Hook);
            Assert.Equal(1, verify.ErrorCount);
        }

        [Fact]
        public async Task Failing_OnFlush_hook_throws_with_the_soft_failures()
        {
            var verify = new SoftAsserter();
            verify.SoftState.OnFlush = [_ => throw new InvalidOperationException("upload failed")];
            await verify.That(1).Is(2);

            var ex = await Assert.ThrowsAsync<HookException>(() => verify.SoftState.FlushIfNeeded());

            Assert.Equal("OnFlush", ex.Hook);
            Assert.IsType<AggregateAssertionException>(ex.AssertionFailure);
            Assert.Contains("1 soft assertion failed", ex.Message);
        }

        [Fact]
        public async Task Failing_OnFlush_hook_with_a_FlushAction_runs_the_action_then_throws()
        {
            var delivered = false;
            var verify = new SoftAsserter();
            verify.SoftState.OnFlush = [_ => throw new InvalidOperationException("upload failed")];
            verify.SoftState.FlushAction = _ => { delivered = true; return Task.CompletedTask; };
            await verify.That(1).Is(2);

            var ex = await Assert.ThrowsAsync<HookException>(() => verify.SoftState.FlushIfNeeded());

            Assert.True(delivered);
            Assert.Null(ex.AssertionFailure);
        }

        [Fact]
        public void OnHookError_is_copied_by_Clone()
        {
            Func<HookError, ValueTask> handler = _ => default;
            var original = new AssertionSettings { OnHookError = [handler] };

            var clone = original.Clone();
            clone.OnHookError.Clear();

            Assert.Single(original.OnHookError);
        }
    }
}
