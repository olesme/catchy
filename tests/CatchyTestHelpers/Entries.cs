using Catchy;
using static Catchy.Stateless;

namespace CatchyTestHelpers
{
    /// <summary>
    /// The stateless asserter under its own name, for tests that use it next to the ambient one (<c>Check</c>):
    /// the custom entry point pattern from the usage guide. Use with <c>using static CatchyTestHelpers.Entries;</c>.
    /// </summary>
    public static class Entries
    {
        public static StatelessAsserter Expect => Assert;
    }
}
