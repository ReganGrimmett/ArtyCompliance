namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPowerShellRuntimeWiringContractTests
{
    [Fact]
    public void Workflow_admission_uses_server_owned_runtime_binder()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationWorkflowExecutionTenantService.cs");

        Assert.Contains(
            "ArtimationPowerShellRuntimeBinder",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".BindAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"script.powershell\"",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_runtime_source_and_binder()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "IArtimationPublishedScriptRuntimeSourceResolver",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtimationPowerShellRuntimeBinder",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Script_source_runtime_method_is_not_exposed_as_endpoint()
    {
        var service =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationScriptTenantService.cs");

        var endpoint =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationScriptEndpoints.cs");

        Assert.Contains(
            "GetPublishedExecutionSourceAsync",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "GetPublishedExecutionSourceAsync",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Powershell_action_remains_publication_disabled()
    {
        var source =
            ReadRepoFile(
                "shared",
                "Arty.Application",
                "Artimation",
                "Workflow",
                "ArtimationWorkflowActionCatalog.cs");

        Assert.Contains(
            "Step 241E governed PowerShell sandbox is not yet validated.",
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