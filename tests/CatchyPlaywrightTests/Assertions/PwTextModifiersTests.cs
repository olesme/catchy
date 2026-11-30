using Catchy;
using CatchyPlaywrightTests.Support;
using CatchyTestHelpers;
using Microsoft.Playwright;
using static Catchy.StatelessAlias;

namespace CatchyPlaywrightTests.Assertions
{
    public sealed class PwTextModifiersTests : PlaywrightTestFixture
    {
        [Test]
        public async Task HasText_CaseInsensitive()
        {
            var page = EnsurePage();
            await Check.That(page.Locator("h1"))
                .HasText("TODOS")
                .IgnoringCase();
        }

        [Test]
        public async Task ContainsText_CaseInsensitive()
        {
            var page = EnsurePage();
            await Check.That(page.Locator("h1"))
                .ContainsText("TO")
                .IgnoringCase();

            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page.Locator("h1"))
                    .HasText("TO"));

            await Check.That(message).Contains("Locator expected to have text 'TO'");
        }

        [Test]
        public async Task StringComparisonModifiers_Available_On_All_Playwright_TextAware_Surfaces()
        {
            _ = Check.That((ILocator)null!)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            _ = Check.That((IPage)null!)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            _ = Check.That((IFrame?)null)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            _ = Check.That((IAPIResponse)null!)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            _ = Check.That((IBrowserContext)null!)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            _ = Check.That((IDownload)null!)
                .UsingOrdinal()
                .UsingCurrentCulture()
                .UsingInvariantCulture()
                .IgnoringCase()
                .RespectingCase();

            await Task.CompletedTask;
        }
    }
}
