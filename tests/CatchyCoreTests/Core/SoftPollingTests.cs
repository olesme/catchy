using System.Diagnostics;
using Catchy;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Core;

// Within and WithRetry in soft mode: the attempts are repeated as in hard mode, and only the last failure is collected.
public class SoftPollingTests
{
    private static Func<Task> SucceedsOnAttempt(int attempt, Func<int> next) => () =>
        next() >= attempt ? Task.CompletedTask : throw new InvalidOperationException("not yet");

    [Fact]
    public async Task Soft_polling_waits_until_the_check_passes()
    {
        var calls = 0;
        var verify = new SoftAsserter();

        await verify.That(SucceedsOnAttempt(4, () => ++calls)).Within(TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(10)).DoesNotThrow();

        Assert.Equal(4, calls);
        Assert.Equal(0, verify.ErrorCount);
    }

    [Fact]
    public async Task Soft_polling_that_runs_out_collects_one_failure_and_goes_on()
    {
        var calls = 0;
        var verify = new SoftAsserter();
        var watch = Stopwatch.StartNew();

        await verify.That(SucceedsOnAttempt(int.MaxValue, () => ++calls)).Within(TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(20)).DoesNotThrow();

        Assert.True(watch.ElapsedMilliseconds >= 190, $"{watch.ElapsedMilliseconds} ms");
        Assert.True(calls > 1, $"{calls} calls");
        Assert.Equal(1, verify.ErrorCount);
        Assert.Contains("Expected func not to throw, but threw InvalidOperationException", verify.Errors[0].Message);
    }

    [Fact]
    public async Task Soft_retry_makes_its_attempts()
    {
        var passing = 0;
        var failing = 0;
        var verify = new SoftAsserter();

        await verify.That(SucceedsOnAttempt(3, () => ++passing)).WithRetry(5).DoesNotThrow();
        await verify.That(SucceedsOnAttempt(int.MaxValue, () => ++failing)).WithRetry(2).DoesNotThrow();

        Assert.Equal(3, passing);
        Assert.Equal(3, failing);
        Assert.Equal(1, verify.ErrorCount);
    }

    [Fact]
    public async Task The_soft_failure_hook_fires_once_for_the_polled_chain()
    {
        var infos = new List<AssertionInfo>();
        var assert = Asserter.NewStateful(s => s.OnSoftFailure = [info => { infos.Add(info); return default; }]);
        Func<Task> never = () => throw new InvalidOperationException("never");

        await assert.Soft.That(never).WithRetry(3).DoesNotThrow();

        Assert.Single(infos);
        Assert.Contains("assert.Soft.That(never).WithRetry(3).DoesNotThrow()", infos[0].Chain);
    }

    [Fact]
    public async Task A_polled_value_works_the_same()
    {
        var calls = 0;
        var verify = new SoftAsserter();
        Func<Task<int>> read = () => ++calls >= 3 ? Task.FromResult(calls) : throw new InvalidOperationException("not ready");

        await verify.That(read).Within(TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(10)).DoesNotThrow();

        Assert.Equal(3, calls);
        Assert.Equal(0, verify.ErrorCount);
    }

    [Fact]
    public async Task A_chain_without_polling_still_collects_every_failure()
    {
        var verify = new SoftAsserter();

        await verify.That(1).Is(2).And().Is(3);

        Assert.Equal(2, verify.ErrorCount);
    }

    [Fact]
    public async Task A_zero_timeout_still_makes_one_attempt()
    {
        var calls = 0;

        await Catch.FailureOf(async () => await Check.That(SucceedsOnAttempt(int.MaxValue, () => ++calls)).Within(TimeSpan.Zero).DoesNotThrow());

        Assert.Equal(1, calls);
    }
}
