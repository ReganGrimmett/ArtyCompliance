using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkDeletionPolicyTests
{
    [Fact]
    public void Validate_AllowsUnusedOrganizationFramework()
    {
        var ownerOrganizationId = Guid.NewGuid();
        var framework =
            CreateFramework(ownerOrganizationId);

        var result =
            FrameworkDeletionPolicy.Validate(
                framework,
                Array.Empty<FrameworkVersion>(),
                ownerOrganizationId,
                framework.ConcurrencyToken);

        Assert.Null(result);
    }

    [Fact]
    public void Validate_AllowsDraftOnlyHistory()
    {
        var ownerOrganizationId = Guid.NewGuid();
        var framework =
            CreateFramework(ownerOrganizationId);

        var result =
            FrameworkDeletionPolicy.Validate(
                framework,
                new[]
                {
                    CreateVersion(
                        framework.Id,
                        FrameworkVersionStatuses.Draft)
                },
                ownerOrganizationId,
                framework.ConcurrencyToken);

        Assert.Null(result);
    }

    [Fact]
    public void Validate_RejectsAuthoritativeFramework()
    {
        var ownerOrganizationId = Guid.NewGuid();
        var framework =
            CreateFramework(ownerOrganizationId);

        framework.Layer =
            "Authoritative";

        var result =
            FrameworkDeletionPolicy.Validate(
                framework,
                Array.Empty<FrameworkVersion>(),
                ownerOrganizationId,
                framework.ConcurrencyToken);

        Assert.NotNull(result);
        Assert.Contains(
            "organization-configured",
            result,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_RejectsDifferentAuthoringOrganization()
    {
        var framework =
            CreateFramework(Guid.NewGuid());

        var result =
            FrameworkDeletionPolicy.Validate(
                framework,
                Array.Empty<FrameworkVersion>(),
                Guid.NewGuid(),
                framework.ConcurrencyToken);

        Assert.NotNull(result);
        Assert.Contains(
            "authored",
            result,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_RejectsPublishedOrArchivedHistory()
    {
        var ownerOrganizationId = Guid.NewGuid();
        var framework =
            CreateFramework(ownerOrganizationId);

        framework.CurrentPublishedVersionId =
            Guid.NewGuid();

        var publishedResult =
            FrameworkDeletionPolicy.Validate(
                framework,
                Array.Empty<FrameworkVersion>(),
                ownerOrganizationId,
                framework.ConcurrencyToken);

        Assert.NotNull(publishedResult);

        framework.CurrentPublishedVersionId =
            null;

        var archivedResult =
            FrameworkDeletionPolicy.Validate(
                framework,
                new[]
                {
                    CreateVersion(
                        framework.Id,
                        FrameworkVersionStatuses.Archived)
                },
                ownerOrganizationId,
                framework.ConcurrencyToken);

        Assert.NotNull(archivedResult);
        Assert.Contains(
            "history",
            archivedResult,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_RejectsStaleConcurrencyToken()
    {
        var ownerOrganizationId = Guid.NewGuid();
        var framework =
            CreateFramework(ownerOrganizationId);

        var result =
            FrameworkDeletionPolicy.Validate(
                framework,
                Array.Empty<FrameworkVersion>(),
                ownerOrganizationId,
                Guid.NewGuid());

        Assert.NotNull(result);
        Assert.Contains(
            "changed",
            result,
            StringComparison.OrdinalIgnoreCase);
    }

    private static FrameworkDefinition CreateFramework(
        Guid ownerOrganizationId)
    {
        return new FrameworkDefinition
        {
            Id = Guid.NewGuid(),
            Code = "TEST",
            Name = "Test Framework",
            Layer =
                FrameworkLayers.OrganizationConfiguration,
            OriginOrganizationId =
                ownerOrganizationId,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static FrameworkVersion CreateVersion(
        Guid frameworkId,
        string status)
    {
        return new FrameworkVersion
        {
            Id = Guid.NewGuid(),
            FrameworkId = frameworkId,
            VersionLabel = "v1",
            Revision = "1",
            Status = status,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }
}