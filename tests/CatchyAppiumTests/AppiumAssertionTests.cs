using Catchy;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium.Enums;
using static Catchy.StatelessAlias;

namespace CatchyAppiumTests;

public class AppiumAssertionTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(300);

    private static async Task<string> FailureOf(Func<Task> assertion)
    {
        try { await assertion(); }
        catch (AssertionException e) { return e.Message; }
        throw new InvalidOperationException("The assertion passed, but a failure was expected.");
    }

    [Test]
    public async Task Context_checks_wait_for_a_web_view()
    {
        var device = new FakeDevice();
        using var driver = device.Android();
        FakeDevice.Later(150, () => { device.Contexts.Add("WEBVIEW_com.example.shop"); device.Context = "WEBVIEW_com.example.shop"; });

        await Check.That(driver).HasContext("WEBVIEW_com.example.shop").And().IsInContext("WEBVIEW_com.example.shop");
        await Check.That(driver).Context().StartsWith("WEBVIEW");
    }

    [Test]
    public async Task Orientation_and_keyboard()
    {
        var device = new FakeDevice();
        using var driver = device.Android();
        FakeDevice.Later(150, () => { device.Orientation = "LANDSCAPE"; device.KeyboardShown = true; });

        await Check.That(driver).HasOrientation(ScreenOrientation.Landscape).And().IsKeyboardShown();
        device.KeyboardShown = false;
        await Check.That(driver).IsKeyboardHidden();
    }

    [Test]
    public async Task Apps_installed_and_their_state()
    {
        var device = new FakeDevice();
        device.InstalledApps.Add("com.example.shop");
        device.AppStates["com.example.shop"] = (int)AppState.RunningInForeground;
        using var driver = device.Android();

        await Check.That(driver).IsAppInstalled("com.example.shop").And().IsAppNotInstalled("com.example.other")
            .And().HasAppState("com.example.shop", AppState.RunningInForeground);
    }

    [Test]
    public async Task Android_activity_package_and_lock()
    {
        var device = new FakeDevice { Locked = true };
        using var driver = device.Android();
        FakeDevice.Later(150, () => { device.Locked = false; device.CurrentActivity = ".CheckoutActivity"; });

        // The chain keeps the driver's type: common Appium checks and Android ones in one chain.
        await Check.That(driver).IsInContext("NATIVE_APP").And().IsUnlocked().And().HasCurrentActivity(".CheckoutActivity")
            .And().HasCurrentPackage("com.example.shop");
    }

    [Test]
    public async Task iOS_lock_and_app_state()
    {
        var device = new FakeDevice { Locked = true };
        device.AppStates["com.example.Shop"] = (int)AppState.RunningInBackground;
        using var driver = device.IOS();

        await Check.That(driver).IsLocked().And().HasAppState("com.example.Shop", AppState.RunningInBackground);
    }

    [Test]
    public async Task A_check_that_never_holds_reports_what_the_device_had()
    {
        var device = new FakeDevice();
        using var driver = device.Android();

        var message = await FailureOf(async () => await Check.That(driver).WithTimeout(Short).HasCurrentActivity(".CheckoutActivity"));

        await Check.That(message).Contains("Expected the activity \".CheckoutActivity\", but was \".MainActivity\" within 300 ms");
        await Check.That(message).Contains("Check.That(driver).WithTimeout(Short).HasCurrentActivity(\".CheckoutActivity\")");
    }

    [Test]
    public async Task A_busy_device_is_asked_again()
    {
        var device = new FakeDevice { TransientFailures = 2, Orientation = "LANDSCAPE" };
        using var driver = device.Android();

        await Check.That(driver).HasOrientation(ScreenOrientation.Landscape);
    }

    [Test]
    public async Task Soft_mode_collects_failures_and_goes_on()
    {
        var device = new FakeDevice();
        using var driver = device.Android();
        var verify = new SoftAsserter();

        await verify.That(driver).WithTimeout(Short).IsKeyboardShown();
        await verify.That(driver).WithTimeout(Short).IsLocked();
        await verify.That(driver).IsUnlocked();

        await Check.That(verify.ErrorCount).Is(2);
    }
}
