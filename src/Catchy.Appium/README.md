# Catchy.Appium

[![NuGet](https://img.shields.io/nuget/v/Catchy.Appium.svg)](https://www.nuget.org/packages/Catchy.Appium)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](https://github.com/olesme/catchy/blob/main/LICENSE)

Mobile assertions for [Appium](https://appium.io/) drivers: context, orientation, keyboard, installed apps and their
state, and the Android and iOS specifics. An Appium driver is a Selenium driver, so the element and driver assertions
(`Element(By)`, `HasText`, `IsVisible`, `WithTimeout`, ...) come from
[Catchy.Selenium](https://www.nuget.org/packages/Catchy.Selenium), which this package brings.

```sh
dotnet add package Catchy
dotnet add package Catchy.Appium
```

## Usage

```csharp
using Catchy;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Enums;
using static Catchy.Stateless;

await Assert.That(androidDriver).IsUnlocked().And().HasCurrentActivity(".CheckoutActivity")
    .And().HasAppState("com.example.shop", AppState.RunningInForeground);
await Assert.That(androidDriver).Element(MobileBy.AccessibilityId("pay")).IsVisible().And().IsEnabled();
await Assert.That(iosDriver).HasContext("WEBVIEW_1").And().IsKeyboardHidden();
```

The chain keeps the driver's type, so the Android or iOS assertions, the ones for every Appium driver and the
Selenium ones go in one chain. Every check waits: it asks the device again until the condition holds or the timeout
passes, the asserter's `DefaultPollingTimeout` (5 seconds) unless the chain sets one with `WithTimeout`. A WebDriver
error on the way (a busy device, a stale element) means "not yet"; the failure shows the last value read.

| On | Assertions |
| --- | --- |
| any `AppiumDriver` | `IsInContext`, `HasContext`, `HasOrientation`, `IsKeyboardShown`, `IsKeyboardHidden`, `IsAppInstalled`, `IsAppNotInstalled`, `Context()` |
| `AndroidDriver` | `HasCurrentActivity`, `HasCurrentPackage`, `IsLocked`, `IsUnlocked`, `HasAppState` |
| `IOSDriver` | `IsLocked`, `IsUnlocked`, `HasAppState` |

Locators such as `MobileBy.AccessibilityId(...)` are `By`s, so `Element(...)` takes them as it takes `By.Id(...)`.

> **Pre-1.0 — API will change.**
> [Full docs](https://github.com/olesme/catchy) · [Integration tutorial](https://github.com/olesme/catchy/blob/main/docs/maintainers/integration-extension-tutorial.md)
