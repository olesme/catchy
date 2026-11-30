using Catchy;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using static Catchy.StatelessAlias;

namespace CatchySeleniumTests;

// Against a real headless Chrome (Selenium Manager provides the matching driver), on a page that changes after load.
[NotInParallel]
public class ChromeTests
{
    private const string Page = """
        <html><head><title>Demo</title></head><body>
          <button id="go" class="btn primary">Go</button>
          <input id="name" value="Ann">
          <p id="status" style="display:none">Saved</p>
          <script>setTimeout(() => { document.getElementById('status').style.display = 'block'; document.title = 'Done'; }, 300);</script>
        </body></html>
        """;

    [Test]
    public async Task Checks_wait_for_a_live_page()
    {
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        using var driver = new ChromeDriver(options);
        driver.Navigate().GoToUrl("data:text/html;charset=utf-8," + Uri.EscapeDataString(Page));

        await Check.That(driver).Element(By.Id("go")).IsVisible().And().HasText("Go").And().HasClass("primary").And().HasTagName("button");
        await Check.That(driver).Element(By.Id("name")).HasValue("Ann").And().HasAttribute("value", "Ann");
        await Check.That(driver).Element(By.Id("status")).IsVisible().And().HasText("Saved");
        await Check.That(driver).HasTitle("Done");
        await Check.That(driver).Elements(By.TagName("button")).HasCount(1);
    }
}
