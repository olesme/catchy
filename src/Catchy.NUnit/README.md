# Catchy.NUnit

[![NuGet](https://img.shields.io/nuget/v/Catchy.NUnit.svg)](https://www.nuget.org/packages/Catchy.NUnit)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

NUnit integration for Catchy — per-test ambient asserter with automatic soft-assertion flush on teardown.

```sh
dotnet add package Catchy
dotnet add package Catchy.NUnit
```

This package keeps an ambient asserter per test for you. Without it, an `Assert` property on a base test class (`Asserter.NewStateful()` created in `[SetUp]`, flushed in `[TearDown]`) gives each test its own asserter with nothing behind the scenes; see [the sample](https://github.com/olesme/catchy/blob/main/samples/RunnerNUnitDemo/PropertySamples.cs).

## Setup

Derive your test class from `AmbientTestBase`:

```csharp
using Catchy;
using Catchy.NUnit;
using static Catchy.AmbientAlias;  // Check: the ambient Assert, named so it doesn't clash with NUnit's Assert

[TestFixture]
public class OrderTests : AmbientTestBase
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

`AmbientTestBase` sets up the ambient provider and flushes accumulated soft failures in teardown. No extra configuration needed.

## Without a base class

```csharp
[assembly: Catchy.NUnit.AmbientAssertions]   // or [AmbientAssertions] on a fixture
```

Every test then gets its own ambient asserter, flushed after the test, as with `AmbientTestBase`.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md)
