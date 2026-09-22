using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraSourceSyncLiveValidationContractTests
{
    [Fact]
    public void Live_validator_uses_canonical_authority_and_real_dispatcher()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            ".OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".CreateForTrustedMaintenanceAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceSyncDispatcherTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceKeys.Entra",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSyncModes.Manual",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "14d853e3-82a8-4532-b1e9-e2d68e88f0de",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "c824c56a-77bb-4cb8-a4f1-0410c9a540b0",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ARTY_COMPLIANCE_COLLECTOR_CLIENT_SECRET",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "client_secret",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Live_validator_verifies_persisted_runs_health_bindings_and_canonical_rows()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "entraRule.ConnectionId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "entraRule.ConnectionVersionId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceSyncRun",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceHealth",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceBinding",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ComplianceOperationsSourceObjectKinds\s*\.User",
            source);

        Assert.Matches(
            @"ComplianceOperationsSourceObjectKinds\s*\.Group",
            source);

        Assert.Matches(
            @"ComplianceOperationsSourceObjectKinds\s*\.PrivilegedAssignment",
            source);

        Assert.Contains(
            ".Set<ComplianceUser>()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Set<ComplianceGroup>()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Set<CompliancePrivilegedAssignment>()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.entra.live.canonical_reference_invalid",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.entra.live.user_inventory_empty",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_fail_closed_maintenance_command()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceEntraSourceSyncLiveValidationMaintenanceService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "--validate-compliance-entra-source-sync-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_SYNC_LIVE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_SYNC_LIVE_COMPLETE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "states.Count == 0",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "passed != states.Count",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Configuration_inspector_is_read_only_and_uses_production_connection_resolver()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "InspectAllAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ArtimationConnections",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ArtimationConnectionVersions",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftRuntimeRules",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".MicrosoftGraphServiceType",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "await _connections",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ResolveAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CredentialReferencePresent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CredentialReferenceOpaque",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Configuration_inspector_reports_control_plane_entra_identity()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            ".Organizations",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OrganizationIdentityProviders",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"IdentityProviderType\s*\.MicrosoftEntra",
            source);

        Assert.Contains(
            "EnabledEntraExternalTenantIds",
            source,
            StringComparison.Ordinal);

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "organizationName={state.OrganizationName}",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "organizationSlug={state.OrganizationSlug}",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "entraExternalTenantIds={string.Join",
            program,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_read_only_configuration_inspection_command()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--inspect-compliance-entra-source-sync-live-config",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_SYNC_CONFIG|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_SYNC_CONFIG_CANDIDATE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "await inspector.InspectAllAsync()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Provisioning_uses_canonical_transactional_write_paths()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "ArtimationConnectionTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateArtimationConnectionCommand",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PublishArtimationConnectionVersionCommand",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSettingsTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SaveSectionAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BeginTransactionAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CommitAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollbackAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "await _connections.ResolveAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Provisioning_matches_authoritative_entra_identity_and_is_not_target_hardcoded()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "LoadAuthoritativeOrganizationsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OrganizationIdentityProviders",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"IdentityProviderType\s*\.MicrosoftEntra",
            source);

        Assert.Contains(
            "target_not_found",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "target_ambiguous",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "b3b012b0-2d69-4093-8862-cce1cd6744c2",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "14d853e3-82a8-4532-b1e9-e2d68e88f0de",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "c824c56a-77bb-4cb8-a4f1-0410c9a540b0",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Provisioning_requires_attributed_active_direct_member_operator()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "ResolveProvisioningOperatorUserIdAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OrganizationMemberships",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.User.IsActive",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"DirectMember\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "operator_not_member",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "operator_missing",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "operator_ambiguous",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_provisioning_command_is_environment_driven_and_does_not_print_credential_reference()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--provision-compliance-entra-source-sync-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_ENTRA_TENANT_ID",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_ENTRA_CLIENT_ID",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_ENTRA_CREDENTIAL_REFERENCE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_OPERATOR_USER_ID",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_SYNC_PROVISIONED|",
            source,
            StringComparison.Ordinal);

        var outputLine =
            source
                .Split('\n')
                .Single(
                    value =>
                        value.Contains(
                            "COMPLIANCE_ENTRA_SOURCE_SYNC_PROVISIONED|",
                            StringComparison.Ordinal));

        Assert.DoesNotContain(
            "CredentialReference",
            outputLine,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Operator_inspector_is_read_only_and_uses_canonical_target_mapping()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "InspectProvisioningOperatorsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "await InspectAllAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OrganizationMemberships",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".UserExternalIdentities",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MatchingEntraIdentity",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "target_not_found",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "target_ambiguous",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_read_only_operator_candidate_command()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--inspect-compliance-entra-live-operator-candidates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_OPERATOR_INSPECTION|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_OPERATOR_CANDIDATE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_OPERATOR_INSPECTION_COMPLETE",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "InspectProvisioningOperatorsAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Capability_limitation_is_durable_on_sync_run()
    {
        var entities =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryEntities.cs");

        var contracts =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionContracts.cs");

        var ingestion =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.cs");

        var model =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryModelConfiguration.cs");

        Assert.Contains(
            "public string? CapabilityLimitationCode { get; set; }",
            entities,
            StringComparison.Ordinal);

        Assert.Contains(
            "string? CapabilityLimitationCode = null",
            contracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "run.CapabilityLimitationCode",
            ingestion,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.CapabilityLimitationCode",
            model,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Microsoft_completion_persists_collector_capability_limitation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftInventoryOrchestratorTenantService.cs");

        Assert.Contains(
            "CapabilityLimitationCode:",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "collection.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "collection.SnapshotAuthoritative",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Microsoft_successful_replay_returns_persisted_capability_limitation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceMicrosoftInventoryOrchestratorTenantService.cs");

        Assert.Contains(
            "existing.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "raced.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);
    }
    [Fact]
    public void Source_operations_surface_persisted_capability_limitations()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsSourceOperationsTenantService.cs");

        Assert.Contains(
            "string? CapabilityLimitationCode = null",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IReadOnlyList<string>? CapabilityLimitationCodes = null",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "result.Users.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "result.Groups.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "result.PrivilegedAccess.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "successfulScopeKeys",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.ConnectionVersionId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);
    }
    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var root =
            RepositoryRoot();

        var path =
            parts.Aggregate(
                root,
                Path.Combine);

        return File.ReadAllText(
            path);
    }

    private static string RepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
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