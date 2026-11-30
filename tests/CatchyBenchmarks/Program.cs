using System.Reflection;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace CatchyBenchmarks;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // --check runs every benchmark once and lists any that throw, so a broken scenario
        // (a passing check that fails, or a failure that isn't caught) shows up before a long run.
        if (args.Contains("--check")) return await CheckAll();

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        return 0;
    }

    private static async Task<int> CheckAll()
    {
        var failures = 0;
        foreach (var type in typeof(Program).Assembly.GetTypes().Where(t => t.GetMethods().Any(IsBenchmark)))
        {
            var instance = Activator.CreateInstance(type)!;
            foreach (var method in type.GetMethods().Where(IsBenchmark))
            {
                try
                {
                    var result = method.Invoke(instance, null);
                    if (result is Task<bool> boolTask) result = await boolTask;
                    else if (result is Task task) await task;
                    if (result is false)
                    {
                        failures++;
                        Console.WriteLine($"FAIL  {type.Name}.{method.Name}: the check was expected to fail but passed");
                        continue;
                    }
                    Console.WriteLine($"ok    {type.Name}.{method.Name}");
                }
                catch (Exception e)
                {
                    failures++;
                    var inner = e is TargetInvocationException { InnerException: { } i } ? i : e;
                    Console.WriteLine($"FAIL  {type.Name}.{method.Name}: {inner.GetType().Name}: {inner.Message.Split('\n')[0]}");
                }
            }
        }
        return failures == 0 ? 0 : 1;
    }

    private static bool IsBenchmark(MethodInfo m) => m.GetCustomAttribute<BenchmarkAttribute>() is not null;
}
