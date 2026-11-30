using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy.Sdk;
using PuppeteerSharp;

namespace Catchy
{
    public static partial class PuppeteerAsserterExtensions
    {
        /// <summary>Starts assertions for a PuppeteerSharp <see cref="IElementHandle"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> That(this Asserter a, IElementHandle value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);
    }

    /// <summary>
    /// Element checks wait inside the browser: the condition is evaluated on every animation frame until it holds or the
    /// timeout passes. A detached element never matches.
    /// </summary>
    public static class PuppeteerElementAssertionsExtensions
    {
        /// <summary>Sets how long the checks after it wait (<see cref="AssertionSettings.DefaultPollingTimeout"/> by default).</summary>
        public static ValueAssertions<IElementHandle> WithTimeout(this ValueAssertions<IElementHandle> a, TimeSpan timeout,
            [CallerArgumentExpression(nameof(timeout))] string? expr = null)
        {
            a.GetPipeline().Slots.Set(PollingSlots.Timeout, timeout);
            a.Link("WithTimeout", expr);
            return a;
        }

        /// <summary>Asserts that the element is visible: attached, displayed, not <c>visibility: hidden</c>, with a box.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsVisible(this ValueAssertions<IElementHandle> a)
            => a.State("IsVisible", PuppeteerChecks.Visible, "true", "Expected the element to be visible");

        /// <summary>Asserts that the element is not visible (or no longer attached).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsHidden(this ValueAssertions<IElementHandle> a)
            => a.State("IsHidden", PuppeteerChecks.Visible, "false", "Expected the element to be hidden");

        /// <summary>Asserts that the element is enabled (not <c>disabled</c>).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsEnabled(this ValueAssertions<IElementHandle> a)
            => a.State("IsEnabled", "el => !el.disabled", "true", "Expected the element to be enabled");

        /// <summary>Asserts that the element is disabled.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsDisabled(this ValueAssertions<IElementHandle> a)
            => a.State("IsDisabled", "el => !!el.disabled", "true", "Expected the element to be disabled");

        /// <summary>Asserts that the checkbox or radio button is checked.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsChecked(this ValueAssertions<IElementHandle> a)
            => a.State("IsChecked", "el => el.checked === true", "true", "Expected the element to be checked");

        /// <summary>Asserts that the checkbox or radio button is not checked.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> IsNotChecked(this ValueAssertions<IElementHandle> a)
            => a.State("IsNotChecked", "el => el.checked === true", "false", "Expected the element not to be checked");

        /// <summary>Asserts the element's visible text (<c>innerText</c>).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasText(this ValueAssertions<IElementHandle> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("HasText", expr, "el => el.innerText", "eq", expected, $"Expected text \"{expected}\"", "text");

        /// <summary>Asserts that the element's visible text contains <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> ContainsText(this ValueAssertions<IElementHandle> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("ContainsText", expr, "el => el.innerText", "has", expected, $"Expected text containing \"{expected}\"", "text");

        /// <summary>Asserts the element's current value (an input, a textarea, a select).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasValue(this ValueAssertions<IElementHandle> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
            => a.Reads("HasValue", expr, "el => el.value", "eq", expected, $"Expected value \"{expected}\"", "value");

        /// <summary>Asserts that the element has the HTML attribute <paramref name="name"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasAttribute(this ValueAssertions<IElementHandle> a, string name,
            [CallerArgumentExpression(nameof(name))] string? expr = null)
        {
            a.Link("HasAttribute", expr);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, $"el => el.getAttribute({Js(name)})", "notnull", null, false,
                _ => $"Expected the element to have the attribute \"{name}\"", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the HTML attribute <paramref name="name"/> has the value <paramref name="expected"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasAttribute(this ValueAssertions<IElementHandle> a, string name, string expected,
            [CallerArgumentExpression(nameof(name))] string? nameExpr = null,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
        {
            a.Link("HasAttribute", nameExpr, expr);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, $"el => el.getAttribute({Js(name)})", "eq", expected,
                PuppeteerChecks.IgnoresCase(x.GetPipeline()),
                actual => $"Expected the attribute \"{name}\" to be \"{expected}\", but was {Quote(actual)}", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts that the element has the class <paramref name="className"/>.</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasClass(this ValueAssertions<IElementHandle> a, string className,
            [CallerArgumentExpression(nameof(className))] string? expr = null)
        {
            a.Link("HasClass", expr);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, $"el => el.classList.contains({Js(className)})", "true", null, false,
                _ => $"Expected the class \"{className}\"", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>Asserts the element's tag name (case-insensitive: <c>"button"</c>).</summary>
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<IElementHandle> HasTagName(this ValueAssertions<IElementHandle> a, string expected,
            [CallerArgumentExpression(nameof(expected))] string? expr = null)
        {
            a.Link("HasTagName", expr);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, "el => el.tagName", "eq", expected, true,
                actual => $"Expected the tag \"{expected}\", but the tag was {Quote(actual)}", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        /// <summary>The element's visible text, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Text(this ValueAssertions<IElementHandle> a)
        {
            a.Link("Text");
            return new ValueAssertions<string?>(a.GetPipeline(), () => a.GetValue().EvaluateFunctionAsync<string?>("el => el.innerText"));
        }

        /// <summary>The value of the HTML attribute <paramref name="name"/>, read once when the checks run.</summary>
        [DebuggerHidden, StackTraceHidden]
        public static ValueAssertions<string?> Attribute(this ValueAssertions<IElementHandle> a, string name,
            [CallerArgumentExpression(nameof(name))] string? expr = null)
        {
            a.Link("Attribute", expr);
            return new ValueAssertions<string?>(a.GetPipeline(), () => a.GetValue().EvaluateFunctionAsync<string?>($"el => el.getAttribute({Js(name)})"));
        }

        private static ValueAssertions<IElementHandle> State(this ValueAssertions<IElementHandle> a, string name, string reader,
            string expected, string failure)
        {
            a.Link(name);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, reader, expected, null, false, _ => failure, x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        private static ValueAssertions<IElementHandle> Reads(this ValueAssertions<IElementHandle> a, string name, string? expr,
            string reader, string op, string expected, string failure, string what)
        {
            a.Link(name, expr);
            a.Op(x => PuppeteerChecks.OnElement(x.GetValue, reader, op, expected, PuppeteerChecks.IgnoresCase(x.GetPipeline()),
                actual => $"{failure}, but the {what} was {Quote(actual)}", x.GetPipeline(), x.IsSkipped()));
            return a;
        }

        // A .NET string as a JavaScript string literal.
        private static string Js(string value) => System.Text.Json.JsonSerializer.Serialize(value);

        private static string Quote(object? value) => value is null ? "null" : $"\"{value}\"";
    }
}
