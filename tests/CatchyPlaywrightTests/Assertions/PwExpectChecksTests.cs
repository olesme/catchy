using System.Text.RegularExpressions;
using Catchy;
using CatchyPlaywrightTests.Support;
using CatchyTestHelpers;
using Microsoft.Playwright;
using static Catchy.StatelessAlias;

namespace CatchyPlaywrightTests.Assertions
{
    // Every locator check that runs on Playwright's Expect through PwExpect, as it holds and negated, plus failures that
    // keep Playwright's wording.
    public sealed class PwExpectChecksTests : PlaywrightTestFixture
    {
        protected override string InitialPageHtml => """
            <html><body>
              <button id="save" class="btn primary" data-kind="action" aria-describedby="hint" style="color: rgb(255, 0, 0)">Save</button>
              <span id="hint">Saves the order</span>
              <input id="name" value="Ann">
              <input id="email" aria-invalid="true" aria-errormessage="err"><span id="err">Email is required</span>
              <input id="agree" type="checkbox" checked>
              <input id="news" type="checkbox">
              <input id="off" disabled>
              <div id="empty"></div>
              <select id="colors" multiple><option selected>red</option><option selected>blue</option><option>green</option></select>
              <ul><li>a</li><li>b</li><li>c</li></ul>
              <p id="far" style="position:absolute; top:5000px">far away</p>
            </body></html>
            """;

        private static readonly float Short = 300;

        [Test]
        public async Task States()
        {
            var page = EnsurePage();
            await page.FocusAsync("#name");

            await Check.That(page.Locator("#save")).IsVisible().And().IsNotHidden().And().IsAttached().And().IsEnabled()
                .And().IsNotDisabled().And().IsInViewport();
            await Check.That(page.Locator("#missing")).IsHidden().And().IsNotAttached().And().IsNotVisible();
            await Check.That(page.Locator("#off")).IsDisabled().And().IsNotEnabled().And().IsNotEditable();
            await Check.That(page.Locator("#name")).IsEditable().And().IsFocused().And().IsNotEmpty();
            await Check.That(page.Locator("#save")).IsNotFocused();
            await Check.That(page.Locator("#empty")).IsEmpty();
            await Check.That(page.Locator("#agree")).IsChecked().And().IsChecked(true);
            await Check.That(page.Locator("#news")).IsNotChecked().And().IsChecked(false);
            await Check.That(page.Locator("#far")).IsNotInViewport();
            await Check.That(page.Locator("#save")).WithViewportRatio(0.5f).IsInViewport();
        }

        [Test]
        public async Task Text()
        {
            var page = EnsurePage();

            await Check.That(page.Locator("#save")).HasText("Save").And().ContainsText("av").And().HasText(new Regex("^S"))
                .And().DoesNotHaveText("Cancel").And().DoesNotContainText("zz").And().DoesNotHaveText(new Regex("^C"));
            await Check.That(page.Locator("li")).HasText(["a", "b", "c"]).And().DoesNotHaveText(["x", "y", "z"]);
        }

        [Test]
        public async Task Attributes_class_css_id_count()
        {
            var page = EnsurePage();
            var save = page.Locator("#save");

            await Check.That(save).HasAttribute("data-kind", "action").And().HasAttribute("data-kind", new Regex("^act"))
                .And().DoesNotHaveAttribute("data-kind", "other").And().DoesNotHaveAttribute("data-kind", new Regex("^x"));
            await Check.That(save).HasClass("btn primary").And().HasClass(new Regex("primary")).And().ContainsClass("btn")
                .And().DoesNotHaveClass("other").And().DoesNotHaveClass(new Regex("^x")).And().DoesNotContainClass("danger");
            await Check.That(save).HasCss("color", "rgb(255, 0, 0)").And().HasCss("color", new Regex("255"))
                .And().DoesNotHaveCss("color", "rgb(0, 0, 0)").And().DoesNotHaveCss("color", new Regex("^hsl"));
            await Check.That(save).HasId("save").And().HasId(new Regex("^sa")).And().DoesNotHaveId("other").And().DoesNotHaveId(new Regex("^x"));
            await Check.That(page.Locator("li")).HasCount(3).And().DoesNotHaveCount(2);
        }

        [Test]
        public async Task Values_and_properties()
        {
            var page = EnsurePage();

            await Check.That(page.Locator("#name")).HasValue("Ann").And().HasValue(new Regex("^A")).And().DoesNotHaveValue("Bob")
                .And().DoesNotHaveValue(new Regex("^B")).And().HasJsProperty("value", "Ann").And().DoesNotHaveJsProperty("value", "Bob");
            await Check.That(page.Locator("#colors")).HasValues(["red", "blue"]).And().DoesNotHaveValues(["green"]);
        }

        [Test]
        public async Task Accessibility()
        {
            var page = EnsurePage();
            var save = page.Locator("#save");

            await Check.That(save).HasAccessibleName("Save").And().HasAccessibleName(new Regex("^Sa")).And().DoesNotHaveAccessibleName("Cancel")
                .And().DoesNotHaveAccessibleName(new Regex("^C"));
            await Check.That(save).HasAccessibleDescription("Saves the order").And().HasAccessibleDescription(new Regex("order$"))
                .And().DoesNotHaveAccessibleDescription("other").And().DoesNotHaveAccessibleDescription(new Regex("^x"));
            await Check.That(page.Locator("#email")).HasAccessibleErrorMessage("Email is required").And().DoesNotHaveAccessibleErrorMessage("other");
            await Check.That(save).HasRole(AriaRole.Button).And().DoesNotHaveRole(AriaRole.Link);
            await Check.That(save).MatchesAriaSnapshot("- button \"Save\"").And().DoesNotMatchAriaSnapshot("- link \"Save\"");
        }

        [Test]
        public async Task A_failure_keeps_Playwrights_wording_with_the_received_value()
        {
            var page = EnsurePage();

            var text = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page.Locator("#save")).WithTimeout(Short).HasText("Cancel"));
            var state = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page.Locator("#save")).WithTimeout(Short).IsNotVisible());
            var count = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Check.That(page.Locator("li")).WithTimeout(Short).HasCount(5));

            await Check.That(text).Contains("Locator expected to have text 'Cancel'").And().Contains("But was: 'Save'").And().Contains("Call log:");
            await Check.That(state).Contains("Locator expected not to be visible");
            await Check.That(count).Contains("Locator expected to have count '5'").And().Contains("But was: '3'");
        }
    }
}
