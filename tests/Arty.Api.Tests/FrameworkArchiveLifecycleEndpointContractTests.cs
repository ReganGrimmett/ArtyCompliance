namespace Arty.Api.Tests;

public sealed class FrameworkArchiveLifecycleEndpointContractTests
{
    [Fact]
    public void UnarchiveRoute_IsRegisteredWithFrameworkManage()
    {
        var source =
            Read(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        Assert.Contains(
            "\"/{frameworkId:guid}/unarchive\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "UnarchiveFrameworkAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Framework.Manage",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void UnarchiveContract_RequiresConcurrencyToken()
    {
        var source =
            Read(
                "shared/Arty.Contracts/Frameworks/FrameworkContracts.cs");

        Assert.Contains(
            "UnarchiveFrameworkRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid ExpectedConcurrencyToken",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ArchiveLifecycle_IsRestrictedToOwningOrganizationOrProvider()
    {
        var source =
            Read(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        var method =
            ExtractMethod(
                source,
                "ArchiveFrameworkAsync");

        Assert.Contains(
            "FrameworkLayers.OrganizationConfiguration",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "framework.OriginOrganizationId",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.ActorOrganizationId",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Forbid()",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "AuthoritativeFrameworkConflict",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"framework.archived\"",
            method,
            StringComparison.Ordinal);
    }

    [Fact]
    public void UnarchiveLifecycle_IsOwnedIdempotentAndAudited()
    {
        var source =
            Read(
                "apps/arty-api/Endpoints/FrameworksEndpoints.cs");

        var method =
            ExtractMethod(
                source,
                "UnarchiveFrameworkAsync");

        Assert.Contains(
            "FrameworkLayers.OrganizationConfiguration",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "framework.OriginOrganizationId",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Forbid()",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "if (!framework.IsArchived)",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "framework.IsArchived =",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"framework.unarchived\"",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "AuthoritativeFrameworkConflict",
            method,
            StringComparison.Ordinal);
    }

    private static string ExtractMethod(
        string source,
        string methodName)
    {
        var normalized =
            source
                .Replace(
                    "\r\n",
                    "\n",
                    StringComparison.Ordinal)
                .Replace(
                    '\r',
                    '\n');

        var methodSignature =
            $"\n        {methodName}(";

        var methodNameIndex =
            normalized.IndexOf(
                methodSignature,
                StringComparison.Ordinal);

        Assert.True(
            methodNameIndex >= 0,
            $"Method definition '{methodName}' was not found.");

        var start =
            normalized.LastIndexOf(
                "\n    private static",
                methodNameIndex,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0,
            $"Method declaration start for '{methodName}' was not found.");

        start +=
            1;

        var next =
            normalized.IndexOf(
                "\n    private static",
                methodNameIndex +
                    methodSignature.Length,
                StringComparison.Ordinal);

        return next < 0
            ? normalized[start..]
            : normalized[start..next];
    }
    private static string Read(
        string relativePath)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var solution =
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln");

            if (File.Exists(solution))
            {
                return File.ReadAllText(
                    Path.Combine(
                        directory.FullName,
                        relativePath.Replace(
                            '/',
                            Path.DirectorySeparatorChar)));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root was not found.");
    }
}