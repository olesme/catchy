using BenchmarkDotNet.Attributes;
using Catchy;
using FluentAssertions;
using FluentAssertions.Execution;
using Shouldly;
using static Catchy.StatelessAlias;
using NAssert = NUnit.Framework.Assert;
using NIs = NUnit.Framework.Is;
using XAssert = Xunit.Assert;

namespace CatchyBenchmarks;

// Each scenario compares the same check written with each library. Catchy is the baseline (ratio 1.00).
// Scenarios that fail on purpose return true when the failure was raised; Program --check verifies that.
// Values come from fields so the JIT can't fold the checks away.

[MemoryDiagnoser]
public class SingleAssert
{
    private int _value = 42;
    private int _expected = 42;

    [Benchmark(Baseline = true)] public async Task Catchy() => await Check.That(_value).Is(_expected);
    [Benchmark] public void FluentAssertions() => _value.Should().Be(_expected);
    [Benchmark] public void Shouldly() => _value.ShouldBe(_expected);
    [Benchmark] public void NUnit() => NAssert.That(_value, NIs.EqualTo(_expected));
    [Benchmark] public void XUnit() => XAssert.Equal(_expected, _value);
}

[MemoryDiagnoser]
public class SingleFailingAssert
{
    private int _value = 41;
    private int _expected = 42;

    [Benchmark(Baseline = true)]
    public async Task<bool> Catchy() { try { await Check.That(_value).Is(_expected); return false; } catch (AssertionException) { return true; } }

    [Benchmark]
    public bool FluentAssertions() { try { _value.Should().Be(_expected); return false; } catch (Exception) { return true; } }

    [Benchmark]
    public bool Shouldly() { try { _value.ShouldBe(_expected); return false; } catch (ShouldAssertException) { return true; } }

    // No NUnit here: outside a running NUnit test every failure is kept in NUnit's ad-hoc context,
    // so each call gets slower and the measurement says nothing about a failure inside a test.

    [Benchmark]
    public bool XUnit() { try { XAssert.Equal(_expected, _value); return false; } catch (Xunit.Sdk.XunitException) { return true; } }
}

[MemoryDiagnoser]
public class ChainOfFive
{
    private int _value = 42;

    [Benchmark(Baseline = true)]
    public async Task Catchy() => await Check.That(_value)
        .IsGreaterThan(0).And().IsLessThan(100).And().IsEven().And().IsNot(7).And().IsBetween(1, 99);

    [Benchmark]
    public void FluentAssertions() => _value.Should()
        .BePositive().And.BeLessThan(100).And.Match(v => v % 2 == 0).And.NotBe(7).And.BeInRange(1, 99);

    [Benchmark]
    public void Shouldly()
    {
        _value.ShouldBePositive();
        _value.ShouldBeLessThan(100);
        (_value % 2).ShouldBe(0);
        _value.ShouldNotBe(7);
        _value.ShouldBeInRange(1, 99);
    }

    [Benchmark]
    public void NUnit() => NAssert.That(_value,
        NIs.Positive.And.LessThan(100).And.Matches<int>(v => v % 2 == 0).And.Not.EqualTo(7).And.InRange(1, 99));

    [Benchmark]
    public void XUnit()
    {
        XAssert.True(_value > 0);
        XAssert.True(_value < 100);
        XAssert.True(_value % 2 == 0);
        XAssert.NotEqual(7, _value);
        XAssert.InRange(_value, 1, 99);
    }
}

[MemoryDiagnoser]
public class CollectionOfHundred
{
    private readonly List<int> _items = Enumerable.Range(1, 100).ToList();

    [Benchmark(Baseline = true)] public async Task Catchy() => await Check.ThatEachOf(_items).Satisfies(i => i > 0);
    [Benchmark] public void FluentAssertions() => _items.Should().OnlyContain(i => i > 0);
    [Benchmark] public void Shouldly() => _items.ShouldAllBe(i => i > 0);
    [Benchmark] public void NUnit() => NAssert.That(_items, NIs.All.GreaterThan(0));
    [Benchmark] public void XUnit() => XAssert.All(_items, i => XAssert.True(i > 0));
}

// Ten failing checks collected and reported together. NUnit's Assert.Multiple needs a running NUnit test,
// so the built-in comparison here is xUnit's Assert.Multiple.
[MemoryDiagnoser]
public class SoftFlushOfTen
{
    private int _value = -1;

    [Benchmark(Baseline = true)]
    public async Task<bool> Catchy()
    {
        var verify = new SoftAsserter();
        for (var i = 0; i < 10; i++) await verify.That(_value).Is(i);
        try { await verify.SoftState.FlushIfNeeded(); return false; } catch (AggregateAssertionException) { return true; }
    }

    [Benchmark]
    public bool FluentAssertions()
    {
        try
        {
            using var scope = new AssertionScope();
            for (var i = 0; i < 10; i++) _value.Should().Be(i);
        }
        catch (Exception) { return true; }
        return false;
    }

    [Benchmark]
    public bool Shouldly()
    {
        var conditions = new Action[10];
        for (var i = 0; i < 10; i++) { var expected = i; conditions[i] = () => _value.ShouldBe(expected); }
        try { _value.ShouldSatisfyAllConditions(conditions); return false; } catch (ShouldAssertException) { return true; }
    }

    [Benchmark]
    public bool XUnit()
    {
        var checks = new Action[10];
        for (var i = 0; i < 10; i++) { var expected = i; checks[i] = () => XAssert.Equal(expected, _value); }
        try { XAssert.Multiple(checks); return false; } catch (Xunit.Sdk.XunitException) { return true; }
    }
}
