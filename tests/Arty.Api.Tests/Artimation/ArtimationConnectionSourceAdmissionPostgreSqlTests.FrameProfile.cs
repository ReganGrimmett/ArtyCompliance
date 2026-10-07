using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_sign_in_profile_upgrade_preserves_legacy_versions_and_runtime_authority() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        var actor = new ArtimationActorContext(Guid.NewGuid(), f.Target, f.Target, "DirectMember", null, null);
        var factory = new ArtimationConnectionTenantServiceFactory(f.Authority); var connections = factory.Create(db);
        var connection = await connections.CreateAsync(new(f.Target, "browser-frame-profile", ArtimationMicrosoftDirectoryMetadata.ServiceType, actor), ct);
        ArtimationMicrosoftDirectoryAdmission legacy;
        await using (var admission = await f.Authority.AcquireDirectoryAsync(db, f.Target, connection.Id, cancellationToken: ct))
            legacy = admission.Admission with { SchemaVersion = 1 };
        var old = await connections.PublishVersionAsync(new(connection.Id, connection.ConcurrencyToken, ArtimationMicrosoftBrowserConnectionService.Draft(legacy), actor), ct);
        var original = await db.ArtimationConnectionVersions.AsNoTracking().SingleAsync(x => x.Id == old.ConnectionVersionId, ct);
        await using (var admitted = await f.Authority.AcquireAsync(db, f.Target, connection.Id, old.ConnectionVersionId, old.Fingerprint, ct))
        { Assert.Equal(1, admitted.State.MicrosoftDirectory!.SchemaVersion); Assert.Equal(12, admitted.State.Descriptor.ApprovedHosts.Count); await admitted.CommitAsync(ct); }
        var current = await connections.GetAsync(f.Target, connection.Id, actor, ct);
        var service = new ArtimationMicrosoftBrowserConnectionService(f.Authority, factory);
        var reviewed = await service.ValidateAsync(db, f.Target, connection.Id, actor, ct);
        var updated = await service.PublishAsync(db, f.Target, connection.Id, current.ConcurrencyToken, reviewed.Fingerprint, actor, ct);
        await using var restarted = f.OpenTenant();
        var state = await f.Authority.RequireAsync(restarted, f.Target, connection.Id, updated.ConnectionVersionId, updated.Fingerprint, ct);
        Assert.Equal(3, state.MicrosoftDirectory!.SchemaVersion);
        Assert.Equal(ArtimationMicrosoftDirectoryMetadata.ApprovedHosts.Count, state.Descriptor.ApprovedHosts.Count);
        Assert.Contains(WebMicrosoftAuthenticationRules.SignInManagementHost, state.Descriptor.ApprovedHosts);
        var historical = await restarted.ArtimationConnectionVersions.AsNoTracking().SingleAsync(x => x.Id == old.ConnectionVersionId, ct);
        Assert.Equal(original.MetadataJson, historical.MetadataJson); Assert.Equal(original.ApprovedHostsJson, historical.ApprovedHostsJson);
        Assert.Equal(original.Fingerprint, historical.Fingerprint); Assert.Equal(original.PublishedAtUtc, historical.PublishedAtUtc);
    });
}
