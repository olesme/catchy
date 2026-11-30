# Catchy.XUnit

[![NuGet](https://img.shields.io/nuget/v/Catchy.XUnit.svg)](https://www.nuget.org/packages/Catchy.XUnit)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

xUnit v3 integration for Catchy — per-test ambient asserter with automatic soft-assertion flush on teardown.

```sh
dotnet add package Catchy
dotnet add package Catchy.XUnit
```

This package keeps an ambient asserter per test for you. Without it, an `Assert` property on a base test class (`Asserter.NewStateful()`, flushed in `DisposeAsync`) gives each test its own asserter with nothing behind the scenes; see [the sample](https://github.com/olesme/catchy/blob/main/samples/RunnerXUnitDemo/PropertySamples.cs).

## Setup

Derive your test class from `AmbientTestBase`:

```csharp
using Catchy;
using Catchy.XUnit;
using static Catchy.AmbientAlias;  // Check: the ambient Assert, named so it doesn't clash with xUnit's Assert

public class OrderTests : AmbientTestBase
{
    [Fact]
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

`AmbientTestBase` uses `AsyncLocal` scope and flushes accumulated soft failures in `DisposeAsync`. No extra configuration needed.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md)
