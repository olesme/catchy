using System.Threading.Tasks;
using Xunit;

namespace Catchy.XUnit
{
    /// <summary>
    /// Base class for xUnit v3 test classes: each test gets its own ambient asserter, and its soft failures are flushed
    /// after the test, failing it. The asserter lives in the test's async flow (Catchy's default ambient scope).
    /// </summary>
    public abstract class AmbientTestBase : IAsyncLifetime
    {
        public virtual ValueTask InitializeAsync()
        {
            _ = Ambient.Assert.Soft; // created here, in the flow the test method runs in
            return ValueTask.CompletedTask;
        }

        public virtual async ValueTask DisposeAsync()
        {
            var softAsserter = Ambient.Assert.Soft;
            AmbientAsserterSource.Clear();
            await softAsserter.SoftState.FlushIfNeeded();
        }
    }
}
