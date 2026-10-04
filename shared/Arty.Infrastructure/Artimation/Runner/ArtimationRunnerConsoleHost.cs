using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Arty.Infrastructure.Artimation.Runner;

/// <summary>Closed entry composition until the reviewed production Entra provider and durable selector store are installed.</summary>
public static class ArtimationRunnerConsoleHost
{
    public static async Task<int> RunAsync(string[] args, string runnerType, Assembly assembly,
        IArtimationNativeAttemptExecutorFactory executors, IArtimationRunnerAccessTokenProvider tokens)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine("Usage: runner --config <local configuration file>");
            return 0;
        }
        using var stop = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, value) => { value.Cancel = true; stop.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            if (args.Length != 2 || args[0] != "--config") throw Error("configuration_invalid");
            await using var file = new FileStream(args[1], FileMode.Open, FileAccess.Read, FileShare.Read);
            using var content = new StreamContent(file);
            var bytes = await ArtimationRunnerHttpTransport.ReadBoundedAsync(content, 65536, stop.Token);
            var options = JsonSerializer.Deserialize<ArtimationRunnerHostOptions>(bytes,
                new JsonSerializerOptions(JsonSerializerDefaults.Web) { MaxDepth = 16 })?.Validate() ?? throw Error("configuration_invalid");
            if (options.RunnerType != runnerType) throw Error("configuration_invalid");
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            await using var binary = File.OpenRead(assembly.Location);
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(binary, stop.Token)).ToLowerInvariant();
            if (version != options.ApplicationVersion || actualHash != options.BuildSha256) throw Error("local_build_mismatch");
            // Both actual entrypoints pass the unavailable singleton. Synthetic providers are only injected by tests.
            using var transport = new ArtimationRunnerHttpTransport(options, tokens);
            options.RequireRegistration(await transport.SelfAsync(stop.Token));
            _ = executors; // Reviewed native factory is available to the next durable claim-loop composition.
            // Do not start a claim loop without persistent selector/restart phase rules.
            throw Error("durable_claim_store_unavailable");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 0; }
        catch (ArtimationRunnerHostException exception) { Console.Error.WriteLine(exception.Code); return 12; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { Console.Error.WriteLine("artimation.runner.host.configuration_invalid"); return 12; }
        finally { Console.CancelKeyPress -= handler; }
    }
    private static ArtimationRunnerHostException Error(string suffix) => new("artimation.runner.host." + suffix);
}