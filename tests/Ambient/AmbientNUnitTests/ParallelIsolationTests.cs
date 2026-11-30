using Catchy;
using Catchy.NUnit;
using static Catchy.AmbientAlias;

namespace AmbientNUnitTests
{
    // 40 test cases run in parallel. Each records one soft failure of its own, yields across awaits, and then
    // checks that the ambient asserter is still the same one and holds only that failure.
    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class ParallelIsolationTests : AmbientNUnitBase
    {
        public static IEnumerable<int> Ids() => Enumerable.Range(1, 40);

        [TestCaseSource(nameof(Ids))]
        public async Task Ambient_asserter_stays_with_its_test_across_awaits(int id)
        {
            var mine = Check;
            await Check.Soft.That(id).Is(-id);

            for (var i = 0; i < 5; i++)
            {
                await Task.Delay(Random.Shared.Next(1, 15));
                await Task.Yield();
            }

            var now = Check;
            Assert.That(now, Is.SameAs(mine));
            Assert.That(now.Soft.ErrorCount, Is.EqualTo(1));
            Assert.That(now.Soft.Errors[0].Message, Does.Contain($"but was {id}"));

            now.Soft.Clear(); // the failure was deliberate; keep the after-test flush quiet
        }
    }
}
