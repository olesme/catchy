using Catchy;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Assertions.Temporal;

// Typed surfaces for DateTime, DateTimeOffset, DateOnly, TimeOnly, TimeSpan, Guid and Uri.
public class BclTypeAssertionsTests
{
    private static readonly DateTime Utc = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTimeOffset Offset = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task DateTime_HasKind()
    {
        await Check.That(Utc).HasKind(DateTimeKind.Utc);
        var msg = await Catch.FailureOf(async () => await Check.That(Utc).HasKind(DateTimeKind.Local));
        Assert.Contains("Expected kind Local, but was Utc", msg);
    }

    // The [GenerateTypedOverloads] templates for DateTime? now give DateTimeOffset? overloads that take DateTimeOffset.
    [Fact]
    public async Task DateTimeOffset_IsBefore_and_IsCloseTo_take_DateTimeOffset()
    {
        await Check.That(Offset).IsBefore(Offset.AddDays(1));
        await Check.That(Offset).IsCloseTo(Offset.AddMilliseconds(500), TimeSpan.FromSeconds(1));
        await Catch.FailureOf(async () => await Check.That(Offset).IsBefore(Offset.AddDays(-1)));
    }

    [Fact]
    public async Task DateOnly_comparisons_and_components()
    {
        var day = new DateOnly(2026, 11, 30);
        await Check.That(day).IsBefore(day.AddDays(1)).And().IsAfter(day.AddDays(-1));
        await Check.That(day).HasYear(2026).And().HasMonth(11).And().HasDay(30);
        await Catch.FailureOf(async () => await Check.That(day).IsAfter(day.AddDays(1)));
    }

    [Fact]
    public async Task TimeOnly_comparisons_and_components()
    {
        var time = new TimeOnly(9, 30, 15);
        await Check.That(time).IsAfter(new TimeOnly(9, 0)).And().IsBefore(new TimeOnly(10, 0));
        await Check.That(time).HasHour(9).And().HasMinute(30).And().HasSecond(15);
        await Catch.FailureOf(async () => await Check.That(time).IsBefore(new TimeOnly(9, 0)));
    }

    [Fact]
    public async Task TimeSpan_longer_shorter_close()
    {
        var span = TimeSpan.FromSeconds(5);
        await Check.That(span).IsLongerThan(TimeSpan.FromSeconds(1)).And().IsShorterThan(TimeSpan.FromMinutes(1));
        await Check.That(span).IsCloseTo(TimeSpan.FromSeconds(5.005), TimeSpan.FromMilliseconds(10));
        await Catch.FailureOf(async () => await Check.That(span).IsLongerThan(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task Guid_empty_and_version()
    {
        await Check.That(Guid.Empty).IsEmpty();
        await Check.That(Guid.NewGuid()).IsNotEmpty().And().HasVersion(4);
        var msg = await Catch.FailureOf(async () => await Check.That(Guid.Empty).IsNotEmpty());
        Assert.Contains("Expected a non-empty Guid", msg);
    }

    [Fact]
    public async Task Guid_version_7_is_recognised()
    {
        // A version 7 (time-ordered) Guid: version nibble 7 at the start of the third group.
        var v7 = Guid.Parse("01890a5d-ac96-774b-bcce-b302099a8057");
        await Check.That(v7).HasVersion(7);
        var msg = await Catch.FailureOf(async () => await Check.That(v7).HasVersion(4));
        Assert.Contains("is version 7", msg);
    }

    [Fact]
    public async Task Uri_HasQuery()
    {
        var uri = new Uri("https://example.com/orders?id=7&sort=asc");
        await Check.That(uri).HasQuery("id=7&sort=asc");
        await Check.That(uri).HasQuery("?id=7&sort=asc");
        var msg = await Catch.FailureOf(async () => await Check.That(uri).HasQuery("id=8"));
        Assert.Contains("Expected query \"id=8\", but was \"id=7&sort=asc\"", msg);
    }
}
