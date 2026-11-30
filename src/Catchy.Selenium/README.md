# Catchy.Selenium

[![NuGet](https://img.shields.io/nuget/v/Catchy.Selenium.svg)](https://www.nuget.org/packages/Catchy.Selenium)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

Catchy assertions for [Selenium WebDriver](https://www.selenium.dev/documentation/webdriver/): the driver (URL, title,
elements) and elements (visibility, state, text, value, attributes).

```sh
dotnet add package Catchy
dotnet add package Catchy.Selenium
```

## Usage

```csharp
using Catchy;
using OpenQA.Selenium;
using static Catchy.Stateless;

await Assert.That(driver).HasUrl("https://shop.example/checkout").And().HasTitle("Checkout");
await Assert.That(driver).Element(By.Id("submit")).IsVisible().And().IsEnabled().And().HasText("Pay");
await Assert.That(element).HasAttribute("aria-busy", "false").And().HasClass("ready");
await Assert.ThatEachOf(driver.FindElements(By.CssSelector(".item"))).IsVisible();
```

Checks wait. Each one polls until it holds or the timeout passes, the asserter's `DefaultPollingTimeout` (5 seconds) unless the chain sets one:

```csharp
await Assert.That(driver).WithTimeout(TimeSpan.FromSeconds(10)).Element(By.Id("toast")).HasText("Saved");
```

- `Element(By)` waits for the element to appear and fails the chain when none does within the timeout.
- A stale element is read again on the next poll. When the check still fails, the message shows the last value read and
  the last error, and every interim error goes to the `OnInterimError` hook.
- `Url()`, `Title()`, `PageSource()`, `Elements(By)`, `Text()`, `Attribute(name)` and `CssValue(name)` read the value
  once, when the checks run, and continue with the string or collection assertions: `.Url().Contains("/checkout")`.

| On | Waiting checks | Read once |
| --- | --- | --- |
| `IWebDriver` | `HasUrl`, `HasTitle`, `Element(By)` | `Url()`, `Title()`, `PageSource()`, `Elements(By)` |
| `IWebElement` | `IsVisible`, `IsHidden`, `IsEnabled`, `IsDisabled`, `IsSelected`, `IsNotSelected`, `HasText`, `ContainsText`, `HasValue`, `HasAttribute`, `HasClass`, `HasTagName` | `Text()`, `Attribute(name)`, `CssValue(name)` |

Text comparisons use the asserter's `DefaultStringComparison`. Soft mode, `Because`, hooks and quantified entries
(`ThatEachOf`) work as for any Catchy assertion.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Integration tutorial](https://github.com/olesme/catchy/blob/main/docs/maintainers/integration-extension-tutorial.md)
