using Catchy;
using Catchy.Sdk;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Core;

// A wrapper around one chain's run (what an integration's entry adds), next to the settings' wrappers.
public class ChainWrapperTests
{
    [Fact]
    public async Task A_chain_wrapper_runs_around_the_checks_of_its_chain_only()
    {
        var events = new List<string>();
        var chain = Check.That(1);
        chain.GetPipeline().AddExecutionWrapper(async (pipeline, next) =>
        {
            events.Add("before " + ChainRenderer.Render(pipeline.Links, int.MaxValue).chain);
            await next();
            events.Add("after");
        });

        await chain.Is(1);
        await Check.That(2).Is(2); // another chain: no wrapper

        Assert.Equal(["before Check.That(1).Is(1)", "after"], events);
    }

    [Fact]
    public async Task The_settings_wrappers_run_around_the_chain_wrapper()
    {
        var events = new List<string>();
        var assert = Asserter.NewStateful(s => s.OnExecution =
        [
            async (_, next) => { events.Add("settings in"); await next(); events.Add("settings out"); },
        ]);
        var chain = assert.That(1);
        chain.GetPipeline().AddExecutionWrapper(async (_, next) => { events.Add("chain in"); await next(); events.Add("chain out"); });

        await chain.Is(1);

        Assert.Equal(["settings in", "chain in", "chain out", "settings out"], events);
    }

    [Fact]
    public async Task A_failing_check_inside_the_wrapper_still_fails_the_chain()
    {
        var unwound = false;
        var chain = Check.That(1);
        chain.GetPipeline().AddExecutionWrapper(async (_, next) =>
        {
            try { await next(); }
            finally { unwound = true; }
        });

        await Assert.ThrowsAsync<AssertionException>(async () => await chain.Is(2));
        Assert.True(unwound);
    }
}
