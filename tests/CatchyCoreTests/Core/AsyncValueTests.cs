using Catchy;
using Catchy.Sdk;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Core;

// A chain over a value that is only available asynchronously, the way an integration (or a user) starts one:
// new ValueAssertions<T>(pipeline, () => ReadAsync()).
public class AsyncValueTests
{
    private sealed class Page
    {
        public string Title { get; set; } = "Home page";
        public int TitleReads { get; private set; }

        public async Task<string?> ReadTitleAsync()
        {
            await Task.Delay(10);
            TitleReads++;
            return Title;
        }
    }

    private static ValueAssertions<string?> TitleOf(Page page)
        => new(Check.NewPipeline(asserterExpr: "Check", valueExpr: "page.Title"), page.ReadTitleAsync);

    [Fact]
    public async Task Every_string_check_reads_the_awaited_value()
    {
        var page = new Page();

        await TitleOf(page).StartsWith("Home").And().Contains("page").And().HasLength(9).And().Is("Home page");
    }

    [Fact]
    public async Task A_failure_shows_the_awaited_value()
    {
        var page = new Page();

        var message = await Catch.FailureOf(async () => await TitleOf(page).StartsWith("About"));

        Assert.Contains("Home page", message);
    }

    [Fact]
    public async Task The_value_is_awaited_once_per_chain()
    {
        var page = new Page();

        await TitleOf(page).StartsWith("Home").And().EndsWith("page").And().IsNotNull();

        Assert.Equal(1, page.TitleReads);
    }

    [Fact]
    public async Task Building_a_chain_does_not_read_the_value()
    {
        var page = new Page();

        _ = TitleOf(page).StartsWith("Home");

        await Task.Delay(30);
        Assert.Equal(0, page.TitleReads);
    }

    [Fact]
    public async Task A_projection_from_the_value_reads_it_too()
    {
        var page = new Page();
        Func<Task<Page?>> loadPage = async () => { await Task.Delay(10); return page; };

        await new ValueAssertions<Page>(Check.NewPipeline(asserterExpr: "Check", valueExpr: "page"), loadPage)
            .For(p => (string?)p.Title, "Title").StartsWith("Home");
    }

    [Fact]
    public async Task A_value_read_later_in_the_chain_is_read_after_the_earlier_checks()
    {
        var page = new Page { Title = "Loading" };
        var pipeline = Check.NewPipeline(asserterExpr: "Check", valueExpr: "page");

        // The first check changes the page (as a waiting check would wait for it); the title is read after it.
        var chain = new ValueAssertions<Page>(pipeline, page);
        _ = chain.Assertion("Loads", p => { p.Title = "Home page"; return true; }, _ => "");
        await new ValueAssertions<string?>(pipeline, page.ReadTitleAsync).Is("Home page");
    }

    [Fact]
    public async Task Custom_assertions_read_it_like_any_value()
    {
        var page = new Page();

        await TitleOf(page).Assertion("IsHome", t => t == "Home page", t => $"Expected the home page, but was {t}");
    }

    [Fact]
    public async Task A_provider_that_throws_is_a_failure_and_soft_mode_collects_it()
    {
        Func<Task<string?>> broken = () => throw new TimeoutException("page did not answer");

        var message = await Catch.FailureOf(async () =>
            await new ValueAssertions<string?>(Check.NewPipeline(asserterExpr: "Check", valueExpr: "title"), broken).StartsWith("x"));
        Assert.Contains("page did not answer", message);

        var verify = new SoftAsserter();
        await new ValueAssertions<string?>(verify.NewPipeline(asserterExpr: "verify", valueExpr: "title"), broken)
            .StartsWith("x").And().EndsWith("y");
        Assert.Equal(1, verify.ErrorCount);
    }

    [Fact]
    public async Task GetValueAsync_returns_the_value_awaited_once()
    {
        var page = new Page();
        var chain = TitleOf(page);

        Assert.Equal("Home page", await chain.GetValueAsync());
        Assert.Equal("Home page", await chain.GetValueAsync());
        Assert.Equal(1, page.TitleReads);
    }
}
