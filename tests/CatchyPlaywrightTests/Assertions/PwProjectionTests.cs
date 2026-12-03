using Catchy;
using CatchyPlaywrightTests.Support;
using static Catchy.StatelessAlias;

namespace CatchyPlaywrightTests.Assertions
{
    // The page and locator projections read their value when the checks run, not while the chain is built.
    public sealed class PwProjectionTests : PlaywrightTestFixture
    {
        protected override string InitialPageHtml => """
            <html><head><title>Before</title></head><body>
              <p id="text">before</p><input id="name" value="before"><ul><li>a</li></ul>
            </body></html>
            """;

        [Test]
        public async Task A_change_after_the_chain_is_built_is_seen()
        {
            var page = EnsurePage();

            var title = Check.That(page).Title().Is("After");
            var inner = Check.That(page.Locator("#text")).InnerText().Is("after");
            var content = Check.That(page.Locator("#text")).TextContent().Is("after");
            var html = Check.That(page.Locator("ul")).InnerHtml().Contains("<li>b</li>");
            var value = Check.That(page.Locator("#name")).InputValue().Is("after");
            var count = Check.That(page.Locator("li")).Count().Is(2);

            await page.EvaluateAsync("""
                () => {
                    document.title = 'After';
                    document.getElementById('text').textContent = 'after';
                    document.getElementById('name').value = 'after';
                    document.querySelector('ul').insertAdjacentHTML('beforeend', '<li>b</li>');
                }
                """);

            await title;
            await inner;
            await content;
            await html;
            await value;
            await count;
        }

        [Test]
        public async Task A_value_in_a_chain_is_read_after_the_checks_before_it()
        {
            var page = EnsurePage();
            await page.EvaluateAsync("() => setTimeout(() => { document.title = 'Ready'; }, 300)");

            await Check.That(page).HasTitle("Ready").And().Title().Is("Ready");
        }
    }
}
