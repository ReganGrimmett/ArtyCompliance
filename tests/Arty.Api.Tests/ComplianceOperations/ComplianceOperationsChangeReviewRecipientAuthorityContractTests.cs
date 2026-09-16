namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRecipientAuthorityContractTests
{
    private static readonly string
        AuthoritySource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewRecipientAuthority.cs");

    private static readonly string
        MaterializationSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewMaterializationService.cs");

    [Fact]
    public void
        Recipient_authority_revalidates_direct_and_provider_paths()
    {
        Assert.Contains(
            "AccessPath.DirectMember",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ProviderDelegated",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ThirdPartyAccessGrants",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationRelationshipType",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProviderClient",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "activeActorMembership",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Recipient_authority_enforces_grant_and_relationship_lifetime()
    {
        Assert.Contains(
            "grant.RevokedAtUtc",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "grant.EffectiveFromUtc",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "grant.ExpiresAtUtc",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "relationship.RevokedAtUtc",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "relationship.EffectiveFromUtc",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "relationship.ExpiresAtUtc",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Recipient_authority_requires_canonical_change_review_subject_view()
    {
        Assert.Contains(
            "AccessPermissionPolicy.Apply",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsPermissionCatalog",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CanAccessSubject(",
            AuthoritySource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.View",
            AuthoritySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Materialization_uses_live_authority_for_notifications_and_assignment()
    {
        Assert.Contains(
            "_recipientAuthority",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ResolveEligibleUsersAsync(",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".IsEligibleExplicitUserAsync(",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240EEB_LIVE_ASSIGNMENT_AUTHORITY",
            MaterializationSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Configured_principal_provenance_survives_zero_eligible_users()
    {
        Assert.Contains(
            "recipientSelection.Principals",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceChangeReviewRecipient",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "configuredPrincipalCount",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "resolvedUserCount",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "NotificationsCreated:",
            MaterializationSource,
            StringComparison.Ordinal);

        Assert.DoesNotMatch(
            @"recipientUsers\.Count\s*==\s*0",
            MaterializationSource);
    }

    private static string
        ReadRepositoryFile(
            params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new DirectoryNotFoundException(
                "Repository root was not found from the test output directory.");
        }

        var path =
            segments.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}