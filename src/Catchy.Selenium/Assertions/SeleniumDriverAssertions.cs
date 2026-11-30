using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;
using OpenQA.Selenium;

namespace Catchy
{
    public static partial class SeleniumAsserterExtensions
    {
        /// <summary>
        /// Starts assertions for a Selenium driver. The chain keeps the driver's type, so assertions for a particular
        /// driver (Catchy.Appium's for <c>AndroidDriver</c>) apply next to the ones for every <see cref="IWebDriver"/>.
        /// </summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> That<TDriver>(this Asserter a, TDriver value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            where TDriver : IWebDriver
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);
    }

    public static class SeleniumDriverAssertionsExtensions
    {
        /// <summary>Sets how long the waiting checks after it poll before they fail (<see cref="AssertionSettings.DefaultPollingTimeout"/> by default, 5 seconds).</summary>
        public static ValueAssertions<TDriver> WithTimeout<TDriver>(this ValueAssertions<TDriver> a, TimeSpan timeout,
            [CallerArgumentExpression(nameof(timeout))] string? expr = null)
            where TDriver : IWebDriver
        {
            a.GetPipeline().Slots.Set(PollingSlots.Timeout, timeout);
            a.Link("WithTimeout", expr);
            return a;
        }

        /// <summary>Asserts the current URL, waiting for it to become <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> HasUrl<TDriver>(this ValueAssertions<TDriver> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            where TDriver : IWebDriver
        {
            a.Link("HasUrl", expr);
            a.Op(x => SeleniumChecks.Poll(
                () => x.GetValue().Url,
                url => string.Equals(url, expected, x.GetPipeline().Settings.DefaultStringComparison),
                url => $"Expected URL \"{expected}\", but was \"{url}\"",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the page title, waiting for it to become <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<TDriver> HasTitle<TDriver>(this ValueAssertions<TDriver> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            where TDriver : IWebDriver
        {
            a.Link("HasTitle", expr);
            a.Op(x => SeleniumChecks.Poll(
                () => x.GetValue().Title,
                title => string.Equals(title, expected, x.GetPipeline().Settings.DefaultStringComparison),
                title => $"Expected title \"{expected}\", but was \"{title}\"",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>The current URL, read once when the checks run: <c>.Url().Contains("/checkout")</c>.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Url<TDriver>(this ValueAssertions<TDriver> a) where TDriver : IWebDriver => a.For(d => (string?)d.Url, "Url");

        /// <summary>The page title, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Title<TDriver>(this ValueAssertions<TDriver> a) where TDriver : IWebDriver => a.For(d => (string?)d.Title, "Title");

        /// <summary>The page source, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> PageSource<TDriver>(this ValueAssertions<TDriver> a) where TDriver : IWebDriver => a.For(d => (string?)d.PageSource, "PageSource");

        /// <summary>
        /// The element for <paramref name="by"/>, found when the checks run; it waits up to the timeout for the element
        /// to appear, and the chain fails when none does: <c>.Element(By.Id("submit")).IsVisible()</c>.
        /// </summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<IWebElement> Element<TDriver>(this ValueAssertions<TDriver> a, By by,
            [CallerArgumentExpression(nameof(by))] string? expr = null)
            where TDriver : IWebDriver
        {
            a.Link("Element", expr);
            var pipeline = a.GetPipeline();
            return a.For(d => SeleniumChecks.FindWithin(d, by, pipeline));
        }

        /// <summary>The elements for <paramref name="by"/>, found once when the checks run: <c>.Elements(By.CssSelector("li")).HasCount(3)</c>.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<IEnumerable<IWebElement>?> Elements<TDriver>(this ValueAssertions<TDriver> a, By by,
            [CallerArgumentExpression(nameof(by))] string? expr = null)
            where TDriver : IWebDriver
        {
            a.Link("Elements", expr);
            return a.For(d => (IEnumerable<IWebElement>?)d.FindElements(by));
        }
    }
}
