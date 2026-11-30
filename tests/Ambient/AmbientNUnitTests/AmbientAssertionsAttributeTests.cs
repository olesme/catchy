using Catchy;
using Catchy.NUnit;
using static Catchy.AmbientAlias;

namespace AmbientNUnitTests
{
    // The ambient asserter without a base class: [AmbientAssertions] on the fixture (or the assembly).
    [TestFixture]
    [AmbientAssertions]
    public class AmbientAssertionsAttributeTests
    {
        [Test]
        public async Task Hard_and_soft_assertions_work()
        {
            await Check.That(1).Is(1);
            await Check.Soft.That("a").Is("a");

            Assert.That(Check.Soft.HasFailures, Is.False);
        }

        [Test]
        public async Task A_cleared_soft_failure_does_not_fail_the_test()
        {
            await Check.Soft.That(1).Is(2);
            Check.Soft.Clear();
        }

        [Test]
        public void Each_test_starts_with_no_soft_failures()
        {
            Assert.That(Check.Soft.ErrorCount, Is.EqualTo(0));
        }
    }
}
