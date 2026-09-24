using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;


namespace Arty.Api.Tests.ComplianceOperations;


public sealed class ComplianceOperationsSourceDetailPresentationTests
{
    [Fact]
    public async Task Presentation_joins_health_by_target_source_and_authority()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var otherTarget =
            Guid.NewGuid();

        var lastSuccess =
            new DateTime(
                2026,
                9,
                23,
                20,
                0,
                0,
                DateTimeKind.Utc);

        db.AddRange(
            new ComplianceSourceHealth
            {
                TargetOrganizationId =
                    target,

                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                SourceAuthorityKey =
                    "tenant-a",

                Status =
                    ComplianceOperationsSourceHealthStatuses.Healthy,

                LastSuccessfulSyncAtUtc =
                    lastSuccess,

                UpdatedAtUtc =
                    lastSuccess
            },
            new ComplianceSourceHealth
            {
                TargetOrganizationId =
                    target,

                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                SourceAuthorityKey =
                    "tenant-b",

                Status =
                    ComplianceOperationsSourceHealthStatuses.Failed,

                LastSuccessfulSyncAtUtc =
                    lastSuccess.AddDays(-1),

                UpdatedAtUtc =
                    lastSuccess.AddMinutes(1)
            },
            new ComplianceSourceHealth
            {
                TargetOrganizationId =
                    otherTarget,

                SourceKey =
                    ComplianceOperationsSourceKeys.Entra,

                SourceAuthorityKey =
                    "tenant-a",

                Status =
                    ComplianceOperationsSourceHealthStatuses.Failed,

                UpdatedAtUtc =
                    lastSuccess.AddMinutes(2)
            });

        await db.SaveChangesAsync();

        var authority =
            new ComplianceOperationsSourceAuthority(
                ComplianceOperationsSourceKeys.Entra,
                "tenant-a");

        var hidden =
            await ComplianceOperationsSourceDetailProjection
                .LoadHealthAsync(
                    db,
                    target,
                    [authority],
                    false);

        Assert.Empty(
            hidden);

        var visible =
            await ComplianceOperationsSourceDetailProjection
                .LoadHealthAsync(
                    db,
                    target,
                    [authority],
                    true);

        var presentation =
            ComplianceOperationsSourceDetailProjection
                .Create(
                    authority.SourceKey,
                    authority.SourceAuthorityKey,
                    "Ada Lovelace",
                    ComplianceOperationsSourceObjectKinds.User,
                    ComplianceOperationsSourceBindingStates.Bound,
                    lastSuccess.AddMinutes(3),
                    true,
                    visible);

        Assert.True(
            presentation.HealthVisible);

        Assert.Equal(
            "Ada Lovelace",
            presentation.SourceObjectName);

        Assert.Equal(
            "User",
            presentation.ObjectType);

        Assert.Equal(
            lastSuccess,
            presentation.LastSuccessfulSyncAtUtc);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses.Healthy,
            presentation.SourceStatus);

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.Bound,
            presentation.Relationship);
    }


    [Fact]
    public async Task Presentation_marks_source_health_restricted_when_not_authorized()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var authority =
            new ComplianceOperationsSourceAuthority(
                ComplianceOperationsSourceKeys.Entra,
                "tenant-a");

        var health =
            await ComplianceOperationsSourceDetailProjection
                .LoadHealthAsync(
                    db,
                    target,
                    [authority],
                    false);

        var presentation =
            ComplianceOperationsSourceDetailProjection
                .Create(
                    authority.SourceKey,
                    authority.SourceAuthorityKey,
                    "Security Group",
                    ComplianceOperationsSourceObjectKinds.Group,
                    ComplianceOperationsSourceBindingStates.Bound,
                    DateTime.UtcNow,
                    false,
                    health);

        Assert.False(
            presentation.HealthVisible);

        Assert.Null(
            presentation.LastSuccessfulSyncAtUtc);

        Assert.Null(
            presentation.SourceStatus);
    }


    [Fact]
    public void Restricted_technical_values_fail_closed()
    {
        const string payload =
            """{"displayName":"DEVICE01"}""";

        Assert.Null(
            ComplianceOperationsSourceDetailProjection
                .RestrictedTechnical(
                    false,
                    payload));

        Assert.Equal(
            payload,
            ComplianceOperationsSourceDetailProjection
                .RestrictedTechnical(
                    true,
                    payload));
    }


    [Theory]
    [InlineData(
        ComplianceOperationsSourceObjectKinds.GroupMembership,
        "Group Membership",
        "Finance membership",
        "Membership")]
    [InlineData(
        ComplianceOperationsSourceObjectKinds.GroupOwner,
        "Group Owner",
        "Finance owner relationship",
        "Ownership")]
    [InlineData(
        ComplianceOperationsSourceObjectKinds.SharePointAccess,
        "SharePoint Access",
        "Finance SharePoint access",
        "SharePoint Access")]
    public void Related_object_presentation_is_human_readable(
        string objectKind,
        string expectedType,
        string expectedName,
        string expectedRelationship)
    {
        Assert.Equal(
            expectedType,
            ComplianceOperationsSourceDetailProjection
                .ObjectTypeLabel(
                    objectKind));

        Assert.Equal(
            expectedName,
            ComplianceOperationsSourceDetailProjection
                .SourceObjectName(
                    "Finance",
                    objectKind));

        Assert.Equal(
            expectedRelationship,
            ComplianceOperationsSourceDetailProjection
                .RelationshipLabel(
                    objectKind,
                    ComplianceOperationsSourceBindingStates.Bound));
    }


    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240obr32eb-source-details-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}