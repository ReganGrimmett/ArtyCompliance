namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptEndpointContractTests
{
    [Fact]
    public void Script_routes_use_target_boundary_and_permissions()
    {
        var source = ReadEndpoint();

        Assert.Contains(
            "STEP241EB2_CANONICAL_SCRIPT_TARGET_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            source,
            StringComparison.Ordinal);

        foreach (var permission in new[]
        {
            "Script.View",
            "Script.Create",
            "Script.Edit",
            "Script.Validate",
            "Script.Publish",
            "Script.Retire"
        })
        {
            Assert.Contains(
                permission,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Client_requests_do_not_accept_authority_fields()
    {
        var source = ReadEndpoint();

        foreach (var record in new[]
        {
            "CreateScriptRequest",
            "SaveDraftRequest",
            "ConcurrencyRequest",
            "PublishRequest"
        })
        {
            var start =
                source.IndexOf(
                    "record " + record,
                    StringComparison.Ordinal);

            Assert.True(start >= 0);

            var end =
                source.IndexOf(
                    ");",
                    start,
                    StringComparison.Ordinal);

            Assert.True(end > start);

            var body =
                source.Substring(
                    start,
                    end - start);

            Assert.DoesNotContain(
                "Actor",
                body,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                "TargetOrganizationId",
                body,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                "Permissions",
                body,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Authoring_api_has_no_remote_shell_or_test_seal_route()
    {
        var source = ReadEndpoint();

        Assert.DoesNotContain(
            "/execute",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "RecordTestSnapshotAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ProcessStartInfo",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_maps_script_endpoint_and_protector()
    {
        var program =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "MapArtimationScriptEndpoints",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "IArtimationScriptContentProtector",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadEndpoint()
    {
        return ReadRepoFile(
            "apps",
            "arty-api",
            "Endpoints",
            "ArtimationScriptEndpoints.cs");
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

            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate repository root.");
    }
}