using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Catchy.Sdk
{
    /// <summary>An expected text for <see cref="PwExpect"/>: a string or a pattern, as Playwright's <c>Expect</c> takes it.</summary>
    public sealed class PwExpectedText
    {
        public string? Text { get; init; }
        public Regex? Pattern { get; init; }
        public bool MatchSubstring { get; init; }
        public bool NormalizeWhiteSpace { get; init; }
        public bool? IgnoreCase { get; init; }
    }

    /// <summary>What <see cref="PwExpect"/> passes to Playwright's <c>Expect</c> for one expression.</summary>
    public sealed class PwExpectOptions
    {
        public bool IsNot { get; init; }
        public float? TimeoutMs { get; init; }
        public IReadOnlyList<PwExpectedText>? ExpectedText { get; init; }
        public float? ExpectedNumber { get; init; }
        /// <summary>A value compared in the browser (<c>to.have.property</c>), serialized the way Playwright serializes it.</summary>
        public object? ExpectedValue { get; init; }
        public object? ExpressionArg { get; init; }
        public bool UseInnerText { get; init; }
    }

    /// <summary>
    /// Playwright's answer to an expectation: whether it matched, the value the browser had, and the call log. The
    /// browser waited for it (re-resolving the locator) up to the timeout.
    /// </summary>
    public sealed record PwExpectResult(bool Matches, bool IsNot, object? Received, IReadOnlyList<string> Log, string? ErrorMessage)
    {
        /// <summary>Whether the expectation held: Playwright reports a negated one (<see cref="PwExpectOptions.IsNot"/>) as not matched when it holds.</summary>
        public bool Passed => Matches != IsNot;
    }

    /// <summary>
    /// Playwright's <c>Expect</c> without its exception: the expression (<c>"to.be.visible"</c>, <c>"to.have.text"</c>,
    /// <c>"to.have.property"</c>, ...) is evaluated inside the browser, which waits and re-resolves the locator, and the
    /// result comes back with the value the browser saw, for a message of the caller's own and for soft mode.
    /// </summary>
    /// <remarks>
    /// The path is internal to Playwright (<c>Locator.ExpectAsync</c>, <c>Frame.ExpectAsync</c>, <c>FrameExpectOptions</c>,
    /// <c>FrameExpectResult</c>); it is bound once, and a Playwright version without it fails with a message naming
    /// the missing member instead of falling back to something else.
    /// </remarks>
    public static class PwExpect
    {
        private static readonly Lazy<Binding> Bound = new(() => Binding.Create(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>Throws when the installed Playwright lacks the internal Expect path; for a test that guards the binding.</summary>
        public static void EnsureAvailable() => _ = Bound.Value;

        /// <summary>Evaluates <paramref name="expression"/> for <paramref name="locator"/>; <paramref name="title"/> names the call in the trace.</summary>
        public static async Task<PwExpectResult> OnLocatorAsync(ILocator locator, string expression, PwExpectOptions options, string? title = null)
        {
            var b = Bound.Value;
            if (!b.Locator.IsInstanceOfType(locator))
                throw new ArgumentException($"PwExpect needs a locator created by Playwright, not {locator.GetType().FullName}.", nameof(locator));
            var task = (Task)b.LocatorExpect.Invoke(locator, [expression, b.Options(options), title])!;
            return await b.ResultAsync(task, options.IsNot).ConfigureAwait(false);
        }

        /// <summary>
        /// Evaluates <paramref name="expression"/> in <paramref name="frame"/>, for the element <paramref name="selector"/>
        /// selects, or for the frame itself (<c>to.have.title</c>, <c>to.have.url</c>) when it is null.
        /// </summary>
        public static async Task<PwExpectResult> OnFrameAsync(IFrame frame, string? selector, string expression, PwExpectOptions options)
        {
            var b = Bound.Value;
            if (!b.Frame.IsInstanceOfType(frame))
                throw new ArgumentException($"PwExpect needs a frame created by Playwright, not {frame.GetType().FullName}.", nameof(frame));
            var task = (Task)b.FrameExpect.Invoke(frame, [selector, expression, b.Options(options)])!;
            return await b.ResultAsync(task, options.IsNot).ConfigureAwait(false);
        }

        /// <summary>A received value as text for a message (a string as it is, anything else as JSON).</summary>
        public static string Format(object? received) => received switch
        {
            null => "null",
            System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.String } s => s.GetString() ?? "",
            System.Text.Json.JsonElement e => e.GetRawText(),
            _ => received.ToString() ?? "",
        };

        /// <summary>Playwright's expect timeout when the chain sets none (<c>Assertions.SetDefaultExpectTimeout</c>, 5 seconds by default).</summary>
        public static float DefaultTimeoutMs => (float)Bound.Value.DefaultTimeout.GetValue(null)!;

        /// <summary>The base URL <paramref name="context"/> was created with (<c>BaseURL</c> in its options), or null.</summary>
        public static string? BaseUrlOf(IBrowserContext context) => Bound.Value.BaseUrl.GetValue(context) as string;

        /// <summary><paramref name="url"/> resolved against a context's base URL, as Playwright's <c>ToHaveURLAsync</c> resolves it.</summary>
        public static string UrlAgainstBase(string? baseUrl, string url)
            => (string)Bound.Value.ConstructUrl.Invoke(null, [baseUrl, url])!;

        /// <summary>
        /// The failure in Playwright's own wording: <paramref name="message"/> (<c>"Locator expected to be visible"</c>,
        /// negated for <paramref name="isNot"/>), the expected and received values when there is an expected one, and the
        /// call log.
        /// </summary>
        public static string FailureMessage(string message, bool isNot, object? expected, PwExpectResult? result)
        {
            if (isNot) message = message.Replace("expected to", "expected not to");
            if (result?.ErrorMessage is { } error) message += "\n" + error;
            var log = result?.Log is { Count: > 0 } lines ? "\nCall log:\n" + string.Join("\n", lines) : "";
            var text = expected is null
                ? $"{message} {log}"
                : $"{message} '{FormatExpected(expected)}'\nBut was: '{Format(result?.Received)}' {log}";
            return text.Trim();
        }

        private static string FormatExpected(object expected) => expected switch
        {
            string s => s,
            Regex r => r.ToString(),
            System.Collections.IEnumerable items => "[" + string.Join(", ", items.Cast<object>().Select(i => $"'{i}'")) + "]",
            _ => expected.ToString() ?? "",
        };

        private sealed class Binding
        {
            private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            public Type Locator { get; init; } = null!;
            public Type Frame { get; init; } = null!;
            public MethodInfo LocatorExpect { get; init; } = null!;
            public MethodInfo FrameExpect { get; init; } = null!;
            public Type OptionsType { get; init; } = null!;
            public Type TextType { get; init; } = null!;
            public MethodInfo Serialize { get; init; } = null!;
            public Func<object, bool, PwExpectResult> ReadResult { get; init; } = null!;
            public Dictionary<string, PropertyInfo> OptionProps { get; init; } = null!;
            public Dictionary<string, PropertyInfo> TextProps { get; init; } = null!;
            public FieldInfo DefaultTimeout { get; init; } = null!;
            public MethodInfo ConstructUrl { get; init; } = null!;
            public PropertyInfo BaseUrl { get; init; } = null!;

            public static Binding Create()
            {
                var asm = typeof(IPage).Assembly;
                var version = asm.GetName().Version;

                Type T(string name) => asm.GetType(name)
                    ?? throw Missing($"type {name}");
                MethodInfo M(Type t, string name, params Type[] parameters) => t.GetMethod(name, Any, null, parameters, null)
                    ?? throw Missing($"method {t.Name}.{name}({string.Join(", ", parameters.Select(p => p.Name))})");
                PropertyInfo P(Type t, string name) => t.GetProperty(name, Any)
                    ?? throw Missing($"property {t.Name}.{name}");
                InvalidOperationException Missing(string what) => new(
                    $"Catchy.Playwright waits through Playwright's internal Expect API, and Microsoft.Playwright {version} has no {what}. " +
                    "This Playwright version is not supported by this Catchy.Playwright version yet.");

                var options = T("Microsoft.Playwright.Transport.Protocol.FrameExpectOptions");
                var text = T("Microsoft.Playwright.Transport.Protocol.ExpectedTextValue");
                var result = T("Microsoft.Playwright.Transport.Protocol.FrameExpectResult");
                var locator = T("Microsoft.Playwright.Core.Locator");
                var frame = T("Microsoft.Playwright.Core.Frame");

                var optionProps = new[] { "IsNot", "Timeout", "ExpectedText", "ExpectedNumber", "ExpectedValue", "ExpressionArg", "UseInnerText" }
                    .ToDictionary(n => n, n => P(options, n));
                var textProps = new[] { "String", "RegexSource", "RegexFlags", "MatchSubstring", "IgnoreCase", "NormalizeWhiteSpace" }
                    .ToDictionary(n => n, n => P(text, n));
                var matches = P(result, "Matches");
                var received = P(result, "Received");
                var log = P(result, "Log");
                var error = P(result, "ErrorMessage");

                return new Binding
                {
                    Locator = locator,
                    Frame = frame,
                    LocatorExpect = M(locator, "ExpectAsync", typeof(string), options, typeof(string)),
                    FrameExpect = M(frame, "ExpectAsync", typeof(string), typeof(string), options),
                    OptionsType = options,
                    TextType = text,
                    Serialize = M(T("Microsoft.Playwright.Core.ScriptsHelper"), "SerializedArgument", typeof(object)),
                    OptionProps = optionProps,
                    TextProps = textProps,
                    DefaultTimeout = T("Microsoft.Playwright.Core.AssertionsBase").GetField("_defaultTimeout", Any)
                        ?? throw Missing("field AssertionsBase._defaultTimeout"),
                    ConstructUrl = M(T("Microsoft.Playwright.Helpers.URLMatch"), "ConstructURLBasedOnBaseURL", typeof(string), typeof(string)),
                    BaseUrl = P(T("Microsoft.Playwright.Core.BrowserContext"), "BaseURL"),
                    ReadResult = (r, isNot) => new PwExpectResult(
                        (bool)matches.GetValue(r)!,
                        isNot,
                        received.GetValue(r),
                        (log.GetValue(r) as IEnumerable<string>)?.ToArray() ?? [],
                        error.GetValue(r) as string),
                };
            }

            public object Options(PwExpectOptions o)
            {
                var target = Activator.CreateInstance(OptionsType, nonPublic: true)!;
                OptionProps["IsNot"].SetValue(target, o.IsNot);
                OptionProps["Timeout"].SetValue(target, o.TimeoutMs);
                if (o.ExpectedText is { } texts)
                {
                    var array = Array.CreateInstance(TextType, texts.Count);
                    for (int i = 0; i < texts.Count; i++) array.SetValue(Text(texts[i]), i);
                    OptionProps["ExpectedText"].SetValue(target, array);
                }
                if (o.ExpectedNumber is { } number) OptionProps["ExpectedNumber"].SetValue(target, number);
                if (o.ExpectedValue is not null) OptionProps["ExpectedValue"].SetValue(target, Serialize.Invoke(null, [o.ExpectedValue]));
                if (o.ExpressionArg is not null) OptionProps["ExpressionArg"].SetValue(target, o.ExpressionArg);
                OptionProps["UseInnerText"].SetValue(target, o.UseInnerText);
                return target;
            }

            private object Text(PwExpectedText t)
            {
                var value = Activator.CreateInstance(TextType, nonPublic: true)!;
                if (t.Pattern is { } pattern)
                {
                    TextProps["RegexSource"].SetValue(value, pattern.ToString());
                    TextProps["RegexFlags"].SetValue(value, RegexFlags(pattern.Options));
                }
                else
                {
                    TextProps["String"].SetValue(value, t.Text);
                }
                TextProps["MatchSubstring"].SetValue(value, t.MatchSubstring);
                TextProps["NormalizeWhiteSpace"].SetValue(value, t.NormalizeWhiteSpace);
                TextProps["IgnoreCase"].SetValue(value, t.IgnoreCase);
                return value;
            }

            // The JavaScript flags for a .NET pattern, as Playwright's own conversion gives them.
            private static string RegexFlags(RegexOptions options)
                => (options.HasFlag(RegexOptions.IgnoreCase) ? "i" : "")
                 + (options.HasFlag(RegexOptions.Singleline) ? "s" : "")
                 + (options.HasFlag(RegexOptions.Multiline) ? "m" : "");

            public async Task<PwExpectResult> ResultAsync(Task task, bool isNot)
            {
                await task.ConfigureAwait(false);
                var value = task.GetType().GetProperty("Result")!.GetValue(task)!;
                return ReadResult(value, isNot);
            }
        }
    }
}
