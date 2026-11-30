using Catchy;
using Catchy.MSTest;
using static Catchy.AmbientAlias;

// Parallelism is assembly-wide in MSTest. Only the classes below run in parallel; the other test classes in
// this project are marked [DoNotParallelize].
[assembly: Parallelize(Workers = 0, Scope = ExecutionScope.MethodLevel)]

namespace AmbientMSTestTests
{
    // The same data-driven test is inherited by eight classes so the cases run in parallel. Each case records one
    // soft failure of its own, yields across awaits, and then checks that the ambient asserter is still the same
    // one and holds only that failure.
    public abstract class ParallelIsolationTests : AmbientMSTestBase
    {
        protected abstract int Offset { get; }

        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [DataRow(5)]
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
            Assert.AreSame(mine, now);
            Assert.AreEqual(1, now.Soft.ErrorCount);
            StringAssert.Contains(now.Soft.Errors[0].Message, $"but was {id}");

            now.Soft.Clear(); // the failure was deliberate; keep the after-test cleanup quiet
        }
    }

    [TestClass] public class ParallelIsolation1 : ParallelIsolationTests { protected override int Offset => 100; }
    [TestClass] public class ParallelIsolation2 : ParallelIsolationTests { protected override int Offset => 200; }
    [TestClass] public class ParallelIsolation3 : ParallelIsolationTests { protected override int Offset => 300; }
    [TestClass] public class ParallelIsolation4 : ParallelIsolationTests { protected override int Offset => 400; }
    [TestClass] public class ParallelIsolation5 : ParallelIsolationTests { protected override int Offset => 500; }
    [TestClass] public class ParallelIsolation6 : ParallelIsolationTests { protected override int Offset => 600; }
    [TestClass] public class ParallelIsolation7 : ParallelIsolationTests { protected override int Offset => 700; }
    [TestClass] public class ParallelIsolation8 : ParallelIsolationTests { protected override int Offset => 800; }
}
