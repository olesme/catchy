using Catchy;
using Catchy.XUnit;
using static Catchy.AmbientAlias;

namespace AmbientXUnit2Tests
{
    // xUnit runs the tests of one class one after another and different classes in parallel, so the same
    // theory is inherited by eight classes. Each case records one soft failure of its own, yields across
    // awaits, and then checks that the ambient asserter is still the same one and holds only that failure.
    public abstract class ParallelIsolationTests : AmbientTestBase
    {
        public static TheoryData<int> Ids() => new(Enumerable.Range(1, 5));

        protected abstract int Offset { get; }

        [Theory]
        [MemberData(nameof(Ids))]
        public async Task Ambient_asserter_stays_with_its_test_across_awaits(int n)
        {
            var id = Offset + n;
            var mine = Check;
            await Check.Soft.That(id).Is(-id);

            for (var i = 0; i < 5; i++)
            {
                await Task.Delay(Random.Shared.Next(1, 15));
                await Task.Yield();
            }

            var now = Check;
            Assert.Same(mine, now);
            Assert.Equal(1, now.Soft.ErrorCount);
            Assert.Contains($"but was {id}", now.Soft.Errors[0].Message);

            now.Soft.Clear(); // the failure was deliberate; keep the after-test flush quiet
        }
    }

    public class ParallelIsolation1 : ParallelIsolationTests { protected override int Offset => 100; }
    public class ParallelIsolation2 : ParallelIsolationTests { protected override int Offset => 200; }
    public class ParallelIsolation3 : ParallelIsolationTests { protected override int Offset => 300; }
    public class ParallelIsolation4 : ParallelIsolationTests { protected override int Offset => 400; }
    public class ParallelIsolation5 : ParallelIsolationTests { protected override int Offset => 500; }
    public class ParallelIsolation6 : ParallelIsolationTests { protected override int Offset => 600; }
    public class ParallelIsolation7 : ParallelIsolationTests { protected override int Offset => 700; }
    public class ParallelIsolation8 : ParallelIsolationTests { protected override int Offset => 800; }
}
