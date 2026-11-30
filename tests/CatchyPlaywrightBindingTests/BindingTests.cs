using Catchy.Sdk;
using Xunit;

namespace CatchyPlaywrightBindingTests;

public class BindingTests
{
    // Every internal member PwExpect uses (Locator.ExpectAsync, Frame.ExpectAsync, FrameExpectOptions,
    // ExpectedTextValue, FrameExpectResult, ScriptsHelper.SerializedArgument) is bound here, or the message names the
    // one Playwright no longer has.
    [Fact]
    public void Playwright_has_the_internal_Expect_api()
        => PwExpect.EnsureAvailable();
}
