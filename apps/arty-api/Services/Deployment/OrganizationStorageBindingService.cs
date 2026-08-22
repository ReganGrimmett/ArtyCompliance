using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Deployment;
using Arty.Api.Services.Storage;
using Arty.Application.Deployment;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Deployment;

public sealed class OrganizationStorageBindingException
    : Exception
{
    public OrganizationStorageBindingException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class OrganizationStorageBindingService
{
    private readonly ArtyDbContext _db;

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly DeploymentRuntimeProfile
        _runtimeProfile;

    private readonly IReadOnlyList<
        IArtifactObjectStorageBackend>
        _backends;

    public OrganizationStorageBindingService(
        ArtyDbContext db,
        ICurrentSecurityContext securityContext,
        DeploymentRuntimeProfile runtimeProfile,
        IEnumerable<IArtifactObjectStorageBackend> backends)
    {
        _db =
            db;

        _securityContext =
            securityContext;

        _runtimeProfile =
            runtimeProfile;

        _backends =
            backends.ToArray();
    }

    public async Task<
        IReadOnlyList<
            OrganizationStorageBindingSummary>>
        ListAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Deployment.View,
                cancellationToken);

        var bindings =
            await _db.OrganizationStorageBindings
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            organizationId)
                .OrderBy(
                    value =>
                        value.BindingKey)
                .ToListAsync(
                    cancellationToken);

        return bindings
            .Select(ToSummary)
            .ToArray();
    }

    public async Task<OrganizationStorageBindingSummary>
        RegisterAsync(
            Guid organizationId,
            RegisterOrganizationStorageBindingRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Storage.Manage,
                cancellationToken);

        if (request.IdempotencyKey == Guid.Empty)
        {
            throw BadRequest(
                "storage.idempotency_key_required",
                "A non-empty idempotency key is required.");
        }

        var bindingKey =
            Step182DeploymentRules
                .RequireBindingKey(
                    request.BindingKey);

        var bindingKind =
            Step182DeploymentRules
                .NormalizeBindingKind(
                    request.BindingKind);

        var providerKind =
            Step182DeploymentRules
                .NormalizeProviderKind(
                    request.ProviderKind);

        var adapterBaseUri =
            Step182DeploymentRules
                .RequireAdapterBaseUri(
                    request.AdapterBaseUri);

        var credentialReference =
            Step182DeploymentRules
                .RequireSecretReference(
                    request.CredentialReference);

        var allowedObjectHosts =
            Step182DeploymentRules
                .NormalizeAllowedObjectHosts(
                    request.AllowedObjectHosts);

        var rootPrefix =
            Step182DeploymentRules
                .RequireRootPrefix(
                    request.RootPrefix);

        var existing =
            await _db.OrganizationStorageBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.RegistrationIdempotencyKey ==
                            request.IdempotencyKey,
                    cancellationToken);

        var hostsJson =
            JsonSerializer.Serialize(
                allowedObjectHosts);

        if (existing is not null)
        {
            if (
                !string.Equals(
                    existing.BindingKey,
                    bindingKey,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.BindingKind,
                    bindingKind,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.ProviderKind,
                    providerKind,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.AdapterBaseUri,
                    adapterBaseUri,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.CredentialReference,
                    credentialReference,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.AllowedObjectHostsJson,
                    hostsJson,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.RootPrefix,
                    rootPrefix,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "storage.registration_idempotency_conflict",
                    "Storage-binding idempotency key is already associated with different configuration.");
            }

            return ToSummary(
                existing);
        }

        var duplicateKey =
            await _db.OrganizationStorageBindings
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.BindingKey ==
                            bindingKey,
                    cancellationToken);

        if (duplicateKey)
        {
            throw Conflict(
                "storage.binding_key_exists",
                "Storage binding key already exists for the Organization.");
        }

        var uri =
            new Uri(
                adapterBaseUri,
                UriKind.Absolute);

        if (
            !_runtimeProfile
                .IsStorageAdapterHostAllowed(
                    uri.Host))
        {
            throw Forbidden(
                "storage.adapter_host_not_allowed",
                "Storage adapter host is not allowed by the Arty deployment configuration.");
        }

        var now =
            DateTime.UtcNow;

        var binding =
            new OrganizationStorageBinding
            {
                OrganizationId =
                    organizationId,

                RegistrationIdempotencyKey =
                    request.IdempotencyKey,

                BindingKey =
                    bindingKey,

                BindingKind =
                    bindingKind,

                ProviderKind =
                    providerKind,

                AdapterBaseUri =
                    adapterBaseUri,

                CredentialReference =
                    credentialReference,

                AllowedObjectHostsJson =
                    hostsJson,

                RootPrefix =
                    rootPrefix,

                State =
                    OrganizationStorageBindingStates.Draft,

                CreatedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                CreatedAtUtc =
                    now
            };

        _db.OrganizationStorageBindings.Add(
            binding);

        AddEvent(
            binding,
            current,
            "Registered",
            null,
            now);

        await SaveAsync(
            cancellationToken);

        return ToSummary(
            binding);
    }

    public async Task<OrganizationStorageBindingSummary>
        ValidateAsync(
            Guid organizationId,
            Guid bindingId,
            ValidateOrganizationStorageBindingRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Storage.Manage,
                cancellationToken);

        var binding =
            await RequireBindingAsync(
                organizationId,
                bindingId,
                cancellationToken);

        if (
            binding.ValidationIdempotencyKey ==
                request.IdempotencyKey &&
            string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Validated,
                StringComparison.Ordinal))
        {
            return ToSummary(
                binding);
        }

        RequireCommandConcurrency(
            binding,
            request.IdempotencyKey,
            request.ExpectedConcurrencyToken);

        if (
            string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Disabled,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "storage.binding_disabled",
                "A disabled storage binding cannot be revalidated.");
        }

        var resolved =
            OrganizationStorageBindingResolver.Map(
                binding);

        var backend =
            ResolveBackend(
                resolved.ProviderKind);

        try
        {
            await backend.ValidateBindingAsync(
                resolved with
                {
                    State =
                        OrganizationStorageBindingStates.Validated
                },
                cancellationToken);
        }
        catch (Exception exception)
            when (
                exception is not
                    OperationCanceledException ||
                !cancellationToken
                    .IsCancellationRequested)
        {
            throw Conflict(
                "storage.validation_failed",
                "Storage binding validation failed.");
        }

        var now =
            DateTime.UtcNow;

        binding.State =
            OrganizationStorageBindingStates.Validated;

        binding.ValidationIdempotencyKey =
            request.IdempotencyKey;

        binding.ValidatedAtUtc =
            now;

        binding.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            binding,
            current,
            "Validated",
            null,
            now);

        await SaveAsync(
            cancellationToken);

        return ToSummary(
            binding);
    }

    public async Task<OrganizationStorageBindingSummary>
        DisableAsync(
            Guid organizationId,
            Guid bindingId,
            DisableOrganizationStorageBindingRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Storage.Manage,
                cancellationToken);

        var binding =
            await RequireBindingAsync(
                organizationId,
                bindingId,
                cancellationToken);

        if (
            binding.DisableIdempotencyKey ==
                request.IdempotencyKey &&
            string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Disabled,
                StringComparison.Ordinal))
        {
            return ToSummary(
                binding);
        }

        RequireCommandConcurrency(
            binding,
            request.IdempotencyKey,
            request.ExpectedConcurrencyToken);

        var instanceUsesBinding =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.StorageBindingKey ==
                            binding.BindingKey &&
                        value.LifecycleState !=
                            OrganizationDataInstanceLifecycleStates.Retired,
                    cancellationToken);

        if (instanceUsesBinding)
        {
            throw Conflict(
                "storage.binding_in_use",
                "Storage binding cannot be disabled while an active or retained Organization data instance references it.");
        }

        var now =
            DateTime.UtcNow;

        binding.State =
            OrganizationStorageBindingStates.Disabled;

        binding.DisableIdempotencyKey =
            request.IdempotencyKey;

        binding.DisabledAtUtc =
            now;

        binding.ConcurrencyToken =
            Guid.NewGuid();

        AddEvent(
            binding,
            current,
            "Disabled",
            "Binding disabled after confirming no active Organization data instance references it.",
            now);

        await SaveAsync(
            cancellationToken);

        return ToSummary(
            binding);
    }

    private IArtifactObjectStorageBackend ResolveBackend(
        string providerKind)
    {
        var matches =
            _backends
                .Where(
                    value =>
                        string.Equals(
                            value.ProviderKind,
                            providerKind,
                            StringComparison.Ordinal))
                .ToArray();

        if (matches.Length != 1)
        {
            throw Conflict(
                "storage.backend_unavailable",
                "Storage provider backend cannot be resolved uniquely.");
        }

        return matches[0];
    }

    private async Task<OrganizationStorageBinding>
        RequireBindingAsync(
            Guid organizationId,
            Guid bindingId,
            CancellationToken cancellationToken)
    {
        return await _db.OrganizationStorageBindings
            .SingleOrDefaultAsync(
                value =>
                    value.Id ==
                        bindingId &&
                    value.OrganizationId ==
                        organizationId,
                cancellationToken)
            ?? throw NotFound(
                "storage.binding_not_found",
                "Storage binding was not found.");
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            string permission,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId ||
            !current.HasPermission(
                permission))
        {
            throw Forbidden(
                "deployment.permission_denied",
                "Deployment permission is not available in the active Target Organization context.");
        }

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw Forbidden(
                "deployment.external_grant_denied",
                "External grants cannot administer deployment or storage configuration.");
        }

        if (
            current.AccessPath ==
                AccessPath.DirectMember)
        {
            if (
                current.ActorOrganizationId !=
                    organizationId ||
                current.AccessGrantId.HasValue)
            {
                throw Forbidden(
                    "deployment.direct_context_invalid",
                    "Direct deployment administration context is invalid.");
            }

            return current;
        }

        if (
            current.AccessPath !=
                AccessPath.ProviderDelegated ||
            !current.ActorOrganizationId.HasValue ||
            !current.AccessGrantId.HasValue)
        {
            throw Forbidden(
                "deployment.access_path_denied",
                "Deployment administration requires direct membership or explicit Provider delegation.");
        }

        var userId =
            current.UserId.ToString();

        var grant =
            await _db.ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.TargetOrganization)
                .Include(x => x.ActorOrganization)
                .Include(x => x.OrganizationRelationship)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            current.AccessGrantId.Value &&
                        value.UserId ==
                            userId &&
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ActorOrganizationId ==
                            current.ActorOrganizationId &&
                        value.AccessPath ==
                            AccessPath.ProviderDelegated &&
                        !value.AssessmentId.HasValue,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        if (
            grant is null ||
            !grant.IsActive ||
            grant.RevokedAtUtc.HasValue ||
            grant.EffectiveFromUtc > now ||
            (
                grant.ExpiresAtUtc.HasValue &&
                grant.ExpiresAtUtc.Value <= now
            ) ||
            !grant.User.IsActive ||
            !grant.TargetOrganization.IsActive ||
            grant.ActorOrganization is null ||
            !grant.ActorOrganization.IsActive ||
            grant.OrganizationRelationship is null)
        {
            throw Forbidden(
                "deployment.delegation_invalid",
                "Provider deployment delegation is no longer valid.");
        }

        var relationship =
            grant.OrganizationRelationship;

        if (
            !relationship.IsActive ||
            relationship.RevokedAtUtc.HasValue ||
            relationship.EffectiveFromUtc > now ||
            (
                relationship.ExpiresAtUtc.HasValue &&
                relationship.ExpiresAtUtc.Value <= now
            ) ||
            relationship.RelationshipType !=
                OrganizationRelationshipType.ProviderClient ||
            relationship.SourceOrganizationId !=
                current.ActorOrganizationId.Value ||
            relationship.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "deployment.relationship_invalid",
                "Provider/client relationship is no longer valid.");
        }

        var membershipExists =
            await _db.OrganizationMemberships
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.UserId ==
                            userId &&
                        value.OrganizationId ==
                            current.ActorOrganizationId.Value &&
                        value.User.IsActive &&
                        value.Organization.IsActive,
                    cancellationToken);

        if (!membershipExists)
        {
            throw Forbidden(
                "deployment.actor_membership_invalid",
                "Provider actor membership is no longer valid.");
        }

        return current;
    }

    private void AddEvent(
        OrganizationStorageBinding binding,
        ActiveSecurityContext current,
        string eventType,
        string? reason,
        DateTime now)
    {
        _db.OrganizationStorageBindingEvents.Add(
            new OrganizationStorageBindingEvent
            {
                OrganizationStorageBindingId =
                    binding.Id,

                OrganizationId =
                    binding.OrganizationId,

                EventType =
                    eventType,

                BindingKey =
                    binding.BindingKey,

                State =
                    binding.State,

                ActorUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                Reason =
                    reason,

                OccurredAtUtc =
                    now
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
            throw Conflict(
                "storage.concurrency_conflict",
                "Storage binding changed since it was read.");
        }
    }

    private static void RequireCommandConcurrency(
        OrganizationStorageBinding binding,
        Guid idempotencyKey,
        Guid expectedConcurrencyToken)
    {
        if (
            idempotencyKey == Guid.Empty ||
            expectedConcurrencyToken == Guid.Empty)
        {
            throw BadRequest(
                "storage.command_invalid",
                "A non-empty idempotency key and concurrency token are required.");
        }

        if (
            binding.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "storage.concurrency_conflict",
                "Storage binding changed since it was read.");
        }
    }

    private static OrganizationStorageBindingSummary
        ToSummary(
            OrganizationStorageBinding value)
    {
        var hosts =
            JsonSerializer.Deserialize<string[]>(
                value.AllowedObjectHostsJson)
            ?? Array.Empty<string>();

        return new OrganizationStorageBindingSummary(
            value.Id,
            value.OrganizationId,
            value.BindingKey,
            value.BindingKind,
            value.ProviderKind,
            value.AdapterBaseUri,
            hosts,
            value.RootPrefix,
            value.State,
            !string.IsNullOrWhiteSpace(
                value.CredentialReference),
            value.CreatedAtUtc,
            value.ValidatedAtUtc,
            value.DisabledAtUtc,
            value.ConcurrencyToken);
    }

    private static OrganizationStorageBindingException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static OrganizationStorageBindingException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static OrganizationStorageBindingException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static OrganizationStorageBindingException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}