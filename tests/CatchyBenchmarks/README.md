# Catchy benchmarks

BenchmarkDotNet comparison of the same checks written with Catchy, FluentAssertions 7.2.2, Shouldly 4.3.0,
NUnit 4.6.1 and xUnit's `Assert` (xunit.v3.assert 4.0.3). The suite is opt-in: CI builds it but doesn't run it,
and there is no regression gate.

```shell
dotnet run -c Release --project tests/CatchyBenchmarks -- --check            # every benchmark once, verifies outcomes
dotnet run -c Release --project tests/CatchyBenchmarks -- --filter '*'       # full run
dotnet run -c Release --project tests/CatchyBenchmarks -- --filter '*Chain*' # one scenario
```

`--check` fails if a passing check throws or a check that should fail passes, so a broken scenario shows up
before a long run.

## Scenarios

| Scenario | What runs |
| --- | --- |
| `SingleAssert` | one passing equality check |
| `SingleFailingAssert` | one failing equality check, exception caught |
| `ChainOfFive` | five passing checks on one value (chained where the library chains) |
| `CollectionOfHundred` | every item of 100 satisfies a predicate |
| `SoftFlushOfTen` | ten failing checks collected and reported together |

NUnit is left out of the two failing scenarios: outside a running NUnit test it keeps every failure in its ad-hoc
context, so the numbers wouldn't describe a failure inside a test. In `SoftFlushOfTen` the libraries collect
differently: Catchy `SoftAsserter`, FluentAssertions `AssertionScope`, Shouldly `ShouldSatisfyAllConditions`,
xUnit `Assert.Multiple`.

## Results

Catchy is the baseline (ratio 1.00). Measured on 2026-11-30:

```text
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200)
Intel Core Ultra 7 265H 2.20GHz, 16 cores
.NET 8.0.34, X64 RyuJIT x86-64-v3
```

| Scenario | Library | Mean | Ratio | Allocated |
| --- | --- | ---: | ---: | ---: |
| SingleAssert | Catchy | 217 ns | 1.00 | 1464 B |
| | FluentAssertions | 84 ns | 0.39 | 920 B |
| | Shouldly | 41 ns | 0.19 | 400 B |
| | NUnit | 38 ns | 0.18 | 344 B |
| | xUnit | 30 ns | 0.14 | 376 B |
| SingleFailingAssert | Catchy | 26.2 µs | 1.00 | 9.1 KB |
| | FluentAssertions | 46.9 µs | 1.79 | 37.8 KB |
| | Shouldly | 72.9 µs | 2.79 | 57.3 KB |
| | xUnit | 3.5 µs | 0.13 | 1.1 KB |
| ChainOfFive | Catchy | 1,168 ns | 1.00 | 6712 B |
| | FluentAssertions | 9,222 ns | 7.91 | 8928 B |
| | Shouldly | 131 ns | 0.11 | 1208 B |
| | NUnit | 602 ns | 0.52 | 4048 B |
| | xUnit | 37 ns | 0.03 | 448 B |
| CollectionOfHundred | Catchy | 19.2 µs | 1.00 | 118,720 B |
| | FluentAssertions | 8.7 µs | 0.45 | 6920 B |
| | Shouldly | 8.6 µs | 0.45 | 4848 B |
| | NUnit | 2.6 µs | 0.14 | 10,867 B |
| | xUnit | 0.17 µs | 0.01 | 160 B |
| SoftFlushOfTen | Catchy | 156 µs | 1.00 | 68.4 KB |
| | FluentAssertions | 437 µs | 2.80 | 487.8 KB |
| | Shouldly | 821 µs | 5.25 | 602.5 KB |
| | xUnit | 38 µs | 0.24 | 12.8 KB |

Reading the numbers:

- Passing checks cost Catchy a few hundred nanoseconds: the pipeline records the chain, the expressions and
  the call site for the message it would build on failure. A test does thousands of these at most.
- Failing checks and soft collection are where the message is built; there Catchy is ahead of FluentAssertions
  and Shouldly. xUnit's `Assert` builds a much shorter message.
- `CollectionOfHundred` allocates about 1.2 KB per item, the clearest place for hot-path work.
