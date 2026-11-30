using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;
using OpenQA.Selenium;

namespace Catchy
{
    public static partial class SeleniumAsserterExtensions
    {
        /// <summary>Starts assertions for a Selenium <see cref="IWebDriver"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebDriver> That(this Asserter a, IWebDriver value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);
    }

    public static class SeleniumDriverAssertionsExtensions
    {
        /// <summary>Sets how long the waiting checks after it poll before they fail (<see cref="AssertionSettings.DefaultPollingTimeout"/> by default, 5 seconds).</summary>
        public static ValueAssertions<IWebDriver> WithTimeout(this ValueAssertions<IWebDriver> a, TimeSpan timeout,
            [CallerArgumentExpression(nameof(timeout))] string? expr = null)
        {
            a.GetPipeline().Slots.Set(PollingSlots.Timeout, timeout);
            a.Link("WithTimeout", expr);
            return a;
        }

        /// <summary>Asserts the current URL, waiting for it to become <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebDriver> HasUrl(this ValueAssertions<IWebDriver> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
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
        public static ValueAssertions<IWebDriver> HasTitle(this ValueAssertions<IWebDriver> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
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
        public static ValueAssertions<string?> Url(this ValueAssertions<IWebDriver> a) => a.For(d => (string?)d.Url, "Url");

        /// <summary>The page title, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Title(this ValueAssertions<IWebDriver> a) => a.For(d => (string?)d.Title, "Title");

        /// <summary>The page source, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> PageSource(this ValueAssertions<IWebDriver> a) => a.For(d => (string?)d.PageSource, "PageSource");

        /// <summary>
        /// The element for <paramref name="by"/>, found when the checks run; it waits up to the timeout for the element
        /// to appear, and the chain fails when none does: <c>.Element(By.Id("submit")).IsVisible()</c>.
        /// </summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<IWebElement> Element(this ValueAssertions<IWebDriver> a, By by,
            [CallerArgumentExpression(nameof(by))] string? expr = null)
        {
            a.Link("Element", expr);
            var pipeline = a.GetPipeline();
            return a.For(d => SeleniumChecks.FindWithin(d, by, pipeline));
        }

        /// <summary>The elements for <paramref name="by"/>, found once when the checks run: <c>.Elements(By.CssSelector("li")).HasCount(3)</c>.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<IEnumerable<IWebElement>?> Elements(this ValueAssertions<IWebDriver> a, By by,
            [CallerArgumentExpression(nameof(by))] string? expr = null)
        {
            a.Link("Elements", expr);
            return a.For(d => (IEnumerable<IWebElement>?)d.FindElements(by));
        }
    }
}
