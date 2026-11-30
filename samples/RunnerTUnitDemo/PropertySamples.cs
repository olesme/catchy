using Catchy;

namespace RunnerTUnitDemo;

/// <summary>
/// The asserter as a property of the test class: TUnit creates a test class instance per test, so each test gets its
/// own asserter, and the soft failures are flushed in [After(Test)]. No integration package, no ambient context: what
/// happens is all here.
/// </summary>
public abstract class AssertingTest
{
    protected StatefulAsserter Assert { get; } = Asserter.NewStateful();

    [After(Test)]
    public async Task FlushSoftAssertions() => await Assert.Soft.SoftState.FlushIfNeeded();
}

public sealed class PropertySamples : AssertingTest
{
    [Test]
    public async Task Hard_and_soft_assertions_through_the_property()
    {
        var payment = new { Amount = 120.00m, Currency = "EUR", Status = "Authorized" };

        await Assert.That(payment.Status).Is("Authorized");    // hard: stops the test on failure
        await Assert.Soft.That(payment.Amount).IsGreaterThan(0); // soft: collected, flushed after the test
        await Assert.Soft.That(payment.Currency).HasLength(3);
    }
}
