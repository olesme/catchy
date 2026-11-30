# Samples

This folder contains runnable, focused examples covering Catchy usage patterns across:

- extensibility mechanisms,
- stateful hooks/wrappers and soft-flush flows,
- framework runner integrations.

## Coverage matrix

| Area | Sample project | Status | Notes |
|---|---|---|---|
| AssertEntry + AssertVia (UI abstractions) | `PlaywrightAbstractionsDemo` | ✅ | Existing sample covering two entry-point strategies |
| Extensibility mechanisms (`AssertFor`, `Assertable`, typed overloads, delegation) | `ExtensibilityMatrixDemo` | ✅ | Added in this expansion |
| Stateful hooks/wrappers (`OnAssertion`, `OnSoftFailure`, `OnExecution`) | `StatefulHooksAndFlushDemo` | ✅ | Includes trace-style logging examples |
| Manual soft flush | `StatefulHooksAndFlushDemo` | ✅ | Explicit `FlushIfNeeded` and assertion-based flush |
| Asserter as a property (recommended for hard + soft) | `Runner*Demo/PropertySamples.cs`, `RunnerReqnrollDemo` | ✅ | Base class / base steps with the runner's own setup and teardown |
| Ambient asserter via runner packages | `RunnerXUnitDemo`, `RunnerNUnitDemo`, `RunnerMSTestDemo`, `RunnerTUnitDemo` (`AmbientSamples.cs`) | ✅ | Package base classes / hooks flush automatically |
| Reqnroll integration patterns | `RunnerReqnrollDemo` | ✅ | Base steps with the scenario's asserter from the container in an `Assert` property |

## Sample index

### 1) `PlaywrightAbstractionsDemo`

Demonstrates:

- `AssertEntry` for typed hierarchy entry points,
- `AssertVia` for delegated entry points to inner locator-like objects.

### 2) `ExtensibilityMatrixDemo`

Demonstrates:

- plain extension methods,
- `[AssertFor]` generated assertions,
- `[Assertable]` member-level generation,
- `[GenerateTypedOverloads]` typed fan-out,
- composition/delegation patterns.

### 3) `StatefulHooksAndFlushDemo`

Demonstrates:

- per-asserter hooks (`OnAssertion`, `OnSoftFailure`),
- execution wrappers (`OnExecution`) for telemetry/evidence,
- manual and assertion-style soft flush,
- checkpoint/revert flow.

### 4) Runner samples

- `RunnerXUnitDemo` — ambient + base class/fixture pattern.
- `RunnerNUnitDemo` — ambient + base class teardown flush.
- `RunnerMSTestDemo` — provider behavior with `TestContext`-oriented lifecycle.
- `RunnerTUnitDemo` — ambient + TUnit hook style.
- `RunnerReqnrollDemo` — plugin/ambient + DI/base-steps/container-owned usage notes.

## Running samples

Each sample has its own project and can be run/built individually from repository root.

Examples:

- `dotnet build samples/ExtensibilityMatrixDemo/ExtensibilityMatrixDemo.csproj`
- `dotnet build samples/StatefulHooksAndFlushDemo/StatefulHooksAndFlushDemo.csproj`

Runner-oriented samples are test projects; run them via test runner or `dotnet test`.
