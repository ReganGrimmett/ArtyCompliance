namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewLifecycleContractTests
{
    private static readonly string
        LifecycleSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewLifecycleService.cs");

    private static readonly string
        EndpointSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsScheduledReviewEndpoints.cs");

    private static readonly string
        EntitySource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewEntities.cs");

    [Fact]
    public void
        Disposition_contract_is_approved_or_exception_only()
    {
        Assert.Contains(
            "public const string Exception = \"Exception\";",
            EntitySource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "public const string Rejected = \"Rejected\";",
            EntitySource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "public const string NotApplicable = \"NotApplicable\";",
            EntitySource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Lifecycle_enforces_subject_certification()
    {
        Assert.Contains(
            "ComplianceOperationsPermissionCatalog",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CanAccessSubject(",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.Execute",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.BulkApprove",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.Attest",
            LifecycleSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Attestation_persists_snapshot_and_sha256_fingerprint()
    {
        Assert.Contains(
            "AttestationSnapshotSchemaVersion",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AttestationSnapshotFingerprint",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "SHA256.HashData",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsScheduledReviewStatuses",
            LifecycleSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Endpoint_authorization_precedes_tenant_resolution()
    {
        var authorization =
            EndpointSource.IndexOf(
                "accessService.RequireAsync(",
                StringComparison.Ordinal);

        var tenantResolution =
            EndpointSource.IndexOf(
                "resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            authorization >= 0);

        Assert.True(
            tenantResolution >
            authorization);

        Assert.Contains(
            "VerifiedCurrentSecurityContext",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Exception_remediation_reuses_canonical_work_kinds()
    {
        Assert.Contains(
            "ComplianceOperationsLinkedWorkKinds.Task",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsLinkedWorkKinds.Finding",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsLinkedWorkKinds.Poam",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            LifecycleSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            LifecycleSource,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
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
            parts.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}