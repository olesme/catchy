# Catchy.Analyzers

Roslyn analyzers for Catchy. They ship inside the `Catchy` package and are active in every project that references it.

| ID | Severity | Description |
|----|----------|-------------|
| CATCHY001 | Warning | Assertion chain not awaited: the chain only builds a pipeline, so without `await` no assertion runs. Has a code fix that adds `await`. |
| CATCHY002 | Warning | Ambient soft assertion in detached async code (`Task.Run`, `Parallel.ForEach`): use an explicit soft asserter instance there. |

```csharp
// warning CATCHY001: no assertion runs
Assert.That(value).IsNotNull();

await Assert.That(value).IsNotNull();
```
