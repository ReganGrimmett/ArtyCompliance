using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationConnectionSourceAdmissionTests
{
    [Fact]
    public async Task Selection_and_configuration_validation_are_redacted_target_scoped_and_write_nothing()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        await using (var control = f.OpenControl())
        {
            var foreignSource = Guid.NewGuid();
            control.ApplicationUserSyncSources.Add(new()
            {
                Id = foreignSource, TargetOrganizationId = f.ForeignTarget, IdentityProviderId = Guid.NewGuid(),
                EnterpriseApplicationId = Guid.NewGuid(), CurrentVersionNumber = 1,
                CreatedAtUtc = ArtimationApprovedSourceFixture.SeedUtc, UpdatedAtUtc = ArtimationApprovedSourceFixture.SeedUtc
            });
            var version = f.NewSourceVersion(foreignSource, Guid.NewGuid(), 1);
            version.TargetOrganizationId = f.ForeignTarget;
            version.ApplicationName = "foreign-application-sentinel";
            control.ApplicationUserSyncSourceVersions.Add(version);
            await control.SaveChangesAsync();
        }
        var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        var versions = await f.Db.ArtimationConnectionVersions.CountAsync();
        var token = f.Destination.ConcurrencyToken;
        var sources = await f.Admissions.ListSourcesAsync(f.Db, f.Target, f.ProviderActor);
        var option = Assert.Single(sources.Items);
        Assert.Equal(1, sources.TotalCount);
        Assert.Equal(f.SourceId, option.SourceId);
        Assert.Equal(f.SourceVersionId, option.SourceVersionId);
        Assert.Equal(f.DirectoryTenant, option.DirectoryTenantId);
        var validation = await f.Admissions.ValidateSourceAsync(f.Db, f.Target, f.Destination.Id,
            f.SourceId, f.SourceVersionId, f.ProviderActor);
        Assert.True(validation.ConfigurationValid);
        Assert.Equal("ConnectivityNotTested", validation.ConnectivityStatus);
        Assert.True(ArtimationGovernanceRules.IsSha256(validation.Fingerprint));
        var approved = await f.Authority.RequireSourceAsync(f.Db, f.Target, f.SourceId, f.SourceVersionId, f.Destination.Id);
        Assert.Equal(ArtimationFingerprint.ComputeConnection("microsoft.graph", approved.ToDraft()), validation.Fingerprint);
        var json = JsonSerializer.Serialize(new { sources, validation });
        Assert.DoesNotContain("secretref:", json);
        Assert.DoesNotContain("CredentialReference", json);
        Assert.DoesNotContain("MetadataJson", json);
        Assert.DoesNotContain("approved-metadata-sentinel", json);
        Assert.DoesNotContain("foreign-application-sentinel", json);
        Assert.DoesNotContain(f.Client.ToString(), json);
        Assert.Equal(audits, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.Equal(versions, await f.Db.ArtimationConnectionVersions.CountAsync());
        Assert.Equal(token, (await f.Connections().GetAsync(f.Target, f.Destination.Id, f.ProviderActor)).ConcurrencyToken);
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Publication_uses_exact_approved_anchor_preserves_policy_and_pins_provider_audit()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var validation = await f.Admissions.ValidateSourceAsync(f.Db, f.Target, f.Destination.Id,
            f.SourceId, f.SourceVersionId, f.ProviderActor);
        var published = await f.PublishAsync();
        Assert.Equal(validation.Fingerprint, published.Fingerprint);
        await using var restarted = f.Open();
        var runtime = await f.Authority.RequireAsync(restarted, f.Target, f.Destination.Id,
            published.ConnectionVersionId, published.Fingerprint);
        var admission = Assert.IsType<ArtimationConnectionSourceAdmission>(runtime.SourceAdmission);
        Assert.Equal(f.SourceId, admission.SourceId);
        Assert.Equal(f.SourceVersionId, admission.SourceVersionId);
        Assert.Equal(f.SourceToken, admission.SourceConcurrencyToken);
        Assert.Equal(f.EnterpriseApplication, admission.EnterpriseApplicationId);
        Assert.Equal(f.Client, admission.ClientId);
        Assert.NotEqual(admission.EnterpriseApplicationId, admission.ClientId);
        Assert.Equal(f.IdentityProvider, admission.IdentityProviderId);
        Assert.Equal(f.Anchor.Id, admission.SourceConnectionId);
        Assert.Equal(f.AnchorVersion.ConnectionVersionId, admission.SourceConnectionVersionId);
        Assert.Equal(f.AnchorVersion.Fingerprint, admission.SourceConnectionFingerprint);
        var normalized = ArtimationGovernanceRules.NormalizeConnectionDraft("microsoft.graph", f.AnchorDraft);
        Assert.Equal(normalized.CredentialReference, runtime.Draft.CredentialReference);
        Assert.Equal(normalized.ApprovedHosts, runtime.Draft.ApprovedHosts);
        Assert.Equal(normalized.ApprovedScopes, runtime.Draft.ApprovedScopes);
        Assert.Equal(normalized.ApprovedFileRoots, runtime.Draft.ApprovedFileRoots);
        Assert.Equal(normalized.ApprovedRegistryRoots, runtime.Draft.ApprovedRegistryRoots);
        using var original = JsonDocument.Parse(normalized.MetadataJson);
        using var persisted = JsonDocument.Parse(runtime.Draft.MetadataJson);
        foreach (var property in original.RootElement.EnumerateObject())
            Assert.Equal(ArtimationFingerprint.CanonicalizeJson(property.Value.GetRawText()),
                ArtimationFingerprint.CanonicalizeJson(persisted.RootElement.GetProperty(property.Name).GetRawText()));
        Assert.Equal(published.Fingerprint, ArtimationFingerprint.ComputeConnection("microsoft.graph", runtime.Draft));
        var audit = await restarted.ArtimationAuditEvents.Where(value => value.ConnectionVersionId == published.ConnectionVersionId).ToArrayAsync();
        Assert.Equal(2, audit.Length);
        Assert.Single(audit, value => value.EventType == "artimation.connection.source_admitted");
        foreach (var entry in audit)
        {
            Assert.Equal(f.ProviderActor.UserId, entry.UserId);
            Assert.Equal(f.ProviderActor.ActorOrganizationId, entry.ActorOrganizationId);
            Assert.Equal(f.Target, entry.TargetOrganizationId);
            Assert.Equal("ProviderDelegated", entry.AccessPath);
            Assert.Equal(f.ProviderActor.AccessGrantId, entry.AccessGrantId);
            Assert.Equal(f.ProviderActor.Designation, entry.Designation);
            Assert.Equal(DateTimeKind.Utc, entry.OccurredAtUtc.Kind);
            Assert.DoesNotContain("secretref:", entry.MetadataJson);
            Assert.DoesNotContain("approved-metadata-sentinel", entry.MetadataJson);
        }
        var publicVersion = await f.Connections(restarted).GetVersionAsync(f.Target, f.Destination.Id,
            published.ConnectionVersionId, f.ProviderActor);
        Assert.DoesNotContain("secretref:", JsonSerializer.Serialize(publicVersion));
        var reloaded = await f.Authority.ReloadAsync(f.Target, f.Destination.Id, published.ConnectionVersionId, published.Fingerprint);
        Assert.Equal(admission, reloaded.SourceAdmission);
        Assert.Equal(new[] { f.Target }, f.Tenants.OpenedTargets.ToArray());
    }
    [Theory]
    [InlineData("source-token")]
    [InlineData("source-version")]
    [InlineData("source-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("idp-issuer")]
    [InlineData("idp-tenant")]
    [InlineData("organization-disabled")]
    [InlineData("anchor-disabled")]
    [InlineData("anchor-version")]
    public async Task Restarted_execution_rechecks_liveness_but_immutable_history_remains_readable(string change)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var published = await f.PublishAsync();
        // Retain a tracked snapshot to prove the authority does not trust stale tracked source state.
        await using var before = f.Open();
        await f.Authority.RequireAsync(before, f.Target, f.Destination.Id, published.ConnectionVersionId, published.Fingerprint);
        await f.RevokeAsync(change);
        var audits = await before.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Authority.RequireAsync(before,
            f.Target, f.Destination.Id, published.ConnectionVersionId, published.Fingerprint));
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Authority.ReloadAsync(f.Target,
            f.Destination.Id, published.ConnectionVersionId, published.Fingerprint));
        var history = await f.Connections(before).HistoryAsync(f.Target, f.Destination.Id, f.ProviderActor);
        Assert.Equal(published.Fingerprint, Assert.Single(history.Items).Fingerprint);
        Assert.Equal(audits, await before.ArtimationAuditEvents.CountAsync());
        Assert.False(before.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("source-version")]
    [InlineData("source-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("idp-issuer")]
    [InlineData("idp-tenant")]
    [InlineData("organization-disabled")]
    [InlineData("anchor-disabled")]
    [InlineData("anchor-version")]
    public async Task Invalid_live_authority_cannot_publish_or_add_audit(string change)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        await f.RevokeAsync(change);
        var versions = await f.Db.ArtimationConnectionVersions.CountAsync();
        var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.PublishAsync());
        Assert.Equal(versions, await f.Db.ArtimationConnectionVersions.CountAsync());
        Assert.Equal(audits, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.Null((await f.Connections().GetAsync(f.Target, f.Destination.Id, f.ProviderActor)).CurrentPublishedVersionNumber);
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("wrong-target")]
    [InlineData("wrong-source")]
    [InlineData("wrong-version")]
    [InlineData("wrong-destination")]
    public async Task Caller_identifiers_cannot_cross_target_or_substitute_source_version(string substitution)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var target = substitution == "wrong-target" ? f.ForeignTarget : f.Target;
        var actor = f.ProviderActor with { TargetOrganizationId = target };
        var sourceId = substitution == "wrong-source" ? Guid.NewGuid() : f.SourceId;
        var versionId = substitution == "wrong-version" ? Guid.NewGuid() : f.SourceVersionId;
        var destination = substitution == "wrong-destination" ? Guid.NewGuid() : f.Destination.Id;
        var count = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Admissions.ValidateSourceAsync(f.Db,
            target, destination, sourceId, versionId, actor));
        Assert.Equal(count, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("tenant")]
    [InlineData("issuer")]
    [InlineData("anchor-fingerprint")]
    [InlineData("anchor-version")]
    [InlineData("service-principal")]
    public async Task Approved_record_must_bind_exact_directory_identity_and_immutable_anchor(string defect)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync(version =>
        {
            switch (defect)
            {
                case "disabled": version.IsEnabled = false; break;
                case "tenant": version.DirectoryTenantId = Guid.NewGuid(); break;
                case "issuer": version.AuthorityIssuer = "https://foreign.example.test/v2.0"; break;
                case "anchor-fingerprint": version.ConnectionFingerprint = new string('c', 64); break;
                case "anchor-version": version.ConnectionVersionId = Guid.NewGuid(); break;
                case "service-principal": version.ServicePrincipalId = Guid.Empty; break;
            }
        });
        var count = await f.Db.ArtimationAuditEvents.CountAsync();
        var error = await Record.ExceptionAsync(() => f.PublishAsync());
        if (defect == "anchor-version") Assert.IsType<ArtimationNotFoundException>(error);
        else Assert.IsType<ArtimationPolicyException>(error);
        Assert.Equal(count, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.Single(await f.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData(-1, 25)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task Source_selection_rejects_unbounded_pages(int skip, int take)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Admissions.ListSourcesAsync(f.Db,
            f.Target, f.ProviderActor, skip, take));
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Source_pages_use_stable_server_order_and_skip_revoked_candidates()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        await using (var control = f.OpenControl())
        {
            foreach (var name in new[] { "Alpha", "Zulu", "Disabled" })
            {
                var id = Guid.NewGuid();
                control.ApplicationUserSyncSources.Add(new()
                {
                    Id = id, TargetOrganizationId = f.Target, IdentityProviderId = f.IdentityProvider,
                    EnterpriseApplicationId = Guid.NewGuid(), CurrentVersionNumber = 1,
                    CreatedAtUtc = ArtimationApprovedSourceFixture.SeedUtc, UpdatedAtUtc = ArtimationApprovedSourceFixture.SeedUtc
                });
                var version = f.NewSourceVersion(id, Guid.NewGuid(), 1);
                version.ApplicationName = name;
                version.IsEnabled = name != "Disabled";
                control.ApplicationUserSyncSourceVersions.Add(version);
            }
            await control.SaveChangesAsync();
        }
        var first = await f.Admissions.ListSourcesAsync(f.Db, f.Target, f.ProviderActor, take: 1);
        var next = await f.Admissions.ListSourcesAsync(f.Db, f.Target, f.ProviderActor, skip: 1, take: 1);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal("Alpha", Assert.Single(first.Items).ApplicationName);
        Assert.Equal("Approved application", Assert.Single(next.Items).ApplicationName);
        await using var restarted = f.Open();
        var repeated = await f.Admissions.ListSourcesAsync(restarted, f.Target, f.ProviderActor, take: 1);
        Assert.Equal(first.Items.ToArray(), repeated.Items.ToArray());
        Assert.Empty((await f.Admissions.ListSourcesAsync(restarted, f.Target, f.ProviderActor, skip: 10, take: 1)).Items);
        Assert.False(restarted.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("credentialReference")]
    [InlineData("clientSecret")]
    [InlineData("metadataJson")]
    [InlineData("directoryTenantId")]
    [InlineData("clientId")]
    [InlineData("targetOrganizationId")]
    [InlineData("draft")]
    public void Source_publication_and_validation_requests_reject_caller_credential_and_identity_fields(string field)
    {
        var fields = new Dictionary<string, object>
        {
            ["sourceId"] = Guid.NewGuid(), ["sourceVersionId"] = Guid.NewGuid(), [field] = "caller-policy-sentinel"
        };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationConnectionEndpoints.SourceRequest>(
            JsonSerializer.Serialize(fields), options));
        fields["expectedConcurrencyToken"] = Guid.NewGuid();
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationConnectionEndpoints.FromSourceRequest>(
            JsonSerializer.Serialize(fields), options));
    }

    [Fact]
    public async Task Public_configuration_cannot_publish_source_identity_or_opaque_credential_references()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        foreach (var metadata in new[] { "{\"source\":{}}", "{\"clientId\":\"caller\"}", "{\"region\":\"secretref:env:CALLER\"}" })
        {
            var draft = new ArtimationConnectionVersionDraft("Commercial", "None", null, ["graph.microsoft.com"], [], [], [], metadata);
            await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Connections().PublishPublicVersionAsync(f.Target,
                new(f.Destination.Id, f.Destination.ConcurrencyToken, draft, f.ProviderActor)));
        }
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Connections().PublishPublicVersionAsync(f.Target,
            new(f.Destination.Id, f.Destination.ConcurrencyToken, f.AnchorDraft, f.ProviderActor)));
        Assert.Single(await f.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Stale_publication_does_not_duplicate_immutable_version_or_audit()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var stale = f.Destination.ConcurrencyToken;
        await f.PublishAsync();
        var count = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => f.Admissions.PublishFromSourceAsync(f.Db,
            new(f.Target, f.Destination.Id, stale, f.SourceId, f.SourceVersionId, f.ProviderActor)));
        Assert.Equal(2, await f.Db.ArtimationConnectionVersions.CountAsync());
        Assert.Equal(count, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task Dirty_caller_unit_of_work_is_preserved_and_cannot_be_committed_by_admission()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var tracked = await f.Db.ArtimationConnections.SingleAsync(value => value.Id == f.Destination.Id);
        tracked.Key = "pending-unrelated-change";
        var count = await f.Db.ArtimationAuditEvents.CountAsync();
        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Admissions.PublishFromSourceAsync(f.Db,
            new(f.Target, f.Destination.Id, f.Destination.ConcurrencyToken, f.SourceId, f.SourceVersionId, f.ProviderActor)));
        Assert.Equal("artimation.connection.source.unit_of_work_dirty", error.Code);
        Assert.True(f.Db.ChangeTracker.HasChanges());
        Assert.Equal("pending-unrelated-change", tracked.Key);
        await using var restarted = f.Open();
        Assert.Equal("destination", (await f.Connections(restarted).GetAsync(f.Target, f.Destination.Id, f.Actor)).Key);
        Assert.Equal(count, await restarted.ArtimationAuditEvents.CountAsync());
        Assert.Single(await restarted.ArtimationConnectionVersions.ToArrayAsync());
    }

    [Fact]
    public async Task Unavailable_sentinel_verifies_legacy_but_denies_source_admitted_execution()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var unavailable = ArtimationConnectionExecutionAuthorityUnavailable.Instance;
        var legacy = await unavailable.RequireAsync(f.Db, f.Target, f.Anchor.Id, f.AnchorVersion.ConnectionVersionId,
            f.AnchorVersion.Fingerprint);
        Assert.Null(legacy.SourceAdmission);
        var published = await f.PublishAsync();
        var denied = await Assert.ThrowsAsync<ArtimationConnectionAuthorityUnavailableException>(() => unavailable.RequireAsync(f.Db,
            f.Target, f.Destination.Id, published.ConnectionVersionId, published.Fingerprint));
        Assert.Equal(503, denied.StatusCode);
        Assert.Equal("artimation.connection.source.authority_unavailable", denied.Code);
        await Assert.ThrowsAsync<ArtimationConnectionAuthorityUnavailableException>(() => new ArtimationConnectionTenantService(f.Db)
            .GetExecutableVersionAsync(f.Destination.Id, published.ConnectionVersionId, f.Target));
        Assert.DoesNotContain("secretref:", denied.Message);
    }

    [Fact]
    public async Task Source_cannot_publish_back_into_its_approved_anchor()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var current = await f.Connections().GetAsync(f.Target, f.Anchor.Id, f.Actor);
        var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Admissions.PublishFromSourceAsync(f.Db,
            new(f.Target, f.Anchor.Id, current.ConcurrencyToken, f.SourceId, f.SourceVersionId, f.ProviderActor)));
        Assert.Equal("artimation.connection.source.self_reference", denied.Code);
        Assert.Single(await f.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.Equal(audits, await f.Db.ArtimationAuditEvents.CountAsync());
    }

    [Fact]
    public async Task Actor_target_mismatch_is_rejected_before_source_authority_or_mutation()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var actor = f.ProviderActor with { TargetOrganizationId = f.ForeignTarget };
        var count = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationValidationException>(() => f.Admissions.ValidateSourceAsync(f.Db, f.Target,
            f.Destination.Id, f.SourceId, f.SourceVersionId, actor));
        Assert.Equal(count, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Source_admitted_non_Graph_record_with_valid_whole_hash_cannot_reactivate()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var approved = await f.Authority.RequireSourceAsync(f.Db, f.Target, f.SourceId, f.SourceVersionId, f.Destination.Id);
        // Simulate a restored/imported historical record through the trusted internal publication seam.
        // Its whole hash is valid; source authority must also restrict the service on reactivation.
        var imported = await f.Connections().CreateAsync(new(f.Target, "imported-non-graph", "portal", f.Actor));
        var draft = ArtimationGovernanceRules.NormalizeConnectionDraft("portal", approved.ToDraft());
        var version = await f.Connections().PublishVersionAsync(new(imported.Id, imported.ConcurrencyToken, draft, f.Actor));
        Assert.Equal(ArtimationFingerprint.ComputeConnection("portal", draft), version.Fingerprint);
        var current = await f.Connections().GetAsync(f.Target, imported.Id, f.Actor);
        var disabled = await f.Connections().ChangeStatusAsync(new(imported.Id, current.ConcurrencyToken,
            ArtimationConnectionStatuses.Disabled, f.Actor));
        await using var restarted = f.Open();
        var service = f.Connections(restarted);
        var audits = await restarted.ArtimationAuditEvents.CountAsync();
        var persisted = await service.GetVersionAsync(f.Target, imported.Id, version.ConnectionVersionId, f.ProviderActor);
        Assert.Equal(version.Fingerprint, persisted.Fingerprint);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.ChangeStatusAsync(new(imported.Id,
            disabled.ConcurrencyToken, ArtimationConnectionStatuses.Active, f.ProviderActor)));
        var after = await service.GetAsync(f.Target, imported.Id, f.ProviderActor);
        Assert.Equal(ArtimationConnectionStatuses.Disabled, after.Status);
        Assert.Equal(disabled.ConcurrencyToken, after.ConcurrencyToken);
        Assert.Equal(audits, await restarted.ArtimationAuditEvents.CountAsync());
        Assert.False(restarted.ChangeTracker.HasChanges());
    }
}
