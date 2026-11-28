using System.Threading.Tasks;
using Reqnroll;

namespace Catchy.ReqnrollPlugin
{
    /// <summary>
    /// The end-of-scenario soft-assertion flush. Generated code calls <see cref="RunIfNeededAsync"/> after the last
    /// step; it does nothing (and shows nothing in the report) unless the scenario's asserter holds unflushed soft
    /// failures, in which case it runs <see cref="StepText"/> as a real step that throws the aggregate - so the
    /// failure lands inside the test body, where retry plugins and reports see an ordinary failed step.
    /// </summary>
    public static class SoftFlush
    {
        /// <summary>Text of the generated flush step (bound by <see cref="SoftFlushStep"/>).</summary>
        public const string StepText = "the soft assertion failures are reported";

        public static async Task RunIfNeededAsync(ITestRunner testRunner)
        {
            var sc = testRunner.ScenarioContext;

            // A scenario that already failed or was skipped keeps that outcome; its soft failures were already
            // written to the output as they happened.
            if (sc.ScenarioExecutionStatus != ScenarioExecutionStatus.OK) return;
            if (!sc.ScenarioContainer.IsRegistered<StatefulAsserter>()) return;

            var soft = sc.ScenarioContainer.Resolve<StatefulAsserter>().Soft.SoftState;
            if (!soft.HasFailures || soft.AlreadyFlushed) return;

            await testRunner.AndAsync(StepText, null, null);
        }
    }

    /// <summary>Binds the generated flush step. [StepDefinition] matches Given/When/Then alike.</summary>
    [Binding]
    public sealed class SoftFlushStep(StatefulAsserter asserter)
    {
        [StepDefinition(SoftFlush.StepText)]
        public Task Flush() => asserter.Soft.SoftState.FlushIfNeeded();
    }
}
