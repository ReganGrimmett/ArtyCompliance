using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Authority;
using Arty.Application.Deployment;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Storage;

public sealed class OrganizationStorageBindingResolver
{
    private readonly ArtyDbContext _db;

    private readonly OrganizationDataAuthorityResolver
        _authorityResolver;

    public OrganizationStorageBindingResolver(
        ArtyDbContext db,
        OrganizationDataAuthorityResolver authorityResolver)
    {
        _db =
            db;

        _authorityResolver =
            authorityResolver;
    }

    public async Task<ResolvedOrganizationStorageBinding>
        ResolveCurrentAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        var authority =
            await _authorityResolver.ResolveAsync(
                organizationId,
                cancellationToken);

        var binding =
            await _db.OrganizationStorageBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.BindingKey ==
                            authority.StorageBindingKey,
                    cancellationToken);

        if (
            binding is null &&
            string.Equals(
                authority.StorageBindingKey,
                "default",
                StringComparison.Ordinal) &&
            string.Equals(
                authority.HostingModel,
                OrganizationDataHostingModels.Hosted,
                StringComparison.Ordinal))
        {
            binding =
                await BootstrapHostedDefaultAsync(
                    organizationId,
                    cancellationToken);
        }

        if (
            binding is null ||
            !string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Validated,
                StringComparison.Ordinal))
        {
            throw new ArtifactObjectStorageUnavailableException(
                "The authoritative Organization storage binding is unavailable or not validated.");
        }

        return Map(
            binding);
    }

    public async Task<ResolvedOrganizationStorageBinding> ResolveRegisteredAsync(
        Guid organizationId, Guid bindingId, CancellationToken cancellationToken = default)
    {
        // Confirm the Organization authority before reading an exact historical
        // registration. Current storage changes never silently redirect old objects.
        _ = await _authorityResolver.ResolveAsync(organizationId, cancellationToken);
        var binding = await _db.OrganizationStorageBindings.AsNoTracking().SingleOrDefaultAsync(
            value => value.Id == bindingId && value.OrganizationId == organizationId, cancellationToken);
        if (binding is null || binding.State != OrganizationStorageBindingStates.Validated)
            throw new ArtifactObjectStorageUnavailableException("The exact Organization storage registration is unavailable.");
        return Map(binding);
    }

    private async Task<OrganizationStorageBinding>
        BootstrapHostedDefaultAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var now =
            DateTime.UtcNow;

        var binding =
            new OrganizationStorageBinding
            {
                OrganizationId =
                    organizationId,

                RegistrationIdempotencyKey =
                    organizationId,

                ValidationIdempotencyKey =
                    organizationId,

                BindingKey =
                    "default",

                BindingKind =
                    OrganizationStorageBindingKinds.Hosted,

                ProviderKind =
                    ArtifactStorageProviderKinds.Disabled,

                AdapterBaseUri =
                    "https://disabled.invalid/",

                CredentialReference =
                    null,

                AllowedObjectHostsJson =
                    "[]",

                RootPrefix =
                    $"organizations/{organizationId:N}",

                State =
                    OrganizationStorageBindingStates.Validated,

                CreatedByUserId =
                    Guid.Empty,

                AccessPath =
                    "LegacyBootstrap",

                CreatedAtUtc =
                    now,

                ValidatedAtUtc =
                    now
            };

        _db.OrganizationStorageBindings.Add(
            binding);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);

            return binding;
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();

            return await _db
                .OrganizationStorageBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.BindingKey ==
                            "default",
                    cancellationToken)
                ?? throw new ArtifactObjectStorageUnavailableException(
                    "The default Organization storage binding could not be resolved uniquely.");
        }
    }

    public static ResolvedOrganizationStorageBinding
        Map(
            OrganizationStorageBinding binding)
    {
        var hosts =
            JsonSerializer.Deserialize<string[]>(
                binding.AllowedObjectHostsJson)
            ?? Array.Empty<string>();

        return new ResolvedOrganizationStorageBinding(
            binding.Id,
            binding.OrganizationId,
            binding.BindingKey,
            binding.BindingKind,
            binding.ProviderKind,
            binding.AdapterBaseUri,
            binding.CredentialReference,
            hosts,
            binding.RootPrefix,
            binding.State);
    }
}