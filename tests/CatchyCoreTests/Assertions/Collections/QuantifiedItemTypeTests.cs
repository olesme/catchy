using Catchy;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Assertions.Collections;

// Quantified entries over item types whose single-value entry asserts another value type:
// string -> string?, DateTime -> DateTime?, bool -> bool?, char -> char?. The typed overloads are generated from the
// That(...) entries; these check that they behave like the generic entry (chain, source, hooks, soft mode).
public class QuantifiedItemTypeTests
{
    private static readonly string[] Names = ["Ann", "Bob"];

    private static async Task<AssertionInfo> CaptureAsync(Func<StatefulAsserter, Task> assertion)
    {
        AssertionInfo? captured = null;
        var assert = Asserter.NewStateful(s => s.OnAssertion = [info => { captured = info; return default; }]);
        try { await assertion(assert); } catch (AssertionException) { }
        return captured!;
    }

    [Fact]
    public async Task Strings_use_the_string_assertions()
    {
        await Check.ThatEachOf(Names).IsNotNullOrEmpty().And().HasLength(3);
        var message = await Catch.FailureOf(async () => await Check.ThatEachOf(Names).StartsWith("A"));
        Assert.Contains("Check.ThatEachOf(Names).StartsWith(\"A\")", message);
    }

    [Fact]
    public async Task Hooks_get_the_chain_and_source_of_a_collection_entry()
    {
        var info = await CaptureAsync(async assert => await assert.ThatEachOf(Names).StartsWith("A"));

        Assert.Equal("assert.ThatEachOf(Names).StartsWith(\"A\")", info.Chain);
        Assert.EndsWith(nameof(QuantifiedItemTypeTests) + ".cs", info.Source.File);
        Assert.Equal(nameof(Hooks_get_the_chain_and_source_of_a_collection_entry), info.Source.Member);
    }

    [Fact]
    public async Task Hooks_get_the_chain_and_source_of_an_arity_entry()
    {
        var info = await CaptureAsync(async assert => await assert.ThatEachOf("Ann", "Bob").StartsWith("A"));

        Assert.Equal("assert.ThatEachOf(\"Ann\", \"Bob\").StartsWith(\"A\")", info.Chain);
        Assert.EndsWith(nameof(QuantifiedItemTypeTests) + ".cs", info.Source.File);
        Assert.True(info.Source.Line > 0);
    }

    // The generic arity overloads (any item type) carry the receiver expression and the call site too.
    [Fact]
    public async Task Hooks_get_the_chain_and_source_of_a_generic_arity_entry()
    {
        var info = await CaptureAsync(async assert => await assert.ThatEachOf(1, -2).IsPositive());

        Assert.Equal("assert.ThatEachOf(1, -2).IsPositive()", info.Chain);
        Assert.EndsWith(nameof(QuantifiedItemTypeTests) + ".cs", info.Source.File);
        Assert.True(info.Source.Line > 0);
    }

    [Fact]
    public async Task Soft_mode_collects_a_failing_item_instead_of_throwing()
    {
        var verify = new SoftAsserter();

        await verify.ThatEachOf(Names).StartsWith("A");
        await verify.ThatEachOf("Ann", "Bob").EndsWith("n");

        Assert.Equal(2, verify.ErrorCount);
    }

    [Fact]
    public async Task DateTimes_use_the_DateTime_assertions()
    {
        DateTime[] dates = [new(2026, 1, 1), new(2026, 6, 1)];

        await Check.ThatEachOf(dates).IsBefore(new DateTime(2027, 1, 1));
        await Check.ThatEachOf(dates[0], dates[1]).IsAfter(new DateTime(2025, 1, 1));
        await Catch.FailureOf(async () => await Check.ThatEachOf(dates).IsBefore(new DateTime(2026, 3, 1)));
    }

    [Fact]
    public async Task DateTimeOffsets_use_the_DateTimeOffset_assertions()
    {
        DateTimeOffset[] moments = [new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)];

        await Check.ThatEachOf(moments).IsBefore(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Bools_use_the_bool_assertions()
    {
        await Check.ThatAnyOf(true, false).IsTrue();
        await Catch.FailureOf(async () => await Check.ThatEachOf(true, false).IsTrue());
    }

    [Fact]
    public async Task Characters_of_a_string_use_the_char_assertions()
    {
        await Check.ThatEachOf("abc").IsLetter();
        await Catch.FailureOf(async () => await Check.ThatEachOf("ab1").IsLetter());
    }
}
