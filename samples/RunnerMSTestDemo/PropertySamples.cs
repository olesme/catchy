using Catchy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RunnerMSTestDemo;

/// <summary>
/// The asserter as a property of the test class: MSTest creates a test class instance per test, so each test gets its
/// own asserter, and the soft failures are flushed in [TestCleanup]. No integration package, no ambient context: what
/// happens is all here.
/// </summary>
public abstract class AssertingTest
{
    protected StatefulAsserter Assert { get; } = Asserter.NewStateful();

    [TestCleanup]
    public async Task FlushSoftAssertions() => await Assert.Soft.SoftState.FlushIfNeeded();
}

[TestClass]
public sealed class PropertySamples : AssertingTest
{
    [TestMethod]
    public async Task Hard_and_soft_assertions_through_the_property()
    {
        var settings = new { Timeout = 30, Retries = 3, Endpoint = "https://api.example.com" };

        await Assert.That(settings.Endpoint).StartsWith("https"); // hard: stops the test on failure
        await Assert.Soft.That(settings.Timeout).IsGreaterThan(0); // soft: collected, flushed after the test
        await Assert.Soft.That(settings.Retries).IsLessThan(10);
    }
}
