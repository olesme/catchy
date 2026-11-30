using Catchy;
using static Catchy.AmbientAlias;
using static CatchyTestHelpers.Entries;

// Scenarios run in parallel; only the features tagged @serial don't (see reqnroll.json).
[assembly: Microsoft.VisualStudio.TestTools.UnitTesting.Parallelize(
    Workers = 0, Scope = Microsoft.VisualStudio.TestTools.UnitTesting.ExecutionScope.MethodLevel)]

namespace AmbientReqnrollTests.StepDefinitions
{
    [Binding]
    public class ParallelIsolationStepDefinitions(StatefulAsserter injected, ScenarioContext ctx)
    {
        private const string MineKey = "ParallelIsolation.Mine";

        [When("scenario {int} records its own soft failure through the ambient asserter")]
        public async Task RecordsOwnSoftFailure(int id)
        {
            ctx[MineKey] = Check;
            await Check.Soft.That(id).Is(-id);
        }

        [When("the scenario yields across awaits")]
        public async Task YieldsAcrossAwaits()
        {
            for (var i = 0; i < 5; i++)
            {
                await Task.Delay(Random.Shared.Next(1, 15));
                await Task.Yield();
            }
        }

        [Then("the ambient asserter holds only the soft failure of scenario {int}")]
        public async Task HoldsOnlyItsOwnFailure(int id)
        {
            var now = Check;
            if (!ReferenceEquals(ctx[MineKey], now))
                throw new InvalidOperationException($"scenario {id}: the ambient asserter changed between steps");
            if (!ReferenceEquals(injected, now))
                throw new InvalidOperationException($"scenario {id}: the ambient asserter is not the injected one");

            await Expect.That(now.Soft.ErrorCount).Is(1);
            await Expect.That(now.Soft.Errors[0].Message).Contains($"but was {id}");

            now.Soft.Clear(); // the failure was deliberate; no flush step is needed
        }
    }
}
