using System.Collections.ObjectModel;
using System.Drawing;
using OpenQA.Selenium;

namespace CatchySeleniumTests;

// An element whose state the test changes while a check polls. Reads can be set to throw (a stale element).
public sealed class FakeElement : IWebElement
{
    public bool Displayed { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool Selected { get; set; }
    public string Text { get; set; } = "";
    public string TagName { get; set; } = "div";
    public Dictionary<string, string> Attributes { get; } = new();
    public Dictionary<string, string> Properties { get; } = new();
    public int StaleReads { get; set; }

    private T Read<T>(T value)
    {
        if (StaleReads > 0)
        {
            StaleReads--;
            throw new StaleElementReferenceException("stale element reference: element is not attached to the page document");
        }
        return value;
    }

    bool IWebElement.Displayed => Read(Displayed);
    bool IWebElement.Enabled => Read(Enabled);
    bool IWebElement.Selected => Read(Selected);
    string IWebElement.Text => Read(Text);
    string IWebElement.TagName => Read(TagName);
    public string? GetDomAttribute(string attributeName) => Read(Attributes.TryGetValue(attributeName, out var v) ? v : null);
    public string? GetDomProperty(string propertyName) => Read(Properties.TryGetValue(propertyName, out var v) ? v : null);

    public Point Location => Point.Empty;
    public Size Size => Size.Empty;
    public void Clear() { }
    public void SendKeys(string text) { }
    public void Submit() { }
    public void Click() { }
    public string GetAttribute(string attributeName) => GetDomAttribute(attributeName)!;
    public string GetCssValue(string propertyName) => propertyName == "color" ? "rgba(0, 0, 0, 1)" : "";
    public ISearchContext GetShadowRoot() => throw new NotSupportedException();
    public IWebElement FindElement(By by) => throw new NoSuchElementException();
    public ReadOnlyCollection<IWebElement> FindElements(By by) => new([]);
}

// A driver whose URL, title and elements the test changes while a check polls.
public sealed class FakeDriver : IWebDriver
{
    public string Url { get; set; } = "about:blank";
    public string Title { get; set; } = "";
    public string PageSource { get; set; } = "<html></html>";
    public Dictionary<string, IWebElement> Elements { get; } = new();

    public IWebElement FindElement(By by)
        => Elements.TryGetValue(by.ToString(), out var e) ? e : throw new NoSuchElementException($"no such element: {by}");

    public ReadOnlyCollection<IWebElement> FindElements(By by)
        => new(Elements.TryGetValue(by.ToString(), out var e) ? [e] : []);

    public string CurrentWindowHandle => "main";
    public ReadOnlyCollection<string> WindowHandles => new(["main"]);
    public void Close() { }
    public void Quit() { }
    public IOptions Manage() => throw new NotSupportedException();
    public INavigation Navigate() => throw new NotSupportedException();
    public ITargetLocator SwitchTo() => throw new NotSupportedException();
    public void Dispose() { }
    public ValueTask DisposeAsync() => default;

    // Applies a change after a delay, while the check under test is polling.
    public static void Later(int milliseconds, Action change)
        => _ = Task.Delay(milliseconds).ContinueWith(_ => change(), TaskScheduler.Default);
}
