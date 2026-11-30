using OpenQA.Selenium;

namespace Catchy.Sdk
{
    /// <summary>Slots the Selenium assertions keep on the pipeline.</summary>
    public static class SeleniumSlots
    {
        /// <summary>How long waiting checks poll before they fail; 5 seconds when not set.</summary>
        public static readonly SlotKey<TimeSpan?> Timeout = new();
    }

    /// <summary>
    /// Selenium has no built-in waiting in its assertions, so these checks poll: the condition is read every 50 ms until
    /// it holds or the timeout passes. Exceptions while reading (a stale or missing element) count as "not yet" and are
    /// reported to <see cref="AssertionSettings.OnInterimError"/>; the last one is part of the failure message.
    /// </summary>
    public static class SeleniumChecks
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);

        public static TimeSpan GetTimeout(AssertionPipeline pipeline)
            => pipeline.Slots.TryGet(SeleniumSlots.Timeout, out TimeSpan? timeout) && timeout is { } t ? t : DefaultTimeout;

        /// <summary>
        /// A check that polls <paramref name="read"/> until <paramref name="holds"/> accepts what it returns.
        /// <paramref name="describe"/> builds the failure from the last value read (default when none was read).
        /// </summary>
        public static CheckOperation Poll<T>(Func<T> read, Func<T, bool> holds, Func<T?, string> describe,
            AssertionPipeline pipeline, bool isSkipped)
        {
            T? last = default;
            Exception? lastError = null;
            var timeout = TimeSpan.Zero;

            return CheckOperation.Async(
                async () =>
                {
                    timeout = GetTimeout(pipeline);
                    var deadline = DateTime.UtcNow + timeout;
                    while (true)
                    {
                        try
                        {
                            last = read();
                            lastError = null;
                            if (holds(last)) return true;
                        }
                        catch (WebDriverException ex)
                        {
                            lastError = ex;
                            await ReportInterimAsync(ex, pipeline).ConfigureAwait(false);
                        }

                        var remaining = deadline - DateTime.UtcNow;
                        if (remaining <= TimeSpan.Zero) return false;
                        await Task.Delay(remaining < Interval ? remaining : Interval).ConfigureAwait(false);
                    }
                },
                () => describe(last) + Within(timeout) + (lastError is null ? "" : $" (last error: {lastError.GetType().Name}: {FirstLine(lastError.Message)})"),
                isSkipped);
        }

        /// <summary>
        /// Finds the element for <paramref name="by"/>, waiting up to the pipeline's timeout for it to appear. Throws
        /// <see cref="NoSuchElementException"/> when none does; read while a check runs, the pipeline reports that as the
        /// check's failure.
        /// </summary>
        public static IWebElement FindWithin(ISearchContext context, By by, AssertionPipeline pipeline)
        {
            var timeout = GetTimeout(pipeline);
            var deadline = DateTime.UtcNow + timeout;
            while (true)
            {
                try { return context.FindElement(by); }
                catch (NoSuchElementException) when (DateTime.UtcNow < deadline) { }
                catch (NoSuchElementException ex)
                {
                    throw new NoSuchElementException($"No element found for {by}{Within(timeout)}", ex);
                }
                Thread.Sleep(Interval);
            }
        }

        private static string Within(TimeSpan timeout)
            => timeout > TimeSpan.Zero ? $" within {timeout.TotalMilliseconds:0} ms" : "";

        private static string FirstLine(string message)
        {
            var end = message.IndexOfAny(['\r', '\n']);
            return end < 0 ? message : message.Substring(0, end);
        }

        private static async Task ReportInterimAsync(Exception ex, AssertionPipeline pipeline)
        {
            foreach (var callback in pipeline.Settings.OnInterimError)
            {
                try { await callback(ex, pipeline).ConfigureAwait(false); }
                catch { /* a failing diagnostics callback must not change the check's outcome */ }
            }
        }
    }
}
