using System;
using System.IO;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceEntraLiveQueryShapeContractTests
{
    [Fact]
    public void Privileged_base_fallback_joins_live_supported_Graph_sources()
    {
        var source =
            ReadCollector();

        Assert.Contains(
            "\"/v1.0/roleManagement/directory/roleAssignments?$expand=principal\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/v1.0/roleManagement/directory/roleDefinitions?$select=id,displayName,templateId\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "LoadBaseRoleDefinitionsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BaseRoleDefinitionSnapshot",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "roleDefinitionLoader",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "role_definition_not_found",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "/v1.0/roleManagement/directory/roleAssignments?$select=id,principalId,roleDefinitionId,directoryScopeId,appScopeId",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadCollector()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceEntraCollectors.cs");

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root containing ComplianceEntraCollectors.cs could not be located.");
    }
}