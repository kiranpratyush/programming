using Experiment.DotNet.Auth;
using Experiment.DotNet.CancelLab;
using Experiment.DotNet.Concurrency;
using Experiment.DotNet.Routing;

var mode = args.Length > 0 ? args[0].ToLowerInvariant() : "help";
var remainingArgs = args.Length > 1 ? args[1..] : [];

switch (mode)
{
    case "auth":
        AuthApp.Run(remainingArgs);
        break;
    case "routing":
        RoutingApp.Run(remainingArgs);
        break;
    case "cancel":
        await CancelLabApp.RunAsync();
        break;
    case "threads":
        ThreadBasicsDemo.Run();
        break;
    case "interlocked":
        InterlockedDemo.Run();
        break;
    default:
        Console.WriteLine("""
            Usage: dotnet run -- <experiment>

            Available experiments:
              auth         ASP.NET Core cookie authentication & Identity controllers
              routing      ASP.NET Core middleware & endpoint routing order demo
              cancel       Interactive CancellationTokenSource lab
              threads      C# Thread basics, state, and callbacks
              interlocked  Interlocked.Increment snippet
            """);
        break;
}
