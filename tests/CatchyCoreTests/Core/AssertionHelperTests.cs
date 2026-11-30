using Catchy;
using Catchy.Sdk;
using CatchyTestHelpers;

namespace CatchyCoreTests.Core
{
    public sealed record ShipOrder(int Id, string Status);

    public static class ShipOrderAssertions
    {
        // The recipe from the extensibility guide.
        public static ValueAssertions<ShipOrder> IsShippable(this ValueAssertions<ShipOrder> a)
            => a.Assertion("IsShippable", o => o.Status == "Confirmed",
                           o => $"Expected order {o.Id} to be shippable, but it is {o.Status}");

        public static ValueAssertions<ShipOrder> HasStatus(this ValueAssertions<ShipOrder> a, string status,
            [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(status))] string? statusExpr = null)
            => a.Assertion("HasStatus", o => o.Status == status,
                           o => $"Expected status {status}, but was {o.Status}", statusExpr);
    }

    // a.Assertion(...): a custom assertion in one call, with every capability of a built-in one.
    public class AssertionHelperTests
    {
        private static readonly ShipOrder Draft = new(7, "Draft");
        private static readonly ShipOrder Confirmed = new(8, "Confirmed");

        [Fact]
        public async Task Failure_shows_the_chain_and_the_message_built_from_the_value()
        {
            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Stateless.Assert.That<ShipOrder>(Draft).IsShippable());

            Assert.Contains(".IsShippable()", message);
            Assert.Contains("Expected order 7 to be shippable, but it is Draft", message);
        }

        [Fact]
        public async Task Arguments_appear_in_the_chain()
        {
            var expected = "Paid";
            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Stateless.Assert.That<ShipOrder>(Draft).HasStatus(expected));

            Assert.Contains(".HasStatus(expected)", message);
            Assert.Contains("Expected status Paid, but was Draft", message);
        }

        [Fact]
        public async Task Passes_when_the_check_holds()
            => await Stateless.Assert.That<ShipOrder>(Confirmed).IsShippable().And().HasStatus("Confirmed");

        [Fact]
        public async Task Soft_mode_and_hooks_apply()
        {
            var seen = new List<AssertionInfo>();
            var verify = Asserter.NewSoft(s => s.OnSoftFailure = [i => { seen.Add(i); return default; }]);

            await verify.That<ShipOrder>(Draft).IsShippable().Because("we ship today");

            Assert.Equal(1, verify.ErrorCount);
            Assert.Single(seen);
            Assert.Equal(Draft, seen[0].Actual);
            Assert.Equal("we ship today", seen[0].UserMessage);
        }

        [Fact]
        public async Task When_false_skips_it()
            => await Stateless.Assert.That<ShipOrder>(Draft).IsShippable().When(false);

        [Fact]
        public async Task Quantified_entries_check_every_item()
        {
            var message = await TestHelpers.ShouldFailWithMessageAsync(async () =>
                await Stateless.Assert.ThatEachOf(new[] { Confirmed, Draft }).IsShippable());

            Assert.Contains("Expected order 7 to be shippable", message);
        }

        [Fact]
        public async Task A_provider_backed_value_is_awaited()
        {
            var pipeline = Stateless.Assert.NewPipeline();
            var assertions = new ValueAssertions<ShipOrder>(pipeline, () => Task.FromResult<ShipOrder?>(Draft));

            var message = await TestHelpers.ShouldFailWithMessageAsync(async () => await assertions.IsShippable());

            Assert.Contains("Expected order 7 to be shippable, but it is Draft", message);
        }
    }
}
