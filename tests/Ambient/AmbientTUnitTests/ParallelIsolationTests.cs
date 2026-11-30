using Catchy;
using static Catchy.AmbientAlias;

namespace AmbientTUnitTests
{
    // Parallel tests continue on whichever thread is free after an await, so the ambient asserter must follow the
    // test, not the thread. Each case records one soft failure of its own, yields across awaits, and then checks
    // that the ambient asserter is still the same one and holds only that failure.
    public class ParallelIsolationTests
    {
        public static IEnumerable<int> Ids() => Enumerable.Range(1, 40);

        [Test]
        [MethodDataSource(nameof(Ids))]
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
            await Assert.That(ReferenceEquals(mine, now)).IsTrue();
            await Assert.That(now.Soft.ErrorCount).IsEqualTo(1);
            await Assert.That(now.Soft.Errors[0].Message).Contains($"That({nameof(id)}).Is(-{nameof(id)})");
            await Assert.That(now.Soft.Errors[0].Message).Contains($"but was {id}");

            now.Soft.Clear(); // the failure was deliberate; keep the after-test flush quiet
        }
    }
}
