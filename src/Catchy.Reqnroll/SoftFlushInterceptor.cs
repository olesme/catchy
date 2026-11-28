using Ohirok.GenerationInterceptor.Contexts;
using Ohirok.GenerationInterceptor.Core;

namespace Catchy.ReqnrollPlugin
{
    /// <summary>Adds the end-of-scenario soft-assertion flush to every generated scenario method.</summary>
    internal sealed class SoftFlushInterceptor : GenerationInterceptor
    {
        public override int Order => CatchyConfig.GenerationInterceptorOrder;

        public override void AfterAllScenarioSteps(in AllScenarioStepsContext ctx)
            => ctx.Add("await global::Catchy.ReqnrollPlugin.SoftFlush.RunIfNeededAsync(testRunner);");
    }
}
