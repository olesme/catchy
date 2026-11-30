using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;
using OpenQA.Selenium;

namespace Catchy
{
    public static partial class SeleniumAsserterExtensions
    {
        /// <summary>Starts assertions for a Selenium <see cref="IWebElement"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> That(this Asserter a, IWebElement value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);
    }

    /// <summary>
    /// Element checks wait: each polls the element until the condition holds or the timeout (the settings' default, see
    /// <see cref="WithTimeout"/>) passes, so they work on pages that are still updating.
    /// </summary>
    public static class SeleniumElementAssertionsExtensions
    {
        /// <summary>Sets how long the checks after it poll before they fail (<see cref="AssertionSettings.DefaultPollingTimeout"/> by default, 5 seconds).</summary>
        public static ValueAssertions<IWebElement> WithTimeout(this ValueAssertions<IWebElement> a, TimeSpan timeout,
            [CallerArgumentExpression(nameof(timeout))] string? expr = null)
        {
            a.GetPipeline().Slots.Set(PollingSlots.Timeout, timeout);
            a.Link("WithTimeout", expr);
            return a;
        }

        /// <summary>Asserts that the element is displayed.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsVisible(this ValueAssertions<IWebElement> a)
            => a.State("IsVisible", e => e.Displayed, true, "Expected the element to be visible");

        /// <summary>Asserts that the element is not displayed.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsHidden(this ValueAssertions<IWebElement> a)
            => a.State("IsHidden", e => e.Displayed, false, "Expected the element to be hidden");

        /// <summary>Asserts that the element is enabled.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsEnabled(this ValueAssertions<IWebElement> a)
            => a.State("IsEnabled", e => e.Enabled, true, "Expected the element to be enabled");

        /// <summary>Asserts that the element is disabled.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsDisabled(this ValueAssertions<IWebElement> a)
            => a.State("IsDisabled", e => e.Enabled, false, "Expected the element to be disabled");

        /// <summary>Asserts that the element (a checkbox, radio button or option) is selected.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsSelected(this ValueAssertions<IWebElement> a)
            => a.State("IsSelected", e => e.Selected, true, "Expected the element to be selected");

        /// <summary>Asserts that the element (a checkbox, radio button or option) is not selected.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> IsNotSelected(this ValueAssertions<IWebElement> a)
            => a.State("IsNotSelected", e => e.Selected, false, "Expected the element not to be selected");

        /// <summary>Asserts the element's visible text.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasText(this ValueAssertions<IWebElement> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("HasText", expr, e => e.Text, (actual, c) => string.Equals(actual, expected, c), $"Expected text \"{expected}\"", "text");

        /// <summary>Asserts that the element's visible text contains <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> ContainsText(this ValueAssertions<IWebElement> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("ContainsText", expr, e => e.Text, (actual, c) => actual is not null && actual.IndexOf(expected, c) >= 0,
                $"Expected text containing \"{expected}\"", "text");

        /// <summary>Asserts the element's current value (an input, a textarea, a select).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasValue(this ValueAssertions<IWebElement> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("HasValue", expr, e => e.GetDomProperty("value"), (actual, c) => string.Equals(actual, expected, c),
                $"Expected value \"{expected}\"", "value");

        /// <summary>Asserts that the element has the HTML attribute <paramref name="name"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasAttribute(this ValueAssertions<IWebElement> a, string name,
            [CallerArgumentExpression(nameof(name))] string? expr = null)
        {
            a.Link("HasAttribute", expr);
            a.Op(x => SeleniumChecks.Poll(
                () => ElementOf(x).GetDomAttribute(name),
                value => value is not null,
                _ => $"Expected the element to have the attribute \"{name}\"",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the HTML attribute <paramref name="name"/> has the value <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasAttribute(this ValueAssertions<IWebElement> a, string name, string expected,
            [CallerArgumentExpression(nameof(name))] string? nameExpr = null,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
        {
            a.Link("HasAttribute", nameExpr, expr);
            a.Op(x => SeleniumChecks.Poll(
                () => ElementOf(x).GetDomAttribute(name),
                value => string.Equals(value, expected, x.GetPipeline().Settings.DefaultStringComparison),
                value => $"Expected the attribute \"{name}\" to be \"{expected}\", but was {Quote(value)}",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the element's class attribute contains the class <paramref name="className"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasClass(this ValueAssertions<IWebElement> a, string className,
            [CallerArgumentExpression(nameof(className))] string? expr = null)
        {
            a.Link("HasClass", expr);
            a.Op(x => SeleniumChecks.Poll(
                () => ElementOf(x).GetDomAttribute("class"),
                value => value is not null && value.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Contains(className),
                value => $"Expected the class \"{className}\", but the classes were {Quote(value)}",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the element's tag name (case-insensitive: <c>"button"</c>).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IWebElement> HasTagName(this ValueAssertions<IWebElement> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("HasTagName", expr, e => e.TagName, (actual, _) => string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase),
                $"Expected the tag \"{expected}\"", "tag");

        /// <summary>The element's visible text, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Text(this ValueAssertions<IWebElement> a) => a.For(e => (string?)e.Text, "Text");

        /// <summary>The value of the HTML attribute <paramref name="name"/>, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Attribute(this ValueAssertions<IWebElement> a, string name,
            [CallerArgumentExpression(nameof(name))] string? expr = null)
        {
            a.Link("Attribute", expr);
            return a.For(e => e.GetDomAttribute(name));
        }

        /// <summary>The value of the computed CSS property <paramref name="name"/>, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> CssValue(this ValueAssertions<IWebElement> a, string name,
            [CallerArgumentExpression(nameof(name))] string? expr = null)
        {
            a.Link("CssValue", expr);
            return a.For(e => (string?)e.GetCssValue(name));
        }

        private static ValueAssertions<IWebElement> State(this ValueAssertions<IWebElement> a, string name,
            Func<IWebElement, bool> read, bool expected, string failure)
        {
            a.Link(name);
            a.Op(x => SeleniumChecks.Poll(() => read(ElementOf(x)), state => state == expected, _ => failure, x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        private static ValueAssertions<IWebElement> Reads(this ValueAssertions<IWebElement> a, string name, string? expr,
            Func<IWebElement, string?> read, Func<string?, StringComparison, bool> matches, string expected, string what)
        {
            a.Link(name, expr);
            a.Op(x => SeleniumChecks.Poll(
                () => read(ElementOf(x)),
                actual => matches(actual, x.GetPipeline().Settings.DefaultStringComparison),
                actual => $"{expected}, but the {what} was {Quote(actual)}",
                x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        // A null element (That(null!)) fails the check at once, with a message rather than a NullReferenceException.
        private static IWebElement ElementOf(ValueAssertions<IWebElement> a)
            => a.GetValue() ?? throw new InvalidOperationException("Expected an element, but was null");

        private static string Quote(string? value) => value is null ? "null" : $"\"{value}\"";
    }
}
