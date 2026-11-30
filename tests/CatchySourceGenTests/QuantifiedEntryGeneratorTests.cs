using System.Diagnostics;
using System.Runtime.CompilerServices;
using Catchy;
using Catchy.Sdk;
using static Catchy.StatelessAlias;

namespace CatchySourceGenTests
{
    public sealed class Widget(string name)
    {
        public string Name { get; } = name;
    }

    // A user's own entry and assertion, written like the built-in ones: the entry starts a Widget? chain.
    public static class WidgetAssertions
    {
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<Widget?> That(this Asserter a, Widget? value,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(value))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "That", valueExpr: vExpr, file: file, line: line, member: member), value);

        public static ValueAssertions<Widget?> IsNamed(this ValueAssertions<Widget?> a, string name)
            => a.Assertion("IsNamed", w => w?.Name == name, w => $"Expected {name}, but was {w?.Name}", name);

        // An entry for an item type Catchy already covers (string?). Catchy ships the quantified overloads over string?
        // items, so none are generated here; a second set would make every ThatEachOf(strings) call ambiguous.
        [DebuggerHidden, StackTraceHidden, AssertionMethod]
        public static ValueAssertions<string?> ThatJson(this Asserter a, string? json,
            [CallerArgumentExpression(nameof(a))] string? aExpr = null,
            [CallerArgumentExpression(nameof(json))] string? vExpr = null,
            [CallerFilePath] string? file = null,
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string? member = null)
            => new(a.NewPipeline(asserterExpr: aExpr, methodName: "ThatJson", valueExpr: vExpr, file: file, line: line, member: member), json);
    }

    public class QuantifiedEntryGeneratorTests
    {
        private static readonly Widget[] Widgets = [new("Ann"), new("Ann")];

        // The generator sees the user's That(Widget?) entry and emits ThatEachOf/ThatAnyOf/ThatNoneOf over Widget items
        // that start a Widget? chain, so IsNamed applies without a nullability warning (the project treats CS8620 as an
        // error, see the csproj).
        [Test]
        public async Task A_user_entry_gets_typed_quantified_entries()
        {
            await Check.ThatEachOf(Widgets).IsNamed("Ann");
            await Check.ThatNoneOf(Widgets[0], Widgets[1]).IsNamed("Bob");

            var generated = typeof(WidgetAssertionsQuantifiedEntries).GetMethods()
                .Where(m => m.Name == "ThatEachOf")
                .Select(m => m.ReturnType)
                .Distinct()
                .ToList();
            await Check.That(generated.Single()).Is(typeof(QuantifiedAssertions<Widget>));
        }

        [Test]
        public async Task An_entry_for_a_type_Catchy_covers_adds_no_second_overload()
        {
            await QuantifiedEntryConsumers.Consumer.UseBothNamespaces();

            var generatedForStrings = typeof(WidgetAssertionsQuantifiedEntries).GetMethods()
                .Where(m => m.GetParameters().Skip(1).FirstOrDefault()?.ParameterType == typeof(IEnumerable<string>));
            await Check.That(generatedForStrings.Count()).Is(0);
        }
    }
}

// Calls from outside the namespace of the user's entries, importing both it and Catchy: a second set of overloads over
// string? items would be found at the same level as Catchy's and these calls would not compile (CS0121). Inside the
// user's namespace it would only shadow Catchy's, which is why the calls are here.
namespace QuantifiedEntryConsumers
{
    using Catchy;
    using CatchySourceGenTests;
    using static Catchy.StatelessAlias;

    internal static class Consumer
    {
        internal static async Task UseBothNamespaces()
        {
            string[] names = ["Ann", "Amy"];
            await Check.ThatEachOf(names).StartsWith("A");
            await Check.ThatAnyOf(names).StartsWith("Am");
            await Check.ThatNoneOf("Ann", "Amy").StartsWith("B");
            await Check.ThatEachOf([new Widget("Ann")]).IsNamed("Ann");
        }
    }
}
