# Catchy.Assertions Documentation

![Cat Chy catching a bug in documentation](../assets/branding/cat-chy-bug-catch-2.png)

Catchy is an async-native fluent assertion library for .NET with:

- hard and soft assertion modes,
- lazy await-triggered execution,
- structured observability hooks,
- extensibility through typed extensions and source generation.

## For users

- **Usage guide:** [USAGE_GUIDE.md](USAGE_GUIDE.md)
  - entry points, in the recommended order (stateless `Assert`, the asserter as a property, explicit instances,
    ambient integrations)
  - soft assertions: accumulation, guards, hooks, flush
  - hooks and wrappers for logging, reporting and screenshots
- **Extensibility guide:** [extensibility-guide.md](extensibility-guide.md): `[AssertFor]`, `a.Assertion(...)`,
  `a.Guard(...)`, `[Assertable]`, cross-type rules, `[GenerateTypedOverloads]`, `[AssertEntry]`, `[AssertVia]`
- **Agentic observability and spec-driven tracing:** [agentic-observability.md](agentic-observability.md)
- **Versioning and maturity policy:** [versioning-policy.md](versioning-policy.md)
- **Samples:** [../samples/README.md](../samples/README.md)

## For contributors and maintainers

- **Contributing workflow:** [../CONTRIBUTING.md](../CONTRIBUTING.md)
- **Architecture:** [maintainers/ARCHITECTURE.md](maintainers/ARCHITECTURE.md)
- **Source generation model:** [maintainers/SourceGenerator_Architecture.md](maintainers/SourceGenerator_Architecture.md)
- **Integration package tutorial:** [maintainers/integration-extension-tutorial.md](maintainers/integration-extension-tutorial.md)
- **Quality gates:** [maintainers/quality-gates.md](maintainers/quality-gates.md)
- **Candidate integration catalog:** [maintainers/integration-catalog.md](maintainers/integration-catalog.md)
- **Repository structure:** [maintainers/repository-structure.md](maintainers/repository-structure.md)
- **AI instructions policy:** [maintainers/ai-instructions-policy.md](maintainers/ai-instructions-policy.md)
- **SonarLint adoption:** [maintainers/sonarlint-adoption.md](maintainers/sonarlint-adoption.md)

## Quick reference

Every chain is awaited; `await` runs it.

```csharp
using Catchy;
using static Catchy.Stateless;

await Assert.That(user.Age).IsAtLeast(18);
await Assert.ThatEachOf(values).IsPositive();
```

Hard and soft in one test, with the asserter as a property (one per test, flushed in the runner's teardown), or the
ambient `Assert` / `Verify` from a runner package:

```csharp
await Assert.That(order.Id).IsGreaterThan(0);          // hard
await Assert.Soft.That(order.Total).IsGreaterThan(0m); // soft
```

A soft asserter on its own is flushed with:

```csharp
await Assert.That(verify).HasNoErrors();
```

`Catchy.SourceGenerator` is added only for attribute-driven generation; see
[maintainers/SourceGenerator_Architecture.md](maintainers/SourceGenerator_Architecture.md) and `tests/NuGetPackageSmoke`.
