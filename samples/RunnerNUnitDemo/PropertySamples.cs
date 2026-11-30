using Catchy;
using NUnit.Framework;

namespace RunnerNUnitDemo;

/// <summary>
/// The asserter as a property of the test fixture. NUnit reuses one fixture instance for all its tests, so the
/// asserter is created in [SetUp] (one per test) and its soft failures are flushed in [TearDown]. No integration
/// package, no ambient context: what happens is all here.
/// </summary>
public abstract class AssertingTest
{
    protected StatefulAsserter Assert { get; private set; } = null!;

    [SetUp]
    public void CreateAsserter() => Assert = Asserter.NewStateful();

    [TearDown]
    public async Task FlushSoftAssertions() => await Assert.Soft.SoftState.FlushIfNeeded();
}

[TestFixture]
public sealed class PropertySamples : AssertingTest
{
    [Test]
    public async Task Hard_and_soft_assertions_through_the_property()
    {
        var request = new { Method = "POST", Url = "https://api.example.com/users", Body = "{\"name\":\"Ann\"}" };

        await Assert.That(request.Method).Is("POST");             // hard: stops the test on failure
        await Assert.Soft.That(request.Url).StartsWith("https"); // soft: collected, flushed after the test
        await Assert.Soft.That(request.Body).Contains("name");
    }
}
