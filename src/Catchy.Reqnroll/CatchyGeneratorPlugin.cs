using Ohirok.GenerationInterceptor.Core;
using Ohirok.PluginChains.Common;
using Reqnroll.Generator.Plugins;
using Reqnroll.Infrastructure;
using Reqnroll.UnitTestProvider;

[assembly: GeneratorPlugin(typeof(Catchy.ReqnrollPlugin.CatchyGeneratorPlugin))]

namespace Catchy.ReqnrollPlugin
{
    /// <summary>
    /// Generator side of the plugin: weaves <see cref="SoftFlush.RunIfNeededAsync"/> after the last step of every
    /// generated scenario, so soft-assertion failures fail the scenario inside the test body, as a real step.
    /// Loaded by Reqnroll's generator through the package's <c>build/Catchy.ReqnrollPlugin.props</c>.
    /// </summary>
    public sealed class CatchyGeneratorPlugin : IGeneratorPlugin
    {
        public void Initialize(
            GeneratorPluginEvents generatorPluginEvents,
            GeneratorPluginParameters generatorPluginParameters,
            UnitTestProviderConfiguration unitTestProviderConfiguration)
        {
            PluginConfigProvider.Initialize(generatorPluginEvents);

            generatorPluginEvents.CustomizeDependencies += (_, args) =>
                InterceptorRegistry.Register(args.ObjectContainer, new SoftFlushInterceptor());
        }
    }
}
