# Catchy.TUnit

[![NuGet](https://img.shields.io/nuget/v/Catchy.TUnit.svg)](https://www.nuget.org/packages/Catchy.TUnit)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

TUnit integration for Catchy — per-test ambient asserter via global hooks with automatic soft-assertion flush on teardown.

```sh
dotnet add package Catchy
dotnet add package Catchy.TUnit
```

This package keeps an ambient asserter per test for you. Without it, an `Assert` property on a base test class (`Asserter.NewStateful()`, flushed in `[After(Test)]`) gives each test its own asserter with nothing behind the scenes; see [the sample](https://github.com/olesme/catchy/blob/main/samples/RunnerTUnitDemo/PropertySamples.cs).

## Setup

TUnit uses global hooks — no base class required. Add `Catchy.TUnit` and the hooks register automatically.

```csharp
using Catchy;
using static Catchy.AmbientAlias;  // Check: the ambient Assert, named so it doesn't clash with TUnit's Assert

public class OrderTests
{
    [Test]
    public async Task Order_is_valid()
    {
        var order = GetOrder();

        // Hard — throws immediately on failure
        await Check.That(order.Id).IsGreaterThan(0);

        // Soft — accumulates, flushed automatically at end of test
        await Check.Soft.That(order.Total).IsGreaterThan(0m);
        await Check.Soft.That(order.Status).IsNotEmpty();
    }
}
```

`AmbientHooks` registers before/after-test hooks globally, and soft failures are flushed after each test. The ambient
asserter belongs to the test (it is kept in the test's `TestContext`), so parallel tests and code after an `await` on
another thread always see their own.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md)
