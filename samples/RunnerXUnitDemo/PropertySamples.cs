using Catchy;
using Xunit;

namespace RunnerXUnitDemo;

/// <summary>
/// The asserter as a property of the test class: xUnit creates a test class instance per test, so each test gets its
/// own asserter, and the soft failures are flushed when the instance is disposed. No integration package, no ambient
/// context: what happens is all here.
/// </summary>
public abstract class AssertingTest : IAsyncLifetime
{
    protected StatefulAsserter Assert { get; } = Asserter.NewStateful();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await Assert.Soft.SoftState.FlushIfNeeded();
}

public sealed class PropertySamples : AssertingTest
{
    [Fact]
    public async Task Hard_and_soft_assertions_through_the_property()
    {
        var order = new Order { Items = ["Book", "Pen"], Total = 25.50m, Status = "Pending" };

        await Assert.That(order.Items).HasCount(2);           // hard: stops the test on failure
        await Assert.Soft.That(order.Total).IsGreaterThan(0); // soft: collected, flushed after the test
        await Assert.Soft.That(order.Status).Is("Pending");
    }
}
