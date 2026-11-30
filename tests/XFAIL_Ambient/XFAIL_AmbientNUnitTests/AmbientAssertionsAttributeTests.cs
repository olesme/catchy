using Catchy;
using Catchy.NUnit;
using static Catchy.AmbientAlias;

namespace AmbientNUnitTests
{
    // [AmbientAssertions] without a base class: the soft failure must fail the test when it is flushed after it.
    [TestFixture]
    [AmbientAssertions]
    public class AmbientAssertionsAttributeTests
    {
        [Test]
        public async Task XFAIL_Soft_failure_fails_the_test_after_it_runs()
        {
            await Check.Soft.That(1).Is(2);
            Assert.That(Check.Soft.ErrorCount, Is.EqualTo(1)); // the test body itself passes
        }
    }
}
