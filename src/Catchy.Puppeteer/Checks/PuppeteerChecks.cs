using PuppeteerSharp;

namespace Catchy.Sdk
{
    /// <summary>
    /// Puppeteer checks wait inside the browser: the condition is a script that <c>WaitForFunctionAsync</c> evaluates on
    /// every animation frame until it holds or the timeout passes. The timeout is the chain's
    /// (<see cref="PollingSlots.Timeout"/>) or the asserter's <see cref="AssertionSettings.DefaultPollingTimeout"/>.
    /// </summary>
    public static class PuppeteerChecks
    {
        // The value a check reads, compared in the browser: op "eq" (equal), "has" (contains), "true", "false",
        // "notnull"; ic: ignore case. A detached element never matches.
        private const string Compare = """
            (v, a) => {
              const s = x => x == null ? x : (a.ic ? String(x).toLowerCase() : String(x));
              switch (a.op) {
                case 'eq': return v != null && s(v) === s(a.x);
                case 'has': return v != null && s(v).includes(s(a.x));
                case 'true': return v === true;
                case 'false': return v === false;
                case 'notnull': return v != null;
              }
              return false;
            }
            """;

        /// <summary>A visible element: attached, not <c>display: none</c> or <c>visibility: hidden</c>, and with a box.</summary>
        public const string Visible = """
            el => {
              if (!el.isConnected) return false;
              const style = getComputedStyle(el);
              return style.visibility !== 'hidden' && style.display !== 'none'
                && !!(el.offsetWidth || el.offsetHeight || el.getClientRects().length);
            }
            """;

        public static TimeSpan GetTimeout(AssertionPipeline pipeline) => Polling.GetTimeout(pipeline);

        /// <summary>Whether text comparisons ignore case: the in-browser form of <see cref="AssertionSettings.DefaultStringComparison"/>.</summary>
        public static bool IgnoresCase(AssertionPipeline pipeline)
            => pipeline.Settings.DefaultStringComparison is StringComparison.OrdinalIgnoreCase
                or StringComparison.CurrentCultureIgnoreCase or StringComparison.InvariantCultureIgnoreCase;

        /// <summary>
        /// A check that waits for <paramref name="reader"/> (a script <c>el =&gt; value</c>) to give a value matching
        /// <paramref name="op"/>/<paramref name="expected"/>; on timeout the failure is <paramref name="describe"/> of the
        /// value read once more.
        /// </summary>
        public static CheckOperation OnElement(Func<IElementHandle> element, string reader, string op, string? expected,
            bool ignoreCase, Func<object?, string> describe, AssertionPipeline pipeline, bool isSkipped)
        {
            object? actual = null;
            var timeout = TimeSpan.Zero;
            return CheckOperation.Async(
                async () =>
                {
                    var handle = element();
                    timeout = GetTimeout(pipeline);
                    var script = $"(el, a) => {{ if (!el.isConnected) return false; return ({Compare})(({reader})(el), a); }}";
                    if (await WaitAsync(handle.Frame, script, timeout, handle, new { op, x = expected, ic = ignoreCase }).ConfigureAwait(false))
                        return true;
                    actual = await ReadAsync(() => handle.EvaluateFunctionAsync<object?>(reader)).ConfigureAwait(false);
                    return false;
                },
                () => describe(actual) + Polling.Within(timeout),
                isSkipped);
        }

        /// <summary>A check that waits for <paramref name="reader"/> (a script <c>() =&gt; value</c>) on the page.</summary>
        public static CheckOperation OnPage(Func<IPage> page, string reader, string op, string expected, bool ignoreCase,
            Func<object?, string> describe, AssertionPipeline pipeline, bool isSkipped)
        {
            object? actual = null;
            var timeout = TimeSpan.Zero;
            return CheckOperation.Async(
                async () =>
                {
                    var p = page();
                    timeout = GetTimeout(pipeline);
                    var script = $"a => ({Compare})(({reader})(), a)";
                    if (await WaitAsync(p.MainFrame, script, timeout, new { op, x = expected, ic = ignoreCase }).ConfigureAwait(false))
                        return true;
                    actual = await ReadAsync(() => p.EvaluateFunctionAsync<object?>(reader)).ConfigureAwait(false);
                    return false;
                },
                () => describe(actual) + Polling.Within(timeout),
                isSkipped);
        }

        /// <summary>
        /// Waits for an element matching <paramref name="selector"/> (Puppeteer selectors, including <c>::-p-text</c> and
        /// <c>::-p-aria</c>); throws <see cref="WaitTaskTimeoutException"/> naming the selector when none appears.
        /// </summary>
        public static IElementHandle Find(IPage page, string selector, AssertionPipeline pipeline)
        {
            var timeout = GetTimeout(pipeline);
            try
            {
                var found = page.WaitForSelectorAsync(selector, new WaitForSelectorOptions { Timeout = (int)timeout.TotalMilliseconds })
                    .ConfigureAwait(false).GetAwaiter().GetResult();
                return found ?? throw new WaitTaskTimeoutException($"No element found for '{selector}'{Polling.Within(timeout)}");
            }
            catch (WaitTaskTimeoutException ex) when (!ex.Message.StartsWith("No element found", StringComparison.Ordinal))
            {
                throw new WaitTaskTimeoutException($"No element found for '{selector}'{Polling.Within(timeout)}", ex);
            }
        }

        private static async Task<bool> WaitAsync(IFrame frame, string script, TimeSpan timeout, params object[] args)
        {
            try
            {
                var options = new WaitForFunctionOptions
                {
                    Polling = WaitForFunctionPollingOption.Raf,
                    Timeout = (int)timeout.TotalMilliseconds,
                };
                await frame.WaitForFunctionAsync(script, options, args).ConfigureAwait(false);
                return true;
            }
            catch (WaitTaskTimeoutException)
            {
                return false;
            }
        }

        // The value for the failure message; an element that is gone by now reads as null.
        private static async Task<object?> ReadAsync(Func<Task<object?>> read)
        {
            try { return await read().ConfigureAwait(false); }
            catch (PuppeteerException) { return null; }
        }
    }
}
