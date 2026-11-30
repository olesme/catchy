# Catchy.Puppeteer

[![NuGet](https://img.shields.io/nuget/v/Catchy.Puppeteer.svg)](https://www.nuget.org/packages/Catchy.Puppeteer)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

Catchy assertions for [PuppeteerSharp](https://www.puppeteersharp.com/): the page (title, URL, elements) and element
handles (visibility, state, text, value, attributes).

```sh
dotnet add package Catchy
dotnet add package Catchy.Puppeteer
```

## Usage

```csharp
using Catchy;
using static Catchy.Stateless;

await Assert.That(page).HasTitle("Dashboard").And().HasUrl("https://app.example/dashboard");
await Assert.That(page).Element("#submit").IsVisible().And().IsEnabled().And().HasText("Pay");
await Assert.That(page).Element("::-p-text(Saved)").IsVisible();
await Assert.That(element).HasAttribute("aria-disabled", "false").And().HasClass("ready");
await Assert.ThatEachOf(await page.QuerySelectorAllAsync(".item")).IsVisible();
```

Checks wait inside the browser: the condition is evaluated on every animation frame (Puppeteer's `WaitForFunctionAsync`)
until it holds or the timeout passes, the asserter's `DefaultPollingTimeout` (5 seconds) unless the chain sets one:

```csharp
await Assert.That(page).WithTimeout(TimeSpan.FromSeconds(10)).Element("#toast").HasText("Saved");
```

- `Element(selector)` waits for the element (Puppeteer selectors, including `::-p-text(...)` and `::-p-aria(...)`) and
  fails the chain when none appears within the timeout.
- When a check times out, the message shows the value the browser had, read once more.
- Text comparisons run in the browser: they ignore case when the asserter's `DefaultStringComparison` does
  (`OrdinalIgnoreCase` and the culture variants), and compare exactly otherwise.
- `Url()`, `Title()`, `Elements(selector)`, `Text()` and `Attribute(name)` read the value once, when the checks run.

| On | Waiting checks | Read once |
| --- | --- | --- |
| `IPage` | `HasTitle`, `HasUrl`, `Element(selector)` | `Url()`, `Title()`, `Elements(selector)` |
| `IElementHandle` | `IsVisible`, `IsHidden`, `IsEnabled`, `IsDisabled`, `IsChecked`, `IsNotChecked`, `HasText`, `ContainsText`, `HasValue`, `HasAttribute`, `HasClass`, `HasTagName` | `Text()`, `Attribute(name)` |

## Screenshot on failure

`PuppeteerHooks.ScreenshotOnFailure` is a hook for the asserter's `OnAssertion` and `OnSoftFailure`:

```csharp
var assert = Asserter.NewStateful(s =>
{
    s.OnAssertion = [PuppeteerHooks.ScreenshotOnFailure(page, "screenshots")];
    s.OnSoftFailure = [PuppeteerHooks.ScreenshotOnFailure(page, "screenshots")];
});
```

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Integration tutorial](https://github.com/olesme/catchy/blob/main/docs/maintainers/integration-extension-tutorial.md)
