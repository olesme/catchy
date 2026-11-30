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
    }
}
