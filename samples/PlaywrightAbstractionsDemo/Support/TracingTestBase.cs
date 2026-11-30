using Catchy;
using Catchy.Configuration;
using Catchy.Tracing;
using Microsoft.Playwright;
using static Catchy.AmbientAlias;

namespace PlaywrightAbstractionsDemo.Support;

// Base class for tests that want each assertion result visible in the Playwright trace.
//
// Setup order per test (TUnit runs [BeforeEvery] before [Before]):
//   1. AmbientHooks.[BeforeEvery(Test), Order=MinValue]  — creates the per-test ambient asserter
//   2. TracingTestBase.[Before(Test)]                   — opens context, starts tracing,
//                                                         wires OnAssertion → IBrowserContext
//
// Why the ambient asserter (Check, the alias of the ambient Assert) and not the stateless one:
//   the stateless asserter is a shared singleton on the global settings; the ambient one (via Catchy.TUnit) belongs to
//   the current test, so a hook added to its settings stays with that test.
//
// Why capture IBrowserContext in the closure:
//   Each test has its own Context instance — closing over `ctx` ensures parallel tests
//   never write to each other's trace.
public abstract class TracingTestBase
{
    private string _traceId = "trace";
    protected IBrowserContext? Context { get; private set; }
    protected IPage? Page { get; private set; }

    [Before(Test)]
    public async Task SetUpAsync()
    {
        _traceId = Guid.NewGuid().ToString("N")[..8];

        Context = await BrowserSession.Browser.NewContextAsync();
        Page = await Context.NewPageAsync();
        await Page.SetContentAsync(DemoPageHtml);

        await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });

        var ctx = Context;
        Check.Settings().OnAssertion.Add(async info =>
        {
            var label = info.Chain;
            await (info.Status switch
            {
                AssertionStatus.Passed  => ctx.TraceSuccess(label),
                AssertionStatus.Failed  => ctx.TraceError($"{label}: {info.Exception?.Message}"),
                AssertionStatus.Skipped => ctx.TraceInfo($"{label} (skipped)"),
                _                       => Task.CompletedTask
            });
        });
    }

    [After(Test)]
    public async Task TearDownAsync()
    {
        Directory.CreateDirectory("traces");
        await (Context?.Tracing.StopAsync(new() { Path = $"traces/{_traceId}.zip" }) ?? Task.CompletedTask);

        if (Page is not null) { try { await Page.CloseAsync(); } catch { } }
        if (Context is not null) { try { await Context.CloseAsync(); } catch { } }
        Page = null;
        Context = null;
    }

    protected IPage EnsurePage() =>
        Page ?? throw new InvalidOperationException("Page not initialized.");

    private const string DemoPageHtml = """
        <!DOCTYPE html>
        <html>
        <head><title>Demo</title></head>
        <body>
          <h1>Catchy Demo</h1>
          <input id="search" placeholder="Search..." />
          <button id="submit">Submit</button>
          <div id="result" style="display:none">Result</div>
        </body>
        </html>
        """;
}
