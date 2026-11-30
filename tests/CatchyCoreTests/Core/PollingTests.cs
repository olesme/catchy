using System.Diagnostics;
using Catchy;
using Catchy.Sdk;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Core;

// A user's waiting assertion built on Polling, the way an integration builds its own.
public sealed class Inbox
{
    public int Unread { get; set; }
    public int FailingReads { get; set; }

    public int ReadUnread()
    {
        if (FailingReads > 0) { FailingReads--; throw new TimeoutException("server busy"); }
        return Unread;
    }
}

public static class InboxAssertions
{
    public static ValueAssertions<Inbox> WithTimeout(this ValueAssertions<Inbox> a, TimeSpan timeout)
    {
        a.GetPipeline().Slots.Set(PollingSlots.Timeout, timeout);
        a.Link("WithTimeout");
        return a;
    }

    public static ValueAssertions<Inbox> HasUnread(this ValueAssertions<Inbox> a, int expected)
    {
        a.Link("HasUnread", expected.ToString());
        a.Op(x => Polling.Check(
            () => x.GetValue().ReadUnread(),
            n => n == expected,
            n => $"Expected {expected} unread, but there were {n}",
            x.GetPipeline(), x.IsSkipped(),
            retryOn: ex => ex is TimeoutException));
        return a;
    }
}

public class PollingTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(200);

    private static void Later(int ms, Action change) => _ = Task.Delay(ms).ContinueWith(_ => change(), TaskScheduler.Default);

    [Fact]
    public async Task Waits_for_the_value_to_change()
    {
        var inbox = new Inbox { Unread = 0 };
        Later(100, () => inbox.Unread = 3);

        await Check.That<Inbox>(inbox).HasUnread(3);
    }

    [Fact]
    public async Task Fails_after_the_timeout_with_the_last_value()
    {
        var inbox = new Inbox { Unread = 1 };

        var message = await Catch.FailureOf(async () => await Check.That<Inbox>(inbox).WithTimeout(Short).HasUnread(3));

        Assert.Contains("Expected 3 unread, but there were 1 within 200 ms", message);
    }

    [Fact]
    public async Task The_timeout_defaults_to_the_settings()
    {
        var assert = Asserter.NewStateful(s => s.DefaultPollingTimeout = Short);
        var watch = Stopwatch.StartNew();

        try { await assert.That<Inbox>(new Inbox()).HasUnread(1); } catch (AssertionException) { }

        Assert.InRange(watch.Elapsed, Short, TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Retried_exceptions_count_as_not_yet_and_reach_the_hook()
    {
        var inbox = new Inbox { Unread = 2, FailingReads = 2 };
        var seen = new List<Exception>();
        var assert = Asserter.NewStateful(s => s.OnInterimError = [(ex, _) => { seen.Add(ex); return default; }]);

        await assert.That<Inbox>(inbox).HasUnread(2);

        Assert.Equal(2, seen.Count);
    }

    [Fact]
    public async Task The_last_retried_exception_is_part_of_the_failure()
    {
        var inbox = new Inbox { FailingReads = int.MaxValue };

        var message = await Catch.FailureOf(async () => await Check.That<Inbox>(inbox).WithTimeout(Short).HasUnread(1));

        Assert.Contains("(last error: TimeoutException: server busy)", message);
    }

    [Fact]
    public async Task Other_exceptions_end_the_wait_at_once()
    {
        Inbox missing = null!;
        var watch = Stopwatch.StartNew();

        await Catch.FailureOf(async () => await Check.That<Inbox>(missing).HasUnread(1));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Soft_mode_collects_a_timed_out_wait()
    {
        var verify = new SoftAsserter();

        await verify.That<Inbox>(new Inbox()).WithTimeout(Short).HasUnread(1);

        Assert.Equal(1, verify.ErrorCount);
    }

    [Fact]
    public void Until_waits_for_a_value_and_rethrows_the_last_error_on_timeout()
    {
        var pipeline = Check.That(0).GetPipeline();
        var inbox = new Inbox { Unread = 5, FailingReads = 2 };
        Assert.Equal(5, Polling.Until(inbox.ReadUnread, pipeline, ex => ex is TimeoutException));

        pipeline.Slots.Set(PollingSlots.Timeout, Short);
        inbox.FailingReads = int.MaxValue;
        Assert.Throws<TimeoutException>(() => Polling.Until(inbox.ReadUnread, pipeline, ex => ex is TimeoutException));
    }
}
