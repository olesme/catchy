using System.Diagnostics;
using Catchy;
using CatchyTestHelpers;
using OpenQA.Selenium;
using static Catchy.StatelessAlias;

namespace CatchySeleniumTests;

public class SeleniumAssertionTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(300);

    private static async Task<string> FailureOf(Func<Task> assertion)
    {
        try { await assertion(); }
        catch (AssertionException e) { return e.Message; }
        throw new InvalidOperationException("The assertion passed, but a failure was expected.");
    }

    [Test]
    public async Task Element_state_passes_when_it_holds()
    {
        var button = new FakeElement { Text = "Submit", TagName = "button" };
        button.Attributes["class"] = "btn primary";
        button.Attributes["type"] = "submit";

        await Check.That(button).IsVisible().And().IsEnabled().And().HasText("Submit").And().ContainsText("ubm")
            .And().HasTagName("BUTTON").And().HasClass("primary").And().HasAttribute("type", "submit").And().HasAttribute("class");
    }

    [Test]
    public async Task Element_checks_wait_for_the_page_to_change()
    {
        var banner = new FakeElement { Displayed = false, Text = "Loading" };
        FakeDriver.Later(150, () => { banner.Displayed = true; banner.Text = "Saved"; });

        await Check.That(banner).IsVisible().And().HasText("Saved");
    }

    [Test]
    public async Task A_check_that_never_holds_fails_after_the_timeout_with_what_it_saw()
    {
        var banner = new FakeElement { Text = "Loading" };

        var message = await FailureOf(async () => await Check.That(banner).WithTimeout(Short).HasText("Saved"));

        await Check.That(message).Contains("Expected text \"Saved\", but the text was \"Loading\" within 300 ms");
        await Check.That(message).Contains("Check.That(banner).WithTimeout(Short).HasText(\"Saved\")");
    }

    [Test]
    public async Task A_stale_element_is_retried()
    {
        var item = new FakeElement { StaleReads = 3 };
        await Check.That(item).IsVisible();
    }

    [Test]
    public async Task The_last_error_is_reported_when_the_element_stays_stale()
    {
        var item = new FakeElement { StaleReads = int.MaxValue };

        var message = await FailureOf(async () => await Check.That(item).WithTimeout(Short).IsVisible());

        await Check.That(message).Contains("(last error: StaleElementReferenceException: stale element reference");
    }

    [Test]
    public async Task Interim_errors_reach_the_hook()
    {
        var item = new FakeElement { StaleReads = 2 };
        var seen = new List<Exception>();
        var assert = Asserter.NewStateful(s => s.OnInterimError = [(ex, _) => { seen.Add(ex); return default; }]);

        await assert.That(item).IsVisible();

        await Check.That(seen.Count).Is(2);
    }

    [Test]
    public async Task A_null_element_fails_at_once()
    {
        var watch = Stopwatch.StartNew();
        var message = await FailureOf(async () => await Check.That((IWebElement)null!).IsVisible());

        await Check.That(message).Contains("Expected an element, but was null");
        await Check.That(watch.Elapsed).IsShorterThan(TimeSpan.FromSeconds(2));
    }

    [Test]
    public async Task Driver_waits_for_url_and_title()
    {
        var driver = new FakeDriver { Url = "https://shop/cart", Title = "Cart" };
        FakeDriver.Later(150, () => { driver.Url = "https://shop/checkout"; driver.Title = "Checkout"; });

        await Check.That(driver).HasUrl("https://shop/checkout").And().HasTitle("Checkout");
        await Check.That(driver).Url().Contains("/checkout");
    }

    [Test]
    public async Task Element_by_locator_waits_for_it_to_appear()
    {
        var driver = new FakeDriver();
        FakeDriver.Later(150, () => driver.Elements[By.Id("toast").ToString()] = new FakeElement { Text = "Done" });

        await Check.That(driver).Element(By.Id("toast")).IsVisible().And().HasText("Done");
    }

    [Test]
    public async Task Element_by_locator_fails_when_none_appears()
    {
        var driver = new FakeDriver();

        var message = await FailureOf(async () =>
            await Check.That(driver).WithTimeout(Short).Element(By.Id("toast")).IsVisible());

        await Check.That(message).Contains("No element found for By.Id: toast within 300 ms");
        await Check.That(message).Contains("Check.That(driver).WithTimeout(Short).Element(By.Id(\"toast\")).IsVisible()");
    }

    [Test]
    public async Task Hooks_get_the_chain_as_written()
    {
        var driver = new FakeDriver();
        driver.Elements[By.Id("save").ToString()] = new FakeElement();
        AssertionInfo? info = null;
        var assert = Asserter.NewStateful(s => s.OnAssertion = [i => { info = i; return default; }]);

        await assert.That(driver).Element(By.Id("save")).IsEnabled();

        await Check.That(info!.Chain).Is("assert.That(driver).Element(By.Id(\"save\")).IsEnabled()");
        await Check.That(info.Source.Member).Is(nameof(Hooks_get_the_chain_as_written));
    }

    [Test]
    public async Task Soft_mode_collects_failures_and_goes_on()
    {
        var verify = new SoftAsserter();
        var field = new FakeElement { Enabled = false };
        field.Properties["value"] = "draft";

        await verify.That(field).WithTimeout(Short).IsEnabled();
        await verify.That(field).WithTimeout(Short).HasValue("final");
        await verify.That(field).HasValue("draft");

        await Check.That(verify.ErrorCount).Is(2);
    }

    [Test]
    public async Task Quantified_entries_check_every_element()
    {
        IWebElement[] items = [new FakeElement { Text = "a" }, new FakeElement { Text = "b", Displayed = false }];

        await Check.ThatAnyOf(items).HasText("b");
        var message = await FailureOf(async () => await Check.ThatEachOf(items).WithTimeout(Short).IsVisible());
        await Check.That(message).Contains("Expected the element to be visible");
    }

    [Test]
    public async Task Projections_read_when_the_checks_run()
    {
        var link = new FakeElement { Text = "Docs" };
        link.Attributes["href"] = "/docs";
        var driver = new FakeDriver();
        driver.Elements[By.TagName("a").ToString()] = link;

        var chain = Check.That(link).Text().Is("Read the docs");
        link.Text = "Read the docs"; // changed after the chain is built, before it runs

        await chain;
        await Check.That(link).Attribute("href").StartsWith("/");
        await Check.That(link).CssValue("color").Contains("rgba");
        await Check.That(driver).Elements(By.TagName("a")).HasCount(1);
    }
}
