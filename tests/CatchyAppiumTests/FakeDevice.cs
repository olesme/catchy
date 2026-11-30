using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.iOS;

namespace CatchyAppiumTests;

// The Appium server side of a session: the real AndroidDriver/IOSDriver send their commands here, and the test changes
// the device's state while a check polls. A command the fake doesn't know fails with its name, so a test never passes
// on a command it didn't mean to answer.
public sealed class FakeDevice : ICommandExecutor
{
    public string Context { get; set; } = "NATIVE_APP";
    public List<string> Contexts { get; } = ["NATIVE_APP"];
    public string Orientation { get; set; } = "PORTRAIT";
    public bool KeyboardShown { get; set; }
    public HashSet<string> InstalledApps { get; } = [];
    public Dictionary<string, int> AppStates { get; } = new();
    public string CurrentActivity { get; set; } = ".MainActivity";
    public string CurrentPackage { get; set; } = "com.example.shop";
    public bool Locked { get; set; }
    public int TransientFailures { get; set; }
    public List<string> Commands { get; } = [];

    public AndroidDriver Android()
        => new(this, new AppiumOptions { PlatformName = "Android", AutomationName = "UiAutomator2" });

    public IOSDriver IOS()
        => new(this, new AppiumOptions { PlatformName = "iOS", AutomationName = "XCUITest" });

    public static void Later(int milliseconds, Action change)
        => _ = Task.Delay(milliseconds).ContinueWith(_ => change(), TaskScheduler.Default);

    public bool TryAddCommand(string commandName, CommandInfo? info) => true;

    public Task<Response> ExecuteAsync(Command commandToExecute) => Task.FromResult(Execute(commandToExecute));

    public Response Execute(Command command)
    {
        lock (Commands) Commands.Add(command.Name);
        if (command.Name == DriverCommand.NewSession)
            return Ok(new Dictionary<string, object> { ["platformName"] = "Android" });
        if (command.Name == DriverCommand.Quit)
            return Ok(null);

        if (TransientFailures > 0)
        {
            TransientFailures--;
            throw new WebDriverException("the device is busy");
        }

        var script = command.Name == "executeScript" && command.Parameters.TryGetValue("script", out var s) ? s as string : null;
        var args = ScriptArgs(command);
        return (script ?? command.Name) switch
        {
            // The names Appium.WebDriver 9 sends (commands, or executeScript with a "mobile:" script).
            "getContext" => Ok(Context),
            "contexts" => Ok(Contexts.Cast<object>().ToArray()),
            "getOrientation" => Ok(Orientation),
            "mobile:isKeyboardShown" => Ok(KeyboardShown),
            "isAppInstalled" => Ok(InstalledApps.Contains(App(command, args))),
            "mobile:queryAppState" => Ok(AppStates.TryGetValue(App(command, args), out var st) ? st : 0),
            "mobile:getCurrentActivity" => Ok(CurrentActivity),
            "mobile:getCurrentPackage" => Ok(CurrentPackage),
            "mobile: isLocked" => Ok(Locked),
            _ => throw new NotSupportedException(
                $"FakeDevice does not answer '{script ?? command.Name}' ({command.ParametersAsJsonString})"),
        };
    }

    private static Response Ok(object? value) => new("session-1", value!, WebDriverResult.Success);

    private static Dictionary<string, object>? ScriptArgs(Command command)
        => command.Parameters.TryGetValue("args", out var a) && a is object[] { Length: > 0 } list ? list[0] as Dictionary<string, object> : null;

    private static string App(Command command, Dictionary<string, object>? args)
    {
        foreach (var key in new[] { "appId", "bundleId" })
        {
            if (command.Parameters.TryGetValue(key, out var v) && v is string s1) return s1;
            if (args is not null && args.TryGetValue(key, out var w) && w is string s2) return s2;
        }
        throw new NotSupportedException($"No app id in {command.Name} ({command.ParametersAsJsonString})");
    }

    public void Dispose() { }
}
