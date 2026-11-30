using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Enums;
using OpenQA.Selenium.Appium.iOS;

namespace Catchy
{
    /// <summary>
    /// Mobile assertions on any Appium driver. <c>Check.That(driver)</c> is Catchy.Selenium's entry, which keeps the
    /// driver's type, so these apply next to the Selenium ones (<c>Element(By)</c>, <c>WithTimeout</c>). Each waits:
    /// it polls the device until the condition holds or the timeout passes.
    /// </summary>
    public static class AppiumDriverAssertionsExtensions
    {
        /// <summary>Asserts the current context, waiting for it: <c>"NATIVE_APP"</c> or a <c>"WEBVIEW_..."</c> one.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> IsInContext<TDriver>(this ValueAssertions<TDriver> a, string context,
            [CallerArgumentExpression(nameof(context))] string? expr = null)
            where TDriver : AppiumDriver
        {
            a.Link("IsInContext", expr);
            a.Op(x => SeleniumChecks.Poll(() => x.GetValue().Context, c => c == context,
                c => $"Expected the context \"{context}\", but was \"{c}\"", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that <paramref name="context"/> is available, waiting for it (a web view that loads).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> HasContext<TDriver>(this ValueAssertions<TDriver> a, string context,
            [CallerArgumentExpression(nameof(context))] string? expr = null)
            where TDriver : AppiumDriver
        {
            a.Link("HasContext", expr);
            a.Op(x => SeleniumChecks.Poll(() => (IReadOnlyList<string>)x.GetValue().Contexts, cs => cs.Contains(context),
                cs => $"Expected the context \"{context}\", but the contexts were [{string.Join(", ", cs ?? [])}]",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the screen orientation, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> HasOrientation<TDriver>(this ValueAssertions<TDriver> a, ScreenOrientation orientation,
            [CallerArgumentExpression(nameof(orientation))] string? expr = null)
            where TDriver : AppiumDriver
        {
            a.Link("HasOrientation", expr);
            a.Op(x => SeleniumChecks.Poll(() => x.GetValue().Orientation, o => o == orientation,
                o => $"Expected the orientation {orientation}, but was {o}", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the on-screen keyboard is shown, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> IsKeyboardShown<TDriver>(this ValueAssertions<TDriver> a)
            where TDriver : AppiumDriver
            => a.Flag("IsKeyboardShown", d => d.IsKeyboardShown(), true, "Expected the keyboard to be shown");

        /// <summary>Asserts that the on-screen keyboard is hidden, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> IsKeyboardHidden<TDriver>(this ValueAssertions<TDriver> a)
            where TDriver : AppiumDriver
            => a.Flag("IsKeyboardHidden", d => d.IsKeyboardShown(), false, "Expected the keyboard to be hidden");

        /// <summary>Asserts that the app <paramref name="appId"/> (package or bundle id) is installed, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> IsAppInstalled<TDriver>(this ValueAssertions<TDriver> a, string appId,
            [CallerArgumentExpression(nameof(appId))] string? expr = null)
            where TDriver : AppiumDriver
            => a.Flag("IsAppInstalled", d => d.IsAppInstalled(appId), true, $"Expected the app \"{appId}\" to be installed", expr);

        /// <summary>Asserts that the app <paramref name="appId"/> is not installed, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> IsAppNotInstalled<TDriver>(this ValueAssertions<TDriver> a, string appId,
            [CallerArgumentExpression(nameof(appId))] string? expr = null)
            where TDriver : AppiumDriver
            => a.Flag("IsAppNotInstalled", d => d.IsAppInstalled(appId), false, $"Expected the app \"{appId}\" not to be installed", expr);

        /// <summary>The current context, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Context<TDriver>(this ValueAssertions<TDriver> a) where TDriver : AppiumDriver
            => a.For(d => (string?)d.Context, "Context");

        internal static ValueAssertions<TDriver> Flag<TDriver>(this ValueAssertions<TDriver> a, string name,
            Func<TDriver, bool> read, bool expected, string failure, string? expr = null)
        {
            a.Link(name, expr);
            a.Op(x => SeleniumChecks.Poll(() => read(x.GetValue()), v => v == expected, _ => failure, x.GetPipeline(), x.IsSkipped()));
            return a;
        }
    }

    /// <summary>Assertions on an Android driver; they wait like the others.</summary>
    public static class AndroidDriverAssertionsExtensions
    {
        /// <summary>Asserts the current activity, waiting for it (<c>".MainActivity"</c>).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<AndroidDriver> HasCurrentActivity(this ValueAssertions<AndroidDriver> a, string activity,
            [CallerArgumentExpression(nameof(activity))] string? expr = null)
        {
            a.Link("HasCurrentActivity", expr);
            a.Op(x => SeleniumChecks.Poll(() => x.GetValue().CurrentActivity, v => v == activity,
                v => $"Expected the activity \"{activity}\", but was \"{v}\"", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the current package, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<AndroidDriver> HasCurrentPackage(this ValueAssertions<AndroidDriver> a, string package,
            [CallerArgumentExpression(nameof(package))] string? expr = null)
        {
            a.Link("HasCurrentPackage", expr);
            a.Op(x => SeleniumChecks.Poll(() => x.GetValue().CurrentPackage, v => v == package,
                v => $"Expected the package \"{package}\", but was \"{v}\"", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the device is locked, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<AndroidDriver> IsLocked(this ValueAssertions<AndroidDriver> a)
            => a.Flag("IsLocked", d => d.IsLocked(), true, "Expected the device to be locked");

        /// <summary>Asserts that the device is unlocked, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<AndroidDriver> IsUnlocked(this ValueAssertions<AndroidDriver> a)
            => a.Flag("IsUnlocked", d => d.IsLocked(), false, "Expected the device to be unlocked");

        /// <summary>Asserts the state of the app <paramref name="appId"/>, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<AndroidDriver> HasAppState(this ValueAssertions<AndroidDriver> a, string appId, AppState state,
            [CallerArgumentExpression(nameof(appId))] string? appExpr = null,
            [CallerArgumentExpression(nameof(state))] string? stateExpr = null)
            => AppStates.Check(a, d => d.GetAppState(appId), appId, state, appExpr, stateExpr);
    }

    /// <summary>Assertions on an iOS driver; they wait like the others.</summary>
    public static class IOSDriverAssertionsExtensions
    {
        /// <summary>Asserts that the device is locked, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IOSDriver> IsLocked(this ValueAssertions<IOSDriver> a)
            => a.Flag("IsLocked", d => d.IsLocked(), true, "Expected the device to be locked");

        /// <summary>Asserts that the device is unlocked, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IOSDriver> IsUnlocked(this ValueAssertions<IOSDriver> a)
            => a.Flag("IsUnlocked", d => d.IsLocked(), false, "Expected the device to be unlocked");

        /// <summary>Asserts the state of the app <paramref name="appId"/>, waiting for it.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IOSDriver> HasAppState(this ValueAssertions<IOSDriver> a, string appId, AppState state,
            [CallerArgumentExpression(nameof(appId))] string? appExpr = null,
            [CallerArgumentExpression(nameof(state))] string? stateExpr = null)
            => AppStates.Check(a, d => d.GetAppState(appId), appId, state, appExpr, stateExpr);
    }

    internal static class AppStates
    {
        internal static ValueAssertions<TDriver> Check<TDriver>(ValueAssertions<TDriver> a, Func<TDriver, AppState> read,
            string appId, AppState state, string? appExpr, string? stateExpr)
        {
            a.Link("HasAppState", appExpr, stateExpr);
            a.Op(x => SeleniumChecks.Poll(() => read(x.GetValue()), s => s == state,
                s => $"Expected the app \"{appId}\" to be {state}, but it was {s}", x.GetPipeline(), x.IsSkipped()));
            return a;
        }
    }
}
