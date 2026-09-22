namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraDeepIntegrityLiveValidationContractTests
{
    [Fact]
    public void Validator_is_strictly_read_only_and_uses_trusted_tenant_resolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraDeepIntegrityLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AsNoTracking()",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveChanges",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".MigrateAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CollectAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceMicrosoftGraphClient",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_requires_correlated_three_scope_manual_run_group()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraDeepIntegrityLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "\":users\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\":groups\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\":privileged\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSyncModes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Manual",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "group.Runs.Length == 3",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_checks_v2_cursor_and_authoritative_user_observation_flags()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraDeepIntegrityLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "MicrosoftGraphUsersDeltaLinkV2",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CursorFingerprint",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SignInActivityObserved",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ServiceAccountSignalsObserved",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ServiceAccountSignals.Count > 0",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CandidateSignalsJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ServiceAccountSignalKeys",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CompliancePrivilegedAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"privileged-assignment\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "currentPrivilegedUserIdSet",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_distinguishes_historical_null_limitation_from_persisted_pim_limitation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraDeepIntegrityLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "compliance.entra.pim.license_required",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "capabilityPersistenceObserved",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "capabilityBackfillRequired",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "string.IsNullOrWhiteSpace",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_safe_deep_integrity_command_without_cursor_or_secret_output()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--validate-compliance-entra-deep-integrity-read-only",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_DEEP_INTEGRITY|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "databaseChanged=false",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "graphCalled=false",
            source,
            StringComparison.Ordinal);

        var commandStart =
            source.IndexOf(
                "--validate-compliance-entra-deep-integrity-read-only",
                StringComparison.Ordinal);

        var commandEnd =
            source.IndexOf(
                "--validate-compliance-entra-capability-persistence-live",
                commandStart,
                StringComparison.Ordinal);

        Assert.True(
            commandStart >= 0 &&
            commandEnd > commandStart);

        var commandSection =
            source[
                commandStart..
                commandEnd];

        Assert.DoesNotContain(
            "CursorValue",
            commandSection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ARTY_COMPLIANCE_COLLECTOR_CLIENT_SECRET",
            commandSection,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")) ||
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        ".git")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}