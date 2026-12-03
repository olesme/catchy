using System.Diagnostics;
using Catchy;
using PuppeteerSharp;
using static Catchy.StatelessAlias;

namespace CatchyPuppeteerTests;

// Against headless Chrome for Testing, which BrowserFetcher downloads on the first run. The page changes after load, so
// the checks have to wait.
[NotInParallel]
public class PuppeteerAssertionTests
{
    private static IBrowser _browser = null!;
    private IPage _page = null!;
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(400);

    private const string Html = """
        <html><head><title>Demo</title></head><body>
          <button id="go" class="btn primary" type="submit">Go</button>
          <input id="name" value="Ann">
          <input id="agree" type="checkbox">
          <button id="off" disabled>Off</button>
          <p id="status" style="display:none">Saved</p>
          <ul><li>a</li><li>b</li><li>c</li></ul>
          <script>
            setTimeout(() => {
              document.getElementById('status').style.display = 'block';
              document.getElementById('agree').checked = true;
              document.title = 'Done';
            }, 300);
          </script>
        </body></html>
        """;

    [Before(Class)]
    public static async Task Launch()
    {
        await new BrowserFetcher().DownloadAsync();
        _browser = await Puppeteer.LaunchAsync(new LaunchOptions { Headless = true });
    }

    [After(Class)]
    public static async Task Close() => await _browser.DisposeAsync();

    [Before(Test)]
    public async Task Open()
    {
        _page = await _browser.NewPageAsync();
        await _page.SetContentAsync(Html);
    }

    [After(Test)]
    public async Task Dispose() => await _page.DisposeAsync();

    private static async Task<string> FailureOf(Func<Task> assertion)
    {
        try { await assertion(); }
        catch (AssertionException e) { return e.Message; }
        throw new InvalidOperationException("The assertion passed, but a failure was expected.");
    }

    [Test]
    public async Task Element_checks_pass_when_they_hold()
    {
        await Check.That(_page).Element("#go").IsVisible().And().IsEnabled().And().HasText("Go").And().ContainsText("G")
            .And().HasClass("primary").And().HasTagName("BUTTON").And().HasAttribute("type", "submit").And().HasAttribute("class");
        await Check.That(_page).Element("#name").HasValue("Ann");
        await Check.That(_page).Element("#off").IsDisabled();
    }

    [Test]
    public async Task Checks_wait_for_the_page_to_change()
    {
        await Check.That(_page).Element("#status").IsVisible().And().HasText("Saved");
        await Check.That(_page).Element("#agree").IsChecked();
        await Check.That(_page).HasTitle("Done");
    }

    [Test]
    public async Task Puppeteer_selectors_work()
    {
        await Check.That(_page).Element("::-p-text(Go)").IsVisible();
    }

    [Test]
    public async Task A_check_that_never_holds_reports_what_the_browser_had()
    {
        var message = await FailureOf(async () => await Check.That(_page).Element("#go").WithTimeout(Short).HasText("Stop"));

        await Check.That(message).Contains("Expected text \"Stop\", but the text was \"Go\" within 400 ms");
        await Check.That(message).Contains("Check.That(_page).Element(\"#go\").WithTimeout(Short).HasText(\"Stop\")");
    }

    [Test]
    public async Task An_element_that_never_appears_fails_the_chain()
    {
        var message = await FailureOf(async () => await Check.That(_page).WithTimeout(Short).Element("#missing").IsVisible());

        await Check.That(message).Contains("No element found for '#missing' within 400 ms");
    }

    [Test]
    public async Task Text_comparison_follows_the_asserter_settings()
    {
        var assert = Asserter.NewStateful(s => s.DefaultStringComparison = StringComparison.OrdinalIgnoreCase);
        await assert.That(_page).Element("#go").HasText("go");
    }

    [Test]
    public async Task Soft_mode_collects_failures_and_goes_on()
    {
        var verify = new SoftAsserter();
        var button = (await _page.QuerySelectorAsync("#go"))!;

        await verify.That(button).WithTimeout(Short).HasText("Stop");
        await verify.That(button).WithTimeout(Short).IsHidden();
        await verify.That(button).IsVisible();

        await Check.That(verify.ErrorCount).Is(2);
    }

    [Test]
    public async Task Quantified_entries_check_every_element()
    {
        var items = await _page.QuerySelectorAllAsync("li");

        await Check.ThatEachOf(items).IsVisible();
        await Check.ThatAnyOf(items).HasText("b");
        await Check.That(_page).Elements("li").HasCount(3);
    }

    [Test]
    public async Task Projections_read_when_the_checks_run()
    {
        await Check.That(_page).Url().StartsWith("about:");
        await Check.That(_page).Element("#go").Text().Is("Go");
        await Check.That(_page).Element("#go").Attribute("type").Is("submit");
    }

    [Test]
    public async Task Hooks_get_the_chain_and_the_screenshot_hook_saves_a_file()
    {
        var dir = Path.Combine(Path.GetTempPath(), "catchy-puppeteer-" + Guid.NewGuid().ToString("N"));
        AssertionInfo? info = null;
        var assert = Asserter.NewStateful(s => s.OnAssertion =
        [
            i => { info = i; return default; },
            PuppeteerHooks.ScreenshotOnFailure(_page, dir),
        ]);

        try { await assert.That(_page).WithTimeout(Short).HasTitle("Nope"); } catch (AssertionException) { }

        await Check.That(info!.Chain).Is("assert.That(_page).WithTimeout(Short).HasTitle(\"Nope\")");
        await Check.That(Directory.GetFiles(dir, "*.png").Length).Is(1);
        Directory.Delete(dir, recursive: true);
    }

    [Test]
    public async Task A_passing_check_does_not_wait_for_the_timeout()
    {
        var watch = Stopwatch.StartNew();
        await Check.That(_page).Element("#go").IsVisible();
        await Check.That(watch.Elapsed).IsShorterThan(TimeSpan.FromSeconds(2));
    }

    // Compiles next to Catchy.Playwright, whose entries take Playwright types of the same names.
    private static async Task BothIntegrations(Microsoft.Playwright.IPage pwPage, Microsoft.Playwright.ILocator locator)
    {
        await Check.That(pwPage).HasTitle("x"); // the same method name as Puppeteer's page has
        await Check.That(locator).IsVisible();
    }
}
