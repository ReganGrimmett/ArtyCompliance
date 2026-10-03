using System.Reflection;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Tests.Artimation;

public sealed class
    ArtimationScriptTestRunEndpointContractTests
{
    [Fact]
    public void Queue_request_cannot_mint_runner_success()
    {
        var type =
            typeof(
                Arty.Api.Endpoints
                    .ArtimationScriptTestRunEndpoints
                    .QueueTestRunRequest);

        var names =
            type.GetProperties(
                    BindingFlags.Public |
                    BindingFlags.Instance)
                .Select(
                    value =>
                        value.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.DoesNotContain(
            "Succeeded",
            names);

        Assert.DoesNotContain(
            "OutputManifestJson",
            names);

        Assert.DoesNotContain(
            "FailureCode",
            names);

        Assert.DoesNotContain(
            "RunnerInstanceId",
            names);

        Assert.DoesNotContain(
            "RunnerBuildSha256",
            names);
    }

    [Fact]
    public void Human_test_routes_require_script_test_permission()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationScriptTestRunEndpoints.cs");

        Assert.Contains(
            "ArtyPermissions.Artimation.Script.Test",
            source.Replace(
                "\r\n",
                "\n"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Runner_transport_is_not_exposed_by_test_run_endpoint()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationScriptTestRunEndpoints.cs");

        Assert.DoesNotContain(
            "ClaimNextAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "HeartbeatAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CompleteArtimationScriptTestRunCommand",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_maps_and_registers_script_test_runs()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ArtimationScriptTestRunTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MapArtimationScriptTestRunEndpoints",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "ArtyCompliance.sln")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            current.FullName
                        }
                        .Concat(segments)
                        .ToArray()));
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate repository root.");
    }
}