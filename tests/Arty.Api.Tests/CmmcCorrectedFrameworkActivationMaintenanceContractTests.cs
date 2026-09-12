namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcCorrectedFrameworkActivationMaintenanceContractTests
{
    [Fact]
    public void
        Trusted_maintenance_tenant_resolution_is_internal_and_authority_backed()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "TenantDbContextResolver.cs");

        Assert.Contains(
            "STEP238IGA_TRUSTED_TENANT_MAINTENANCE_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "internal async Task<TenantDbContext>",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_authorityResolver.ResolveExistingAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Maintenance_activation_uses_canonical_stage_activate_verify_pipeline()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CmmcCorrectedFrameworkActivationMaintenanceService.cs");

        Assert.Contains(
            "StageAllAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CmmcCorrectedFrameworkCandidateStager",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CmmcCorrectedFrameworkActivationService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuiltInCmmcFrameworkSynchronizationVerifier",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuiltInCmmcFrameworkCatalog",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"SystemProvisioning\"",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Maintenance_requires_reference_control_discussion_and_further_discussion()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CmmcCorrectedFrameworkActivationMaintenanceService.cs");

        Assert.Contains(
            "\"AC.L2-3.1.1\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CurrentDiscussionPresent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CurrentFurtherDiscussionPresent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"ActivatedOfficialSource\"",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Startup_commands_separate_read_only_inspection_from_explicit_activation()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--inspect-cmmc-corrected-frameworks",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "--activate-cmmc-corrected-frameworks",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "InspectAllAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ActivateAllAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CMMC_SOURCE_INSPECTION_COMPLETE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CMMC_SOURCE_ACTIVATION_COMPLETE",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Activation_maintenance_does_not_migrate_existing_assessments()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CmmcCorrectedFrameworkActivationMaintenanceService.cs");

        Assert.DoesNotContain(
            "CmmcAssessmentFrameworkMigrationService",
            source,
            StringComparison.Ordinal);

        /*
         * Assignment is forbidden here because activation must not
         * repoint existing Assessments. Equality comparisons used by
         * read-only inspection remain valid.
         */
        Assert.DoesNotMatch(
            @"FrameworkVersionId\s*=(?!=)",
            source);
    }

    [Fact]
    public void
        Read_only_maintenance_authority_resolution_never_bootstraps()
    {
        var authoritySource =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "Authority",
                "OrganizationDataAuthorityResolver.cs");

        var methodStart =
            authoritySource.IndexOf(
                "ResolveExistingAsync(",
                StringComparison.Ordinal);

        var methodEnd =
            authoritySource.IndexOf(
                "private async Task<OrganizationAuthorityState>",
                methodStart,
                StringComparison.Ordinal);

        Assert.True(
            methodStart >= 0);

        Assert.True(
            methodEnd > methodStart);

        var method =
            authoritySource.Substring(
                methodStart,
                methodEnd -
                    methodStart);

        Assert.Contains(
            "authority.state_missing",
            method,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "BootstrapLegacyAuthorityAsync",
            method,
            StringComparison.Ordinal);

        var tenantResolverSource =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "TenantDbContextResolver.cs");

        var maintenanceStart =
            tenantResolverSource.IndexOf(
                "CreateForTrustedMaintenanceAsync(",
                StringComparison.Ordinal);

        var maintenanceEnd =
            tenantResolverSource.IndexOf(
                "private async Task<string>",
                maintenanceStart,
                StringComparison.Ordinal);

        Assert.True(
            maintenanceStart >= 0);

        Assert.True(
            maintenanceEnd > maintenanceStart);

        var maintenance =
            tenantResolverSource.Substring(
                maintenanceStart,
                maintenanceEnd -
                    maintenanceStart);

        Assert.Contains(
            "_authorityResolver.ResolveExistingAsync",
            maintenance,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "_authorityResolver.ResolveAsync",
            maintenance,
            StringComparison.Ordinal);
    }


    [Fact]
    public void
        Candidate_staging_is_separate_from_activation()
    {
        var maintenance =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CmmcCorrectedFrameworkActivationMaintenanceService.cs");

        var stageStart =
            maintenance.IndexOf(
                "StageAllAsync(",
                StringComparison.Ordinal);

        var activateStart =
            maintenance.IndexOf(
                "ActivateAllAsync(",
                StringComparison.Ordinal);

        Assert.True(
            stageStart >= 0);

        Assert.True(
            activateStart > stageStart);

        var stage =
            maintenance.Substring(
                stageStart,
                activateStart -
                    stageStart);

        Assert.Contains(
            "CmmcCorrectedFrameworkCandidateStager",
            stage,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CmmcCorrectedFrameworkActivationService",
            stage,
            StringComparison.Ordinal);

        Assert.DoesNotMatch(
            @"CurrentPublishedVersionId\s*=(?!=)",
            stage);

        var program =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--stage-cmmc-corrected-frameworks",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "StageAllAsync",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "CMMC_SOURCE_STAGE_COMPLETE",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !File.Exists(
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln"))
        )
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(
            directory);

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    directory!.FullName
                }
                .Concat(parts)
                .ToArray()));
    }
}