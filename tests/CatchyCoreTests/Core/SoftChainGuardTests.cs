using Catchy;
using Catchy.Sdk;

namespace CatchyCoreTests.Core
{
    public sealed record Parcel(string? Label, int Weight);

    public static class ParcelAssertions
    {
        public static ValueAssertions<Parcel> IsLabelled(this ValueAssertions<Parcel> a)
            => a.Guard("IsLabelled", p => p.Label is not null, p => $"Expected parcel ({p.Weight} kg) to have a label");

        public static ValueAssertions<Parcel> IsLight(this ValueAssertions<Parcel> a)
            => a.Assertion("IsLight", p => p.Weight < 10, p => $"Expected a light parcel, but it weighs {p.Weight} kg");
    }

    // In soft mode a failed guard (a precondition such as IsNotNull) ends its chain; independent checks are all reported.
    public class SoftChainGuardTests
    {
        private static (SoftAsserter assertSoft, List<AssertionInfo> seen) NewSoft()
        {
            var seen = new List<AssertionInfo>();
            return (Asserter.NewSoft(s => s.OnAssertion = [i => { seen.Add(i); return default; }]), seen);
        }

        [Fact]
        public async Task A_failed_IsNotNull_skips_the_rest_of_the_chain()
        {
            var (assertSoft, seen) = NewSoft();
            string? name = null;

            await assertSoft.That(name).IsNotNull().And().HasLength(3).And().StartsWith("A");

            Assert.Equal(1, assertSoft.ErrorCount);
            Assert.Contains("Expected a value, but was null", assertSoft.Errors[0].Message);
            Assert.Equal([AssertionStatus.Failed, AssertionStatus.Skipped, AssertionStatus.Skipped], seen.Select(i => i.Status));
        }

        [Fact]
        public async Task Independent_checks_are_all_reported()
        {
            var (assertSoft, _) = NewSoft();

            await assertSoft.That("Bob").StartsWith("A").And().EndsWith("z");

            Assert.Equal(2, assertSoft.ErrorCount);
        }

        [Fact]
        public async Task A_passing_guard_lets_the_chain_go_on()
        {
            var (assertSoft, _) = NewSoft();

            await assertSoft.That("Bob").IsNotNullOrEmpty().And().StartsWith("A").And().EndsWith("z");

            Assert.Equal(2, assertSoft.ErrorCount);
        }

        [Fact]
        public async Task A_typed_entry_with_a_value_of_another_type_skips_the_rest()
        {
            var (assertSoft, _) = NewSoft();
            object value = "text";

            await assertSoft.That<Parcel>(value).IsLight().And().IsLabelled();

            Assert.Equal(1, assertSoft.ErrorCount);
            Assert.Contains("Expected a value of type Parcel, but was string", assertSoft.Errors[0].Message);
        }

        [Fact]
        public async Task A_value_that_cannot_be_computed_skips_the_rest()
        {
            var (assertSoft, _) = NewSoft();
            var parcels = new List<Parcel>();

            await assertSoft.That<List<Parcel>>(parcels).For(p => p[3], "[3]").Is(new Parcel("x", 1)).And().IsNot(null);

            Assert.Equal(1, assertSoft.ErrorCount);
        }

        [Fact]
        public async Task A_custom_Guard_skips_the_rest()
        {
            var (assertSoft, seen) = NewSoft();
            var parcel = new Parcel(null, 25);

            await assertSoft.That<Parcel>(parcel).IsLabelled().And().IsLight();

            Assert.Equal(1, assertSoft.ErrorCount);
            Assert.Contains("Expected parcel (25 kg) to have a label", assertSoft.Errors[0].Message);
            Assert.Equal(AssertionStatus.Skipped, seen[^1].Status);
        }

        [Fact]
        public async Task A_custom_Assertion_is_not_a_guard()
        {
            var (assertSoft, _) = NewSoft();
            var parcel = new Parcel(null, 25);

            await assertSoft.That<Parcel>(parcel).IsLight().And().IsLabelled();

            Assert.Equal(2, assertSoft.ErrorCount);
        }

        [Fact]
        public async Task Each_chain_stops_on_its_own()
        {
            var (assertSoft, _) = NewSoft();
            string? missing = null;

            await assertSoft.That(missing).IsNotNull().And().HasLength(3);
            await assertSoft.That("Bob").StartsWith("A");

            Assert.Equal(2, assertSoft.ErrorCount);
        }
    }
}
