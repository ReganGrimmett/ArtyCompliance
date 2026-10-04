using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationConnectionTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly TenantDbContext _db;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationConnectionTenantService(TenantDbContext db)
        : this(db, ArtimationConnectionExecutionAuthorityUnavailable.Instance) { }

    public ArtimationConnectionTenantService(TenantDbContext db,
        IArtimationConnectionExecutionAuthority connectionAuthority)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _connectionAuthority = connectionAuthority ?? throw new ArgumentNullException(nameof(connectionAuthority));
    }

    public async Task<ArtimationConnectionState>
        CreateAsync(
            CreateArtimationConnectionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateKey(command.Key);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                command.TargetOrganizationId);

        var serviceType =
            ArtimationGovernanceRules
                .NormalizeServiceType(
                    command.ServiceType);

        var key =
            command.Key.Trim();

        var exists =
            await _db.ArtimationConnections
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.Key == key,
                    cancellationToken);

        if (exists)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.key.exists",
                $"Artimation Connection key '{key}' already exists for the target organization.");
        }

        var now =
            DateTime.UtcNow;

        var connection =
            new ArtimationConnection
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,
                Key =
                    key,
                ServiceType =
                    serviceType,
                Status =
                    ArtimationConnectionStatuses.Draft,
                ConcurrencyToken =
                    Guid.NewGuid(),
                CreatedByUserId =
                    command.Actor.UserId,
                UpdatedByUserId =
                    command.Actor.UserId,
                CreatedAtUtc =
                    now,
                UpdatedAtUtc =
                    now
            };

        _db.ArtimationConnections.Add(
            connection);

        AddAudit(
            "artimation.connection.created",
            connection,
            null,
            command.Actor,
            new
            {
                connection.Key,
                connection.ServiceType
            });

        await SaveAsync(
            cancellationToken);

        return State(connection);
    }

    public async Task<ArtimationConnectionVersionDescriptor>
        PublishVersionAsync(
            PublishArtimationConnectionVersionCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var connection =
            await GetConnectionAsync(
                command.ConnectionId,
                cancellationToken);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                connection.TargetOrganizationId);

        EnsureWritable(connection);

        EnsureToken(
            connection.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        var normalized =
            ArtimationGovernanceRules
                .NormalizeConnectionDraft(
                    connection.ServiceType,
                    command.Draft);

        var versionNumber =
            checked(
                (
                    connection
                        .CurrentPublishedVersionNumber ??
                    0
                ) +
                1);

        var fingerprint =
            ArtimationFingerprint
                .ComputeConnection(
                    connection.ServiceType,
                    normalized);

        var now =
            DateTime.UtcNow;

        var version =
            new ArtimationConnectionVersion
            {
                ArtimationConnectionId =
                    connection.Id,
                VersionNumber =
                    versionNumber,
                CloudEnvironment =
                    normalized.CloudEnvironment,
                AuthenticationMode =
                    normalized.AuthenticationMode,
                CredentialReference =
                    normalized.CredentialReference,
                ApprovedHostsJson =
                    JsonSerializer.Serialize(
                        normalized.ApprovedHosts,
                        JsonOptions),
                ApprovedScopesJson =
                    JsonSerializer.Serialize(
                        normalized.ApprovedScopes,
                        JsonOptions),
                ApprovedFileRootsJson =
                    JsonSerializer.Serialize(
                        normalized
                            .ApprovedFileRoots,
                        JsonOptions),
                ApprovedRegistryRootsJson =
                    JsonSerializer.Serialize(
                        normalized
                            .ApprovedRegistryRoots,
                        JsonOptions),
                MetadataJson =
                    normalized.MetadataJson,
                Fingerprint =
                    fingerprint,
                PublishedByUserId =
                    command.Actor.UserId,
                PublishedAtUtc =
                    now
            };

        /*
         * Register the immutable connection version explicitly
         * as Added for the same client-generated-key tracking
         * reason as published Artimation recipe versions.
         */
        _db.ArtimationConnectionVersions.Add(
            version);

        connection.CurrentPublishedVersionNumber =
            versionNumber;

        connection.Status =
            ArtimationConnectionStatuses.Active;

        connection.UpdatedByUserId =
            command.Actor.UserId;

        connection.UpdatedAtUtc =
            now;

        connection.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artimation.connection.version_published",
            connection,
            version,
            command.Actor,
            new
            {
                version.VersionNumber,
                version.CloudEnvironment,
                version.AuthenticationMode,
                version.Fingerprint,
                ApprovedHostCount =
                    normalized.ApprovedHosts.Count,
                ApprovedScopeCount =
                    normalized.ApprovedScopes.Count,
                ApprovedFileRootCount =
                    normalized
                        .ApprovedFileRoots.Count,
                ApprovedRegistryRootCount =
                    normalized
                        .ApprovedRegistryRoots.Count
            });

        await SaveAsync(
            cancellationToken);

        return Descriptor(
            connection,
            version);
    }

    public async Task<ArtimationConnectionVersionDescriptor>
        GetExecutableVersionAsync(
            Guid connectionId,
            Guid versionId,
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        var version =
            await _db.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(value => value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == versionId &&
                        value.ArtimationConnectionId ==
                            connectionId,
                    cancellationToken);

        if (version is null)
        {
            throw new ArtimationNotFoundException(
                "Artimation Connection version was not found.");
        }

        var connection =
            version.Connection;

        if (
            connection.TargetOrganizationId !=
                targetOrganizationId)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.target_mismatch",
                "Artimation Connection does not belong to the requested Target Organization.");
        }

        if (
            !string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            connection.CurrentPublishedVersionNumber !=
                version.VersionNumber)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.not_current",
                "Only the current active Artimation Connection version can authorize a new execution.");
        }


        var descriptor = Descriptor(connection, version);
        await _connectionAuthority.RequireAsync(_db, targetOrganizationId,
            connectionId, versionId, descriptor.Fingerprint, cancellationToken);
        return descriptor;
    }

    public async Task<ArtimationConnectionState>
        ChangeStatusAsync(
            ChangeArtimationConnectionStatusCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var connection =
            await GetConnectionAsync(
                command.ConnectionId,
                cancellationToken);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                connection.TargetOrganizationId);

        EnsureToken(
            connection.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Retired,
                StringComparison.Ordinal))
        {
            if (
                string.Equals(
                    command.Status,
                    ArtimationConnectionStatuses.Retired,
                    StringComparison.Ordinal))
            {
                return State(connection);
            }

            throw new ArtimationPolicyException(
                "artimation.connection.retired",
                "Retired Artimation Connections cannot be reactivated.");
        }

        if (
            !string.Equals(
                command.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) &&
            !string.Equals(
                command.Status,
                ArtimationConnectionStatuses.Disabled,
                StringComparison.Ordinal) &&
            !string.Equals(
                command.Status,
                ArtimationConnectionStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.connection.status.invalid",
                "Artimation Connection status must be Active, Disabled, or Retired.");
        }

        if (
            string.Equals(
                command.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) &&
            !connection
                .CurrentPublishedVersionNumber
                .HasValue)
        {
            throw new ArtimationPolicyException(
                "artimation.connection.version.required",
                "An Artimation Connection cannot become active before a version is published.");
        }

        await using var activationAuthority = await AcquireActivationAuthorityAsync(connection, command.Status, command.ExpectedConcurrencyToken, cancellationToken);

        connection.Status =
            command.Status;

        connection.UpdatedByUserId =
            command.Actor.UserId;

        connection.UpdatedAtUtc =
            DateTime.UtcNow;

        connection.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artimation.connection.status_changed",
            connection,
            null,
            command.Actor,
            new
            {
                connection.Status
            });

        await SaveAsync(cancellationToken);
        if (activationAuthority is not null) await activationAuthority.CommitAsync(cancellationToken);

        return State(connection);
    }

    private async Task<ArtimationConnection>
        GetConnectionAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var connection =
            await _db.ArtimationConnections
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == id,
                    cancellationToken);

        return
            connection ??
            throw new ArtimationNotFoundException(
                $"Artimation Connection '{id}' was not found.");
    }

    private void AddAudit(
        string eventType,
        ArtimationConnection connection,
        ArtimationConnectionVersion? version,
        ArtimationActorContext actor,
        object metadata)
    {
        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType =
                    eventType,
                ConnectionId =
                    connection.Id,
                ConnectionVersionId =
                    version?.Id,
                UserId =
                    actor.UserId,
                ActorOrganizationId =
                    actor.ActorOrganizationId,
                TargetOrganizationId =
                    connection.TargetOrganizationId,
                AccessPath =
                    actor.AccessPath,
                Designation =
                    actor.Designation,
                AccessGrantId =
                    actor.AccessGrantId,
                MetadataJson =
                    JsonSerializer.Serialize(
                        metadata,
                        JsonOptions),
                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException(
                "Artimation Connection data changed during the operation.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            _db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException(
                "Another operation already created this Artimation Connection or immutable version.");
        }
    }

    private static void ValidateKey(
        string key)
    {
        if (
            string.IsNullOrWhiteSpace(key) ||
            !StableKeyPattern.IsMatch(
                key.Trim()))
        {
            throw new ArtimationPolicyException(
                "artimation.connection.key.invalid",
                "Artimation Connection key must use the stable lowercase key format.");
        }
    }

    private static void EnsureWritable(
        ArtimationConnection connection)
    {
        if (
            string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.connection.retired",
                "Retired Artimation Connections cannot be changed.");
        }
    }

    private void EnsureToken(
        Guid current,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            current != expected)
        {
            _db.ChangeTracker.Clear();
            throw new ArtimationConcurrencyException(
                "Artimation Connection concurrency token does not match.");
        }
    }

    private static ArtimationConnectionState State(
        ArtimationConnection connection)
    {
        return new ArtimationConnectionState(
            connection.Id,
            connection.TargetOrganizationId,
            connection.Key,
            connection.ServiceType,
            connection.Status,
            connection.CurrentPublishedVersionNumber,
            connection.ConcurrencyToken);
    }

    private static ArtimationConnectionVersionDescriptor
        Descriptor(
            ArtimationConnection connection,
            ArtimationConnectionVersion version)
    {
        var draft = ReadVerifiedDraft(connection, version);

        return new ArtimationConnectionVersionDescriptor(
            connection.Id,
            version.Id,
            connection.TargetOrganizationId,
            version.VersionNumber,
            connection.ServiceType,
            draft.CloudEnvironment,
            draft.AuthenticationMode,
            version.Fingerprint,
            draft.ApprovedHosts,
            draft.ApprovedScopes,
            draft.ApprovedFileRoots,
            draft.ApprovedRegistryRoots);
    }
}