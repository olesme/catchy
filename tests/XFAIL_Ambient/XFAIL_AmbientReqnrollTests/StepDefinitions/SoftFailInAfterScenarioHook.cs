using Catchy;

namespace XFAIL_AmbientReqnrollTests.StepDefinitions
{
    /// <summary>
    /// Raises a soft failure after the generated flush step has already run, so only the plugin's teardown
    /// fallback can report it: the scenario must still fail.
    /// </summary>
    [Binding]
    public class SoftFailInAfterScenarioHook(StatefulAsserter assert)
    {
        [AfterScenario("softFailInAfterScenario")]
        public async Task RaiseSoftFailure()
        {
            await assert.Soft.That(true).IsFalse();
        }
    }
}
