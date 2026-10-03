using Arty.Application.Artimation;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptPermissionLifecycleTests
{
    [Fact]
    public void Author_bundle_can_create_edit_validate_and_test_without_publish()
    {
        var author =
            Assert.Single(
                ArtimationPermissionCatalog.Bundles,
                value =>
                    value.StableKey ==
                        "author");

        Assert.Contains(
            P.Script.Create,
            author.Permissions);

        Assert.Contains(
            P.Script.Edit,
            author.Permissions);

        Assert.Contains(
            P.Script.Validate,
            author.Permissions);

        Assert.Contains(
            P.Script.Test,
            author.Permissions);

        Assert.DoesNotContain(
            P.Script.Publish,
            author.Permissions);

        Assert.DoesNotContain(
            P.Script.Retire,
            author.Permissions);
    }

    [Fact]
    public void Publisher_bundle_can_validate_test_publish_and_retire()
    {
        var publisher =
            Assert.Single(
                ArtimationPermissionCatalog.Bundles,
                value =>
                    value.StableKey ==
                        "publisher");

        Assert.Contains(
            P.Script.Validate,
            publisher.Permissions);

        Assert.Contains(
            P.Script.Test,
            publisher.Permissions);

        Assert.Contains(
            P.Script.Publish,
            publisher.Permissions);

        Assert.Contains(
            P.Script.Retire,
            publisher.Permissions);
    }

    [Fact]
    public void Permission_migration_adds_lifecycle_permissions_without_role_backfill()
    {
        var migration =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Migrations",
                "20261003130000_Step241EScriptLifecyclePermissions.cs");

        foreach (var permission in new[]
        {
            "artimation.script.create",
            "artimation.script.validate",
            "artimation.script.test",
            "artimation.script.publish",
            "artimation.script.retire"
        })
        {
            Assert.Contains(
                permission,
                migration,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "INSERT INTO permissions",
            migration,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "INSERT INTO role_permissions",
            migration,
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

            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Could not locate repository root.");
    }
}