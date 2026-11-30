using Catchy;

namespace CatchyCoreTests.Core
{
    // Runner integrations register their ambient provider explicitly; there is no discovery by scanning assemblies.
    // Each test uses its own source, so the process-wide AmbientAsserterSource.Stateful is not touched.
    public class AmbientProviderRegistrationTests
    {
        private sealed class ProviderA : IAmbientAsserterProvider
        {
            public readonly StatefulAsserter Asserter = Catchy.Asserter.NewStateful();
            public StatefulAsserter GetOrCreateStateful() => Asserter;
            public StatefulAsserter? TryGetStateful() => Asserter;
            public void ClearStateful() { }
        }

        private sealed class ProviderB : IAmbientAsserterProvider
        {
            public StatefulAsserter GetOrCreateStateful() => Asserter.NewStateful();
            public StatefulAsserter? TryGetStateful() => null;
            public void ClearStateful() { }
        }

        [Fact]
        public void Without_a_provider_the_asserter_is_scoped_to_the_async_flow()
        {
            var source = new AmbientAsserterSource.AmbientStatefulSource();

            Assert.Null(source.Provider);
            Assert.Null(source.TryGetCurrent());
            source.Clear();
            Assert.Null(source.TryGetCurrent());
        }

        [Fact]
        public void A_registered_provider_supplies_the_asserter()
        {
            var source = new AmbientAsserterSource.AmbientStatefulSource();
            var provider = new ProviderA();

            source.Register(provider);

            Assert.Same(provider, source.Provider);
            Assert.Same(provider.Asserter, source.TryGetCurrent());
        }

        [Fact]
        public void Registering_the_same_provider_type_again_keeps_the_first()
        {
            var source = new AmbientAsserterSource.AmbientStatefulSource();
            var first = new ProviderA();

            source.Register(first);
            source.Register(new ProviderA());

            Assert.Same(first, source.Provider);
        }

        [Fact]
        public void A_provider_of_another_type_is_rejected_with_both_names()
        {
            var source = new AmbientAsserterSource.AmbientStatefulSource();
            source.Register(new ProviderA());

            var ex = Assert.Throws<InvalidOperationException>(() => source.Register(new ProviderB()));

            Assert.Contains(nameof(ProviderA), ex.Message);
            Assert.Contains(nameof(ProviderB), ex.Message);
            Assert.IsType<ProviderA>(source.Provider);
        }
    }
}
