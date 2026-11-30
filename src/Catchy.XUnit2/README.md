# Catchy.XUnit2

[![NuGet](https://img.shields.io/nuget/v/Catchy.XUnit2.svg)](https://www.nuget.org/packages/Catchy.XUnit2)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

xUnit v2 integration for Catchy: a per-test ambient asserter whose soft failures are flushed after the test. For xUnit
v3 use [Catchy.XUnit](https://www.nuget.org/packages/Catchy.XUnit); both use the namespace `Catchy.XUnit`, so moving
to v3 is a package swap.

```sh
dotnet add package Catchy
dotnet add package Catchy.XUnit2
```

Without this package, an `Assert` property on a base test class (`Asserter.NewStateful()`, flushed in `DisposeAsync`)
gives each test its own asserter with nothing behind the scenes; see
[the sample](https://github.com/olesme/catchy/blob/main/samples/RunnerXUnitDemo/PropertySamples.cs).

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

        // Hard: throws on failure
        await Check.That(order.Id).IsGreaterThan(0);

        // Soft: collected, and the test fails after it ends
        await Check.Soft.That(order.Total).IsGreaterThan(0m);
        await Check.Soft.That(order.Status).IsNotEmpty();
    }
}
```

The ambient asserter lives in the test's async flow, Catchy's default ambient scope; `AmbientTestBase` creates it
before the test and flushes its soft failures in `DisposeAsync`.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md)
