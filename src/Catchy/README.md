# Catchy

[![NuGet](https://img.shields.io/nuget/v/Catchy.svg)](https://www.nuget.org/packages/Catchy)
[![CI](https://github.com/olesme/catchy/actions/workflows/ci.yml/badge.svg)](https://github.com/olesme/catchy/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

Async-native fluent assertion library for .NET — real soft assertions, observability hooks, and source-generator-powered typed surfaces.

```sh
dotnet add package Catchy
dotnet add package Catchy.XUnit   # or .NUnit / .MSTest / .TUnit / .ReqnrollPlugin
```

## Entry points

- Hard only: `using static Catchy.Stateless;` gives `Assert`.
- Hard and soft: an `Assert` property per test (`Asserter.NewStateful()`, flushed in teardown), or `Verify` for soft
  only (`Asserter.NewSoft()`).
- Or the runner packages' ambient asserter: `using static Catchy.Ambient;` (`Assert`, `Assert.Soft`) and
  `using static Catchy.AmbientSoft;` (`Verify`).
- `using static Catchy.StatelessAlias;` / `Catchy.AmbientAlias;` give `Check` when `Assert` clashes with the test
  runner's own.

## Hard assertions

```csharp
using static Catchy.Stateless;

await Assert.That(user.Name).IsNotNull();
await Assert.That(order.Total).IsGreaterThan(0m).Because("free orders go through promotions");
await Assert.That(tags).Contains("urgent").And().HasCount(3);
```

Every chain must be awaited; the analyzer in the package warns (CATCHY001) when one isn't.

## Hard and soft — the asserter as a property

```csharp
public abstract class AssertingTest : IAsyncLifetime   // xUnit; other runners: their setup/teardown hooks
{
    protected StatefulAsserter Assert { get; } = Asserter.NewStateful();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;
    public async ValueTask DisposeAsync() => await Assert.Soft.SoftState.FlushIfNeeded();
}

// in a test class deriving from it
await Assert.That(order.Id).IsGreaterThan(0);            // hard — throws immediately
await Assert.Soft.That(order.Total).IsGreaterThan(0m);   // soft — accumulates
await Assert.Soft.That(order.Status).IsNotEmpty();        // soft — reported together after the test
```

With a runner package, `using static Catchy.Ambient;` gives the same `Assert` / `Assert.Soft` without the base class,
and `using static Catchy.AmbientSoft;` a soft-only `Verify`.

## Quantifiers

```csharp
await Assert.ThatEachOf(items).IsNotNull();
await Assert.ThatAnyOf(statuses).Is("active");
await Assert.ThatNoneOf(errors).IsNotEmpty();
```

## Observability hooks

```csharp
var assert = Asserter.NewStateful(cfg =>
{
    cfg.OnAssertion   = [async info => await LogAssertion(info)];
    cfg.OnSoftFailure = [async info => await CaptureScreenshot(info)];
});

await assert.That(pageTitle).Contains("Dashboard");
await assert.Soft.That(userName).Is("admin");
```

## Why Catchy?

- **Async-native.** Every chain is `await`ed — async hooks with no threading workarounds.
- **Real soft assertions.** Interleave soft and hard; pass failure state across helpers, step definitions, and DI.
- **No IntelliSense pollution.** `Assert.That(value)` — not `.Should()` on every type.
- **Source-generator extensibility.** Add `[Assertable]` to your type, get a full typed assertion surface generated.
- **Trailing modifiers.** `.Because("reason").IgnoringCase()` after the assertion — reads like a sentence.
- **Conflict-free aliases.** Built-in `Check` / `Verify` and support for custom entry points.
- **MIT, permanently.**

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md) · [Contributing](https://github.com/olesme/catchy/blob/main/CONTRIBUTING.md)
