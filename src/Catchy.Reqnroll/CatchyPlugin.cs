using System.Threading.Tasks;
using Ohirok.PluginChains.Common.Reporting;
using Reqnroll;
using Reqnroll.Bindings;
using Reqnroll.Bindings.Reflection;
using Reqnroll.Plugins;
using Reqnroll.UnitTestProvider;

[assembly: global::Reqnroll.Plugins.RuntimePlugin(typeof(Catchy.ReqnrollPlugin.CatchyPlugin))]

namespace Catchy.ReqnrollPlugin
{
    /// <summary>
    /// Runtime side of the plugin: a <see cref="StatefulAsserter"/> per scenario (in the scenario container and as
    /// the ambient asserter), the binding for the generated flush step, and a teardown fallback for soft failures
    /// raised after the last step (in <c>AfterScenario</c> hooks).
    /// </summary>
    public sealed class CatchyPlugin : IRuntimePlugin
    {
        public void Initialize(RuntimePluginEvents events, RuntimePluginParameters parameters,
            UnitTestProviderConfiguration config)
        {
            // Lets Reqnroll find the generated flush step (SoftFlushStep) without the user listing this assembly.
            events.ConfigurationDefaults += (_, args) =>
            {
                var assemblyName = typeof(CatchyPlugin).Assembly.GetName().Name;
                if (!args.ReqnrollConfiguration.AdditionalStepAssemblies.Contains(assemblyName))
                    args.ReqnrollConfiguration.AdditionalStepAssemblies.Add(assemblyName);
            };

            events.CustomizeGlobalDependencies += (_, args) =>
            {
                var container = args.ObjectContainer;
                var registry = container.Resolve<IBindingRegistry>();
                var factory = container.Resolve<IBindingFactory>();
                registry.RegisterHookBinding(factory.CreateHookBinding(
                    new RuntimeBindingMethod(typeof(SoftFlushFallbackHook).GetMethod(nameof(SoftFlushFallbackHook.FlushRemaining))!),
                    HookType.AfterScenario, null, int.MaxValue));
                ReqnrollAsserterProvider.EnsureRegistered();
            };

            events.CustomizeScenarioDependencies += (_, args) =>
            {
                var output = args.ObjectContainer.Resolve<IReqnrollOutputHelper>();
                var statefulAsserter = Asserter.NewStateful(s => s.OnSoftFailure = [.. s.OnSoftFailure, (info =>
                {
                    output.WriteLine($"[SOFT FAIL]: {info.Exception?.Message ?? info.ToString()}");
#if !NETSTANDARD2_1_OR_GREATER && !NET5_0_OR_GREATER
                    return new ValueTask(Task.CompletedTask);
#else
                    return ValueTask.CompletedTask;
#endif
                })]);
                args.ObjectContainer.RegisterInstanceAs(statefulAsserter);
                ReqnrollAsserterProvider.SetStateful(statefulAsserter);
            };
        }
    }

    /// <summary>
    /// Registered by hand (no [Binding] scanning) as the last <c>AfterScenario</c> hook. The generated flush step
    /// normally drains soft failures inside the test body; this only catches the ones raised after it, in teardown
    /// hooks, of a scenario that has otherwise passed. A scenario that already failed keeps its own error.
    /// </summary>
    internal sealed class SoftFlushFallbackHook(StatefulAsserter asserter, ScenarioContext scenarioContext)
    {
        public async Task FlushRemaining()
        {
            var soft = asserter.Soft.SoftState;
            if (!soft.HasFailures || soft.AlreadyFlushed) return;
            if (scenarioContext.ScenarioExecutionStatus != ScenarioExecutionStatus.OK) return;

            // Throwing makes Reqnroll skip the remaining AfterScenario hooks; write other plugins' deferred
            // output (retry/expected-failure verdicts) first so it is not lost.
            DeferredOutput.Flush(scenarioContext);
            await soft.FlushIfNeeded();
        }
    }
}
