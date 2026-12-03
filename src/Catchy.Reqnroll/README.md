# Catchy.ReqnrollPlugin

[![NuGet](https://img.shields.io/nuget/v/Catchy.ReqnrollPlugin.svg)](https://www.nuget.org/packages/Catchy.ReqnrollPlugin)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

Reqnroll plugin for Catchy: a scenario-scoped `StatefulAsserter`, and soft-assertion failures that fail the
scenario as a real final step.

```sh
dotnet add package Catchy
dotnet add package Catchy.ReqnrollPlugin
```

## Setup

Nothing to configure. The package is both a Reqnroll runtime plugin and a generator plugin, and Reqnroll picks
both up from the package reference. Inject `StatefulAsserter` into step classes through the Reqnroll container:

```csharp
using Catchy;
using Reqnroll;

[Binding]
public class OrderSteps
{
    private readonly StatefulAsserter _assert;

    public OrderSteps(StatefulAsserter assert)
    {
        _assert = assert;
    }

    [Then("the order total is greater than zero")]
    public async Task Order_total_is_positive()
    {
        // Hard — throws immediately
        await _assert.That(order.Id).IsGreaterThan(0);

        // Soft — accumulates across steps, reported at the end of the scenario
        await _assert.Soft.That(order.Total).IsGreaterThan(0m);
        await _assert.Soft.That(order.Status).IsNotEmpty();
    }
}
```

## How soft failures are reported

- Each soft failure is written to the step's output as it happens (`[SOFT FAIL]: ...`).
- At generation time the plugin adds one call after the last step of every scenario. If the scenario's asserter
  holds unflushed soft failures, that call runs a real step, `And the soft assertion failures are reported`,
  which throws the aggregate. The failure therefore lands inside the test body, as an ordinary failed step:
  test runners, retry plugins and reports see it like any other step failure. A scenario without soft failures
  gets no extra step.
- A scenario that already failed for another reason keeps that error. Its soft failures are only in the output.
- Soft assertions belong in steps. The flush step is the scenario's last step, so a soft failure raised later, in
  an `AfterScenario` hook, is only written to the output; use hard assertions in hooks.

Calling `_assert.Soft.SoftState.FlushIfNeeded()` yourself flushes earlier; `_assert.Soft.Clear()` drops the
collected failures.

## Ambient usage

```csharp
using Catchy;
using static Catchy.Ambient;

[Then("the order is valid")]
public async Task Order_is_valid()
{
    await Assert.That(order.Id).IsGreaterThan(0);
    await Assert.Soft.That(order.Total).IsGreaterThan(0m);
}
```

## Configuration

Optional, in `reqnroll.json`:

```json
{
  "catchy": {
    "generationInterceptorOrder": 100
  }
}
```

`generationInterceptorOrder` positions the generated flush among other generation plugins built on the
[Ohirok Reqnroll plugin SDK](https://github.com/olesme/ohirok.reqnroll), which this plugin uses; a lower order is
further from the steps. The default suits almost every setup.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Usage guide](https://github.com/olesme/catchy/blob/main/docs/USAGE_GUIDE.md)
