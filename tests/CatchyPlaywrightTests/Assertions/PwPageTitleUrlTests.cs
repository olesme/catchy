using System.Text.RegularExpressions;
using Catchy;
using CatchyPlaywrightTests.Support;
using CatchyTestHelpers;
using static Catchy.StatelessAlias;

namespace CatchyPlaywrightTests.Assertions
{
    // Page title and URL. The pages are served by routing, so URLs are real ones without a server.
    public sealed class PwPageTitleUrlTests : PlaywrightTestFixture
    {
        private const float Short = 300;

        private async Task GoToCartAsync()
        {
            var page = EnsurePage();
            await page.RouteAsync("**/*", route => route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = "<title>Cart</title><script>setTimeout(() => { document.title = 'Checkout'; history.pushState({}, '', '/checkout'); }, 300);</script>",
            }));
            await page.GotoAsync("https://shop.example/cart");
        }

        [Test]
        public async Task Waits_for_the_title_and_the_url()
        {
            await GoToCartAsync();
            var page = EnsurePage();

            await Check.That(page).HasTitle("Checkout").And().HasUrl("https://shop.example/checkout")
                .And().HasTitle(new Regex("^Check")).And().HasUrl(new Regex("/checkout$"))
                .And().DoesNotHaveTitle("Cart").And().DoesNotHaveUrl("https://shop.example/cart")
                .And().DoesNotHaveTitle(new Regex("^Cart")).And().DoesNotHaveUrl(new Regex("/cart$"));
        }

        [Test]
        public async Task Case_follows_the_asserter_settings()
        {
            await GoToCartAsync();
            var page = EnsurePage();
            var assert = Asserter.NewStateful(s => s.DefaultStringComparison = StringComparison.OrdinalIgnoreCase);

            await assert.That(page).HasTitle("checkout").And().HasUrl("HTTPS://SHOP.EXAMPLE/CHECKOUT");
        }

        [Test]
        public async Task A_relative_url_is_resolved_against_the_base_url()
        {
            await using var context = await PlaywrightBrowserSession.Browser.NewContextAsync(new() { BaseURL = "https://shop.example" });
            var page = await context.NewPageAsync();
            await page.RouteAsync("**/*", route => route.FulfillAsync(new() { ContentType = "text/html", Body = "<title>Orders</title>" }));
            await page.GotoAsync("/orders");

            await Check.That(page).HasUrl("/orders").And().DoesNotHaveUrl("/cart");
        }

        [Test]
        public async Task Failures_show_what_the_browser_had()
        {
            await GoToCartAsync();
            var page = EnsurePage();
            await Check.That(page).HasTitle("Checkout");

            var title = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page).WithTimeout(Short).HasTitle("Basket"));
            var url = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page).WithTimeout(Short).DoesNotHaveUrl(new Regex("checkout")));

            await Check.That(title).Contains("Page title expected to be 'Basket'").And().Contains("But was: 'Checkout'");
            await Check.That(url).Contains("Page URL expected").And().Contains("But was: 'https://shop.example/checkout'");
        }
    }
}
