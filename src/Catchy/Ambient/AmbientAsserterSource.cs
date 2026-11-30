namespace Catchy
{
    /// <summary>
    /// Ambient source for test-scoped stateful asserters.
    /// Provides single <see cref="StatefulAsserter"/> instance per test scope.
    /// Soft assertions accessed via <see cref="StatefulAsserter.Soft"/> property.
    /// </summary>
    public static class AmbientAsserterSource
    {
        /// <summary>
        /// Stateful ambient asserter source for current test scope.
        /// Manages the single asserter instance shared between hard and soft assertions.
        /// </summary>
        public static AmbientStatefulSource Stateful { get; } = new();

        /// <summary>
        /// Current ambient stateful asserter instance for the test scope.
        /// Shorthand for <see cref="Stateful"/>.Current.
        /// </summary>
        public static StatefulAsserter Current => Stateful.Current;

        /// <summary>
        /// Clears the current ambient asserter instance.
        /// Shorthand for <see cref="Stateful"/>.Clear().
        /// </summary>
        public static void Clear() => Stateful.Clear();

        /// <summary>
        /// Tries to get the current ambient asserter instance without creating one.
        /// Shorthand for <see cref="Stateful"/>.TryGetCurrent().
        /// </summary>
        public static StatefulAsserter? TryGetCurrent() => Stateful.TryGetCurrent();

        /// <summary>
        /// Keeps the ambient asserter in the scope of the registered provider (one per test runner integration, which
        /// registers itself), or, with no provider, in the current async flow.
        /// </summary>
        public sealed class AmbientStatefulSource
        {
            private readonly object _lock = new();
            private readonly AsyncLocal<StatefulAsserter?> _asyncFlowCurrent = new();
            private IAmbientAsserterProvider? _provider;

            public AmbientStatefulSource()
            {
                Factory = () => Asserter.NewStateful();
            }

            public Func<StatefulAsserter> Factory { get; set; }

            /// <summary>The registered provider; null when none is registered.</summary>
            public IAmbientAsserterProvider? Provider => _provider;

            internal StatefulAsserter Current
                => _provider is { } provider ? provider.GetOrCreateStateful() : _asyncFlowCurrent.Value ??= Factory();

            public StatefulAsserter? TryGetCurrent()
                => _provider is { } provider ? provider.TryGetStateful() : _asyncFlowCurrent.Value;

            /// <summary>
            /// Registers the provider of a test runner integration. Registering the same provider type again keeps the
            /// first one. A provider of another type means two integrations in one test process, each with its own
            /// idea of the test scope, so it is rejected instead of silently replacing the first.
            /// </summary>
            public void Register(IAmbientAsserterProvider provider)
            {
                lock (_lock)
                {
                    if (_provider is null)
                    {
                        _provider = provider;
                        return;
                    }
                    if (_provider.GetType() == provider.GetType()) return;
                    throw new InvalidOperationException(
                        $"Two Catchy ambient asserter providers in one test process: {_provider.GetType().FullName} " +
                        $"is registered and {provider.GetType().FullName} tried to register. Each keeps the ambient " +
                        "asserter in its own test scope, so the same test would see different asserters. Reference one " +
                        "Catchy runner integration per test project, or use injected or explicit asserters in the other.");
                }
            }

            public void Clear()
            {
                if (_provider is { } provider) provider.ClearStateful();
                else _asyncFlowCurrent.Value = null;
            }
        }
    }
}
