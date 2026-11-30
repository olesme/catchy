using Catchy;
using Catchy.Configuration;

namespace CatchyCoreTests.Core
{
    // Every created asserter takes a copy of its settings when it is created. The global Stateless.Assert uses
    // AssertionSettings.Global itself; a stateful asserter's Soft shares its parent's settings.
    // These tests never change AssertionSettings.Global, which other tests running in parallel rely on.
    public class SettingsSnapshotTests
    {
        private static ValueTask Noop(AssertionInfo _) => default;

        public static IEnumerable<object[]> Creations() =>
        [
            ["new StatefulAsserter(settings)", (Func<AssertionSettings, Asserter>)(s => new StatefulAsserter(s))],
            ["Asserter.NewStateful(settings)", (Func<AssertionSettings, Asserter>)(s => Asserter.NewStateful(s))],
            ["new SoftAsserter(settings)", (Func<AssertionSettings, Asserter>)(s => new SoftAsserter(s))],
            ["Asserter.NewSoft(settings)", (Func<AssertionSettings, Asserter>)(s => Asserter.NewSoft(s))],
        ];

        [Theory]
        [MemberData(nameof(Creations))]
        public void An_asserter_does_not_see_later_changes_to_the_settings_it_was_created_from(string _, Func<AssertionSettings, Asserter> create)
        {
            var settings = new AssertionSettings();
            var asserter = create(settings);

            settings.OnAssertion.Add(Noop);
            settings.MaxChainLinkLength = 99;

            Assert.Empty(asserter.Settings().OnAssertion);
            Assert.NotEqual(99, asserter.Settings().MaxChainLinkLength);
        }

        [Theory]
        [MemberData(nameof(Creations))]
        public void A_change_through_Settings_stays_with_that_asserter(string _, Func<AssertionSettings, Asserter> create)
        {
            var settings = new AssertionSettings();
            var first = create(settings);
            var second = create(settings);

            first.Settings().OnAssertion.Add(Noop);

            Assert.Single(first.Settings().OnAssertion);
            Assert.Empty(second.Settings().OnAssertion);
            Assert.Empty(settings.OnAssertion);
        }

        [Fact]
        public void Asserters_created_from_Global_get_their_own_copy()
        {
            var a = Asserter.NewStateful();
            var b = new SoftAsserter();

            Assert.NotSame(AssertionSettings.Global, a.Settings());
            Assert.NotSame(AssertionSettings.Global, b.Settings());
        }

        [Fact]
        public void The_global_stateless_asserter_uses_Global_itself()
        {
            Assert.Same(AssertionSettings.Global, Stateless.Assert.Settings());
        }

        [Fact]
        public void A_stateful_asserter_and_its_Soft_share_settings()
        {
            var a = Asserter.NewStateful();

            a.Settings().OnSoftFailure.Add(Noop);

            Assert.Same(a.Settings(), a.Soft.Settings());
            Assert.Single(a.Soft.Settings().OnSoftFailure);
        }
    }
}
