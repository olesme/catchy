using Catchy;
using CatchyPlaywrightTests.Support;
using CatchyTestHelpers;
using static Catchy.StatelessAlias;

namespace CatchyPlaywrightTests.Assertions
{
    public sealed class PwInnerTextTests : PlaywrightTestFixture
    {
        [Test]
        public async Task InnerTextIs()
        {
            var page = EnsurePage();
            await Check.That(page.Locator("h1")).InnerText().Is("todos");
            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
            await Check.That(page.Locator("h1")).InnerText().Is("wrong")
            );
            await Check.That(message).Contains("Expected \"todos\" to equal \"wrong\"");
            await Check.That(message).Contains("InnerText");
        }

        [Test]
        public async Task InnerTextContains()
        {
            var page = EnsurePage();
            await Check.That(page.Locator("h1")).InnerText().Contains("odo");
            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
            await Check.That(page.Locator("h1")).InnerText().Contains("dod")
            );
            await Check.That(message).Contains("Expected \"todos\" to contain \"dod\"");
            await Check.That(message).Contains("InnerText");
        }
    }
}
