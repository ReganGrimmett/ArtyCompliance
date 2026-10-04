using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services.Artimation;

/// <summary>
/// Target-scoped consumption of already approved sources. Public requests select identities only;
/// credentials, identity metadata and every policy are server derived. This does not approve sources.
/// </summary>
public sealed class ArtimationConnectionSourceAdmissionService(
    IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionSourceAdmissionAuthority authority,
    IArtimationConnectionTenantServiceFactory connections)
{
    private const int MaximumPageSize = 100;
    private const int MaximumSourceCatalogSize = 100;

    public async Task<ArtimationConnectionSourceListResult> ListSourcesAsync(
        TenantDbContext db, Guid targetOrganizationId, ArtimationActorContext actor,
        int skip = 0, int take = 25, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArtimationGovernanceRules.ValidateExecutionActor(actor, targetOrganizationId);
        ValidatePage(skip, take);
        await using var control = await controlPlanes.OpenAsync(cancellationToken);
        if (!await control.Db.Organizations.AsNoTracking().AnyAsync(value =>
            value.Id == targetOrganizationId && value.IsActive, cancellationToken)) throw Invalid();
        var candidates = await (
            from source in control.Db.ApplicationUserSyncSources.AsNoTracking()
            join version in control.Db.ApplicationUserSyncSourceVersions.AsNoTracking()
                on source.Id equals version.SourceId
            where source.TargetOrganizationId == targetOrganizationId &&
                version.TargetOrganizationId == targetOrganizationId &&
                source.CurrentVersionNumber == version.VersionNumber && version.IsEnabled
            orderby source.Id
            select new { SourceId = source.Id, VersionId = version.Id })
            .Take(MaximumSourceCatalogSize + 1).ToArrayAsync(cancellationToken);
        if (candidates.Length > MaximumSourceCatalogSize)
            throw new ArtimationPolicyException("artimation.connection.source.catalog_limit",
                "Approved Connection source selection exceeds its bounded catalog limit.");
        var eligible = new List<ArtimationConnectionSourceOption>();
        foreach (var candidate in candidates)
        {
            try
            {
                var source = await authority.RequireSourceAsync(db, targetOrganizationId,
                    candidate.SourceId, candidate.VersionId, Guid.Empty, cancellationToken);
                eligible.Add(new(source.Admission.SourceId, source.Admission.SourceVersionId,
                    source.Admission.SourceVersionNumber, source.ApplicationName,
                    source.Admission.DirectoryTenantId, source.Admission.CloudEnvironment));
            }
            catch (ArtimationNotFoundException) { }
            catch (ArtimationPolicyException) { }
        }
        var ordered = eligible.OrderBy(value => value.ApplicationName, StringComparer.Ordinal)
            .ThenBy(value => value.SourceId).ToArray();
        return new(skip, take, ordered.Length, ordered.Skip(skip).Take(take).ToArray());
    }

    public async Task<ArtimationConnectionSourceValidationResult> ValidateSourceAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid sourceId, Guid sourceVersionId,
        ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArtimationGovernanceRules.ValidateExecutionActor(actor, targetOrganizationId);
        var destination = await connections.Create(db).GetAsync(targetOrganizationId,
            connectionId, actor, cancellationToken);
        RequireDestination(destination);
        var source = await authority.RequireSourceAsync(db, targetOrganizationId, sourceId,
            sourceVersionId, connectionId, cancellationToken);
        var draft = ArtimationGovernanceRules.NormalizeConnectionDraft(destination.ServiceType, source.ToDraft());
        return new(connectionId, sourceId, sourceVersionId,
            ArtimationFingerprint.ComputeConnection(destination.ServiceType, draft),
            true, "ConnectivityNotTested");
    }

    public async Task<ArtimationConnectionVersionDescriptor> PublishFromSourceAsync(
        TenantDbContext db, PublishArtimationConnectionFromSourceCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);
        ArtimationGovernanceRules.ValidateExecutionActor(command.Actor, command.TargetOrganizationId);
        if (db.ChangeTracker.HasChanges())
            throw new ArtimationPolicyException("artimation.connection.source.unit_of_work_dirty",
                "Pending unrelated changes prevent Connection source publication.");
        var service = connections.Create(db);
        var destination = await service.GetAsync(command.TargetOrganizationId, command.ConnectionId,
            command.Actor, cancellationToken);
        RequireDestination(destination);
        RequireToken(db, destination.ConcurrencyToken, command.ExpectedConcurrencyToken);

        // Explicit source fence is mandatory even when the approved anchor predates source admission.
        await using var lease = await authority.AcquireSourceAsync(db, command.TargetOrganizationId,
            command.SourceId, command.SourceVersionId, command.ConnectionId, cancellationToken);
        destination = await service.GetAsync(command.TargetOrganizationId, command.ConnectionId,
            command.Actor, cancellationToken);
        RequireDestination(destination);
        RequireToken(db, destination.ConcurrencyToken, command.ExpectedConcurrencyToken);
        var draft = ArtimationGovernanceRules.NormalizeConnectionDraft(destination.ServiceType, lease.Source.ToDraft());
        var result = await service.PublishVersionAsync(new(command.ConnectionId,
            command.ExpectedConcurrencyToken, draft, command.Actor), cancellationToken);
        AddSourceAudit(db, command, result, lease.Source.Admission);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException("Connection source publication changed during the operation.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException("Another operation already published this immutable Connection version.");
        }
        // Source, IdP, target Organization and anchor share locks cannot release before this tenant commit.
        await lease.CommitAsync(cancellationToken);
        return result;
    }

    private static void AddSourceAudit(TenantDbContext db, PublishArtimationConnectionFromSourceCommand command,
        ArtimationConnectionVersionDescriptor result, ArtimationConnectionSourceAdmission admission)
    {
        db.ArtimationAuditEvents.Add(new ArtimationAuditEvent
        {
            EventType = "artimation.connection.source_admitted",
            ConnectionId = result.ConnectionId,
            ConnectionVersionId = result.ConnectionVersionId,
            UserId = command.Actor.UserId,
            ActorOrganizationId = command.Actor.ActorOrganizationId,
            TargetOrganizationId = command.TargetOrganizationId,
            AccessPath = command.Actor.AccessPath,
            Designation = command.Actor.Designation,
            AccessGrantId = command.Actor.AccessGrantId,
            MetadataJson = JsonSerializer.Serialize(new
            {
                admission.SourceId, admission.SourceVersionId, admission.SourceVersionNumber,
                admission.SourceRequestFingerprint, admission.IdentityProviderId,
                admission.SourceConnectionId, admission.SourceConnectionVersionId,
                admission.SourceConnectionFingerprint, result.Fingerprint
            }, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            OccurredAtUtc = DateTime.UtcNow
        });
    }

    private static void RequireDestination(ArtimationConnectionState destination)
    {
        if (destination.ServiceType != ComplianceMicrosoftRuntimeRules.MicrosoftGraphServiceType)
            throw new ArtimationPolicyException("artimation.connection.source.service_invalid",
                "Approved Microsoft source admission requires a microsoft.graph Connection.");
        if (destination.Status == ArtimationConnectionStatuses.Retired)
            throw new ArtimationPolicyException("artimation.connection.retired", "Retired Artimation Connections cannot be changed.");
    }

    private static void RequireToken(TenantDbContext db, Guid current, Guid expected)
    {
        if (expected == Guid.Empty || current != expected)
        {
            db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException("Artimation Connection concurrency token does not match.");
        }
    }

    private static void ValidatePage(int skip, int take)
    {
        if (skip < 0 || take < 1 || take > MaximumPageSize)
            throw new ArtimationPolicyException("artimation.connection.source.page_invalid",
                "Source page skip must be nonnegative and take must be between 1 and 100.");
    }

    private static ArtimationPolicyException Invalid() => new("artimation.connection.source.target_invalid",
        "Approved Connection sources require an active Target Organization.");
}