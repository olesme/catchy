using System.Threading;

namespace Catchy.ReqnrollPlugin
{
    public sealed class ReqnrollAmbientProvider : IAmbientAsserterProvider
    {
        private readonly AsyncLocal<StatefulAsserter?> _stateful = new();

        private static ReqnrollAmbientProvider? _instance;

        public static void EnsureRegistered()
        {
            if (_instance != null) return;
            _instance = new ReqnrollAmbientProvider();
            AmbientAsserterSource.Stateful.Register(_instance);
        }

        public static void SetStateful(StatefulAsserter? stateful) => _instance?._stateful.Value = stateful;

        public StatefulAsserter GetOrCreateStateful() => _stateful.Value ??= AmbientAsserterSource.Stateful.Factory();
        public StatefulAsserter? TryGetStateful() => _stateful.Value;
        public void ClearStateful() => _stateful.Value = null;
    }
}
