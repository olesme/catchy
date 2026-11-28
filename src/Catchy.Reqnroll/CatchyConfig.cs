using Ohirok.PluginChains.Common;

namespace Catchy.ReqnrollPlugin
{
    /// <summary>The optional <c>catchy</c> section of <c>reqnroll.json</c>.</summary>
    public sealed class CatchySection
    {
        /// <summary>Position of the generated flush among other generation interceptors (Ohirok SDK convention:
        /// a higher order is closer to the step, so a lower order puts the flush further out). Default 100.</summary>
        public int GenerationInterceptorOrder { get; set; } = 100;
    }

    internal static class CatchyConfig
    {
        // Not cached here: Reqnroll's generator can build several projects in one process, and PluginConfigProvider
        // reloads reqnroll.json for each of them (a static copy would hand the first project's settings to the others).
        private static CatchySection Section => PluginConfigProvider.GetSection<CatchySection>("catchy");

        public static int GenerationInterceptorOrder => Section.GenerationInterceptorOrder;
    }
}
