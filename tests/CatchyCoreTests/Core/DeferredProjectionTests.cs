using Catchy;
using Catchy.Sdk;
using CatchyTestHelpers;

namespace CatchyCoreTests.Core
{
    public sealed class Basket
    {
        public List<string> Items { get; init; } = [];
        public string? Owner { get; init; }
    }

    public static class BasketAssertions
    {
        public static ValueAssertions<Basket> HasOwner(this ValueAssertions<Basket> a)
            => a.DelegateTo(b => b.Owner, delegated: owner => owner.IsNotNull(), outerMethod: "HasOwner");
    }

    // For, DelegateTo and ThatHas compute the projected value when the checks run, not while the chain is built.
    public class DeferredProjectionTests
    {
        private static readonly Basket Empty = new();

        [Fact]
        public async Task A_failing_projection_is_a_soft_failure_not_an_exception_at_the_call_site()
        {
            var verify = new SoftAsserter();

            await verify.That<Basket>(Empty).For(b => b.Items[5], "Items[5]").Is("milk");

            Assert.Equal(1, verify.ErrorCount);
            Assert.Contains("ArgumentOutOfRangeException", verify.Errors[0].Message);
        }

        [Fact]
        public async Task A_failing_projection_in_hard_mode_fails_the_assertion()
        {
            var ex = await Assert.ThrowsAsync<AssertionException>(async () =>
                await Stateless.Assert.That<Basket>(Empty).For(b => b.Items[5], "Items[5]").Is("milk"));

            Assert.Contains("ArgumentOutOfRangeException", ex.Message);
        }

        [Fact]
        public async Task DelegateTo_on_a_null_parent_fails_the_delegated_check()
        {
            Basket? none = null;

            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Stateless.Assert.That<Basket>(none).HasOwner());

            Assert.Contains("HasOwner()", message);
            Assert.DoesNotContain("NullReferenceException", message);
        }

        [Fact]
        public async Task For_on_a_null_parent_gives_default()
        {
            Basket? none = null;
            await Stateless.Assert.That<Basket>(none).For(b => b.Owner, "Owner").Is(null);
        }

        [Fact]
        public async Task ThatHas_on_a_null_parent_gives_null()
        {
            Basket? none = null;
            await Stateless.Assert.That<Basket>(none).ThatHas(b => b.Owner).IsNull();
        }

        [Fact]
        public async Task A_skipped_chain_never_computes_the_projection()
        {
            var calls = 0;

            await Stateless.Assert.That<Basket>(Empty).ThatHas(b => { calls++; return b.Owner; }).Is("Ann").When(false);
            await Stateless.Assert.That<Basket>(Empty).For(b => { calls++; return b.Owner; }, "Owner").Is("Ann").When(false);

            Assert.Equal(0, calls);
        }

        [Fact]
        public async Task The_projection_is_computed_once_for_all_checks_on_it()
        {
            var calls = 0;
            var basket = new Basket { Owner = "Ann" };

            await Stateless.Assert.That<Basket>(basket)
                .ThatHas(b => { calls++; return b.Owner; }).IsNotNull().And().Is("Ann");

            Assert.Equal(1, calls);
        }

        [Fact]
        public void Sdk_reflection_ops_read_a_projected_value()
        {
            var basket = new Basket { Owner = "Ann" };
            var projected = Stateless.Assert.That<Basket>(basket).ThatHas(b => b);

            var op = ReflectionOps.ExprOp(projected, "Owner", (Basket b) => b.Owner, owner => owner == "Ann", _ => "no owner");

            Assert.True(op.PassesSync!());
        }

        [Fact]
        public void Building_the_chain_does_not_compute_the_projection()
        {
            var calls = 0;

            _ = Stateless.Assert.That<Basket>(Empty).ThatHas(b => { calls++; return b.Owner; }).Is("Ann");

            Assert.Equal(0, calls);
        }
    }
}
