using System.Threading.Tasks;
using Xunit;

namespace Catchy.XUnit
{
    public class AmbientFixture : IAsyncLifetime
    {
        public ValueTask InitializeAsync()
        {
            XUnitAmbientProvider.Register();
            return ValueTask.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
