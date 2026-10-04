using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Secrets;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Server-owned runtime enrichment for script.powershell.
/// The workflow input cannot select a Connection, secret reference,
/// egress destination, output path, or target Organization.
/// </summary>
public sealed partial class ArtimationPowerShellRuntimeBinder
{
    private readonly
        IArtimationPublishedScriptRuntimeSourceResolver
        _scriptSourceResolver;

    private readonly ISecretReferenceResolver
        _secretResolver;

    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationPowerShellRuntimeBinder(
        IArtimationPublishedScriptRuntimeSourceResolver
            scriptSourceResolver,
        ISecretReferenceResolver secretResolver,
        IArtimationConnectionExecutionAuthority? connectionAuthority = null)
    {
        _scriptSourceResolver =
            scriptSourceResolver ??
            throw new ArgumentNullException(
                nameof(scriptSourceResolver));

        _secretResolver =
            secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));

        _connectionAuthority = connectionAuthority ?? ArtimationConnectionExecutionAuthorityUnavailable.Instance;
    }

    public async Task<ArtimationNativeActionRequest>
        BindAsync(
            TenantDbContext targetDb,
            ArtimationInvocationLease lease,
            ArtimationNativeActionRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            targetDb);

        ArgumentNullException.ThrowIfNull(
            request);
        ArgumentNullException.ThrowIfNull(lease);

        if (
            !string.Equals(
                request.ActionType,
                "script.powershell",
                StringComparison.Ordinal))
        {
            return request;
        }

        if (request.PowerShell is not null)
        {
            throw Conflict(
                "artimation.script.runtime.binding.prebound",
                "Governed PowerShell runtime binding must be created by the server exactly once.");
        }

        ArtimationPowerShellActionInputs inputs;

        try
        {
            inputs =
                ArtimationPowerShellActionBindingRules
                    .Parse(
                        request.InputsJson);
        }
        catch (ArtimationValidationException exception)
        {
            throw BadRequest(
                exception.Code,
                exception.Message);
        }

        var executionBinding =
            await targetDb
                .ArtimationExecutionBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.ExecutionId ==
                            request.ExecutionId,
                    cancellationToken) ??
            throw NotFound(
                "artimation.script.runtime.execution_binding.not_found",
                "The pinned Artimation execution binding was not found in the Target Organization tenant.");

        ValidateExecutionIdentity(
            executionBinding,
            request);

        var connectionVersion = await RequireConnectionAuthorityAsync(
            targetDb, executionBinding, request.TargetOrganizationId, cancellationToken);
        ValidateConnection(
            executionBinding,
            connectionVersion,
            request);

        if (
            request.AllowedFileRoots.Count != 0 ||
            request.AllowedRegistryRoots.Count != 0)
        {
            throw Conflict(
                "artimation.script.runtime.local_resource_isolation_unavailable",
                "Governed PowerShell runtime currently permits network/cloud collection only; Connections with local file or registry roots require a stronger local-resource isolation boundary.");
        }

        ValidateScriptOwner(
            executionBinding,
            inputs);

        ArtimationScriptPublishedSourceState
            scriptSource;

        try
        {
            scriptSource =
                await _scriptSourceResolver
                    .ResolveAsync(targetDb, request.TargetOrganizationId, lease, request, cancellationToken);
        }
        catch (
            Exception exception)
            when (
                exception is ArtimationNotFoundException ||
                exception is ArtimationPolicyException)
        {
            throw Conflict(
                "artimation.script.runtime.source_unavailable",
                "The exact published governed Script Version is unavailable for this execution.");
        }

        ValidateScriptSource(
            executionBinding,
            inputs,
            scriptSource);

        WindowsPowerShellParameterBinding[]
            parameters;

        try
        {
            parameters =
                ArtimationPowerShellActionBindingRules
                    .BindParameters(
                        inputs,
                        scriptSource.Version.Parameters);
        }
        catch (ArtimationValidationException exception)
        {
            throw BadRequest(
                exception.Code,
                exception.Message);
        }

        connectionVersion = await RequireConnectionAuthorityAsync(
            targetDb, executionBinding, request.TargetOrganizationId, cancellationToken);
        ValidateConnection(executionBinding, connectionVersion, request);

        var environment =
            await ResolveCredentialAsync(
                connectionVersion!,
                cancellationToken);

        var scriptBytes =
            Encoding.UTF8.GetBytes(
                scriptSource.Content);

        var contentHash =
            Convert.ToHexString(
                    SHA256.HashData(
                        scriptBytes))
                .ToLowerInvariant();

        if (
            !string.Equals(
                contentHash,
                scriptSource.Version.ContentSha256,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.script.runtime.content_hash_mismatch",
                "The exact published governed Script content does not match its immutable content hash.");
        }

        var powerShell =
            new WindowsPowerShellExecutionBinding(
                executionBinding.ConnectionId,
                executionBinding.ConnectionVersionId,
                executionBinding.ConnectionFingerprint,
                inputs.ScriptOwnerOrganizationId,
                scriptSource.Version.ScriptDefinitionId,
                scriptSource.Version.ScriptVersionId,
                scriptSource.Version.PublicationFingerprint,
                Convert.ToBase64String(
                    scriptBytes),
                scriptSource.Version.ContentSha256,
                scriptSource.Version.RuntimeEngine,
                parameters,
                scriptSource.Version.Outputs,
                scriptSource.Version.RequiredModules,
                scriptSource.Version
                    .RequiredRunnerCapabilities,
                environment);

        connectionVersion = await RequireConnectionAuthorityAsync(
            targetDb, executionBinding, request.TargetOrganizationId, cancellationToken);
        ValidateConnection(executionBinding, connectionVersion, request);

        var boundRequest = request with { PowerShell = powerShell };
        await RequireDeliveryAsync(targetDb, lease, boundRequest, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return boundRequest;
    }

    /// <summary>Rechecked after credential and workflow awaits; no raw owner authority crosses this boundary.</summary>
    internal async Task RequireDeliveryAsync(TenantDbContext targetDb, ArtimationInvocationLease lease,
        ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
    {
        await _scriptSourceResolver.RequireDeliveryAsync(targetDb, request.TargetOrganizationId, lease, request, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
    }
    internal async Task RequireDeliveriesAsync(TenantDbContext targetDb, ArtimationInvocationLease lease,
        IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken = default)
    {
        if (requests.Count == 0) return;
        await _scriptSourceResolver.RequireDeliveriesAsync(targetDb, requests[0].TargetOrganizationId, lease, requests, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
    }
    private static void ValidateExecutionIdentity(
        ArtimationExecutionBinding binding,
        ArtimationNativeActionRequest request)
    {
        if (
            binding.TargetOrganizationId !=
                request.TargetOrganizationId ||
            binding.ActorOrganizationId !=
                request.ActorOrganizationId ||
            binding.ArtimationDefinitionId !=
                request.ArtimationDefinitionId ||
            binding.ArtimationVersionId !=
                request.ArtimationVersionId)
        {
            throw Conflict(
                "artimation.script.runtime.execution_identity_mismatch",
                "Governed PowerShell action identity does not match the pinned Artimation execution binding.");
        }

        if (
            !string.Equals(
                binding.RunnerType,
                ArtimationRunnerTypes.Windows,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.script.runtime.runner_mismatch",
                "Governed PowerShell requires the pinned Windows Runner execution path.");
        }
    }

    private async Task<ArtimationConnectionRuntimeState> RequireConnectionAuthorityAsync(
        TenantDbContext db, ArtimationExecutionBinding binding, Guid targetOrganizationId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _connectionAuthority.RequireAsync(db, targetOrganizationId,
                binding.ConnectionId, binding.ConnectionVersionId,
                binding.ConnectionFingerprint, cancellationToken);
        }
        catch (ArtimationConnectionAuthorityUnavailableException)
        {
            throw ServiceUnavailable("artimation.script.runtime.connection_authority_unavailable",
                "Approved target Connection source authority is unavailable for governed PowerShell execution.");
        }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException)
        {
            throw Conflict("artimation.script.runtime.connection_stale",
                "The pinned target Connection and source authority are no longer executable.");
        }
    }

    private static void ValidateConnection(
        ArtimationExecutionBinding binding,
        ArtimationConnectionRuntimeState runtime,
        ArtimationNativeActionRequest request)
    {
        var descriptor = runtime.Descriptor;
        var draft = runtime.Draft;
        if (descriptor.TargetOrganizationId != request.TargetOrganizationId ||
            descriptor.ConnectionId != binding.ConnectionId ||
            descriptor.ConnectionVersionId != binding.ConnectionVersionId ||
            !string.Equals(descriptor.Fingerprint, binding.ConnectionFingerprint, StringComparison.Ordinal) ||
            !string.Equals(descriptor.ServiceType, binding.ServiceType, StringComparison.Ordinal) ||
            !string.Equals(draft.CloudEnvironment, binding.CloudEnvironment, StringComparison.Ordinal))
        {
            throw Conflict("artimation.script.runtime.connection_stale",
                "The pinned target Connection does not match the immutable execution binding.");
        }
        if (!SetEquals(draft.ApprovedHosts, request.AllowedHosts))
        {
            throw Conflict("artimation.script.runtime.host_policy_mismatch",
                "Governed PowerShell allowed hosts do not match the pinned target Connection Version.");
        }
        if (!SetEquals(draft.ApprovedFileRoots, request.AllowedFileRoots) ||
            !SetEquals(draft.ApprovedRegistryRoots, request.AllowedRegistryRoots))
        {
            throw Conflict("artimation.script.runtime.local_policy_mismatch",
                "Governed PowerShell local-resource policy does not match the pinned target Connection Version.");
        }
    }
    private static void ValidateScriptOwner(
        ArtimationExecutionBinding binding,
        ArtimationPowerShellActionInputs inputs)
    {
        if (
            string.Equals(
                binding.RecipeSourceType,
                ArtimationRecipeSourceTypes.Provider,
                StringComparison.Ordinal))
        {
            if (
                !binding
                    .RecipeOwnerOrganizationId
                    .HasValue ||
                binding
                    .RecipeOwnerOrganizationId
                    .Value !=
                        inputs.ScriptOwnerOrganizationId)
            {
                throw Conflict(
                    "artimation.script.runtime.owner_mismatch",
                    "Provider-owned governed Script source must come from the exact Provider Organization pinned by the execution binding.");
            }

            return;
        }

        if (
            string.Equals(
                binding.RecipeSourceType,
                ArtimationRecipeSourceTypes.Organization,
                StringComparison.Ordinal))
        {
            if (
                inputs.ScriptOwnerOrganizationId !=
                    binding.TargetOrganizationId ||
                (
                    binding
                        .RecipeOwnerOrganizationId
                        .HasValue &&
                    binding
                        .RecipeOwnerOrganizationId
                        .Value !=
                            binding.TargetOrganizationId
                ))
            {
                throw Conflict(
                    "artimation.script.runtime.owner_mismatch",
                    "Organization-owned governed Script source must belong to the Target Organization.");
            }

            return;
        }

        throw Conflict(
            "artimation.script.runtime.source_type_unsupported",
            "The pinned recipe source type cannot authorize governed PowerShell Script execution.");
    }

    private static void ValidateScriptSource(
        ArtimationExecutionBinding binding,
        ArtimationPowerShellActionInputs inputs,
        ArtimationScriptPublishedSourceState source)
    {
        if (
            source.Version.ScriptDefinitionId !=
                inputs.ScriptDefinitionId ||
            source.Version.ScriptVersionId !=
                inputs.ScriptVersionId ||
            source.Version.OwnerOrganizationId !=
                inputs.ScriptOwnerOrganizationId ||
            !string.Equals(
                source.Version.SourceType,
                binding.RecipeSourceType,
                StringComparison.Ordinal) ||
            !ArtimationGovernanceRules
                .IsSha256(
                    source.Version.ContentSha256) ||
            !ArtimationGovernanceRules
                .IsSha256(
                    source.Version.ContractFingerprint) ||
            !ArtimationGovernanceRules
                .IsSha256(
                    source.Version.PublicationFingerprint))
        {
            throw Conflict(
                "artimation.script.runtime.source_mismatch",
                "Published governed Script Version does not match the pinned execution source authority.");
        }
    }

    private async Task<
        IReadOnlyList<
            WindowsPowerShellEnvironmentVariable>>
        ResolveCredentialAsync(
            ArtimationConnectionRuntimeState version,
            CancellationToken cancellationToken)
    {
        if (
            string.IsNullOrWhiteSpace(
                version.Draft.CredentialReference))
        {
            return Array.Empty<
                WindowsPowerShellEnvironmentVariable>();
        }

        string secret;

        try
        {
            secret =
                await _secretResolver
                    .ResolveAsync(
                        version.Draft.CredentialReference,
                        cancellationToken);
        }
        catch (SecretReferenceResolutionException)
        {
            throw ServiceUnavailable(
                "artimation.script.runtime.credential_unavailable",
                "The target Connection credential could not be resolved for governed PowerShell execution.");
        }

        if (string.IsNullOrEmpty(secret))
        {
            throw ServiceUnavailable(
                "artimation.script.runtime.credential_unavailable",
                "The target Connection credential could not be resolved for governed PowerShell execution.");
        }

        return new[]
        {
            new WindowsPowerShellEnvironmentVariable(
                "ARTY_SECRET_CREDENTIAL",
                secret,
                true)
        };
    }

    private static bool SetEquals(
        IReadOnlyList<string> left,
        IReadOnlyList<string> right)
    {
        return new HashSet<string>(
                left,
                StringComparer.OrdinalIgnoreCase)
            .SetEquals(
                right);
    }

    private static ArtimationJobTenantException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static ArtimationJobTenantException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static ArtimationJobTenantException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static ArtimationJobTenantException
        ServiceUnavailable(
            string code,
            string message) =>
        new(
            StatusCodes.Status503ServiceUnavailable,
            code,
            message);
}