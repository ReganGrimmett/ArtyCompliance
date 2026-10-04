using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Enriches a server-created invocation; author input cannot grant file capability or choose target/Connection.</summary>
public sealed class ArtimationWebDownloadRuntimeBinder
{
    public async Task<ArtimationNativeActionRequest> BindAsync(
        TenantDbContext targetDb, ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targetDb);
        ArgumentNullException.ThrowIfNull(request);
        if (request.ActionType != "browser.download") return request;
        if (request.WebDownload is not null) throw Invalid("prebound");
        var declaration = WebRunnerDownloadRules.ParseInputs(request.InputsJson);
        var execution = await targetDb.ArtimationExecutionBindings.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ExecutionId == request.ExecutionId, cancellationToken);
        if (execution is null || execution.TargetOrganizationId != request.TargetOrganizationId ||
            execution.ActorOrganizationId != request.ActorOrganizationId || execution.AssessmentId != request.AssessmentId ||
            execution.ArtimationDefinitionId != request.ArtimationDefinitionId ||
            execution.ArtimationVersionId != request.ArtimationVersionId || execution.RunnerType != ArtimationRunnerTypes.Web)
            throw Invalid("execution_mismatch");
        var version = await targetDb.ArtimationConnectionVersions.AsNoTracking().Include(x => x.Connection)
            .SingleOrDefaultAsync(x => x.Id == execution.ConnectionVersionId &&
                x.ArtimationConnectionId == execution.ConnectionId, cancellationToken);
        if (version is null || version.Connection.TargetOrganizationId != request.TargetOrganizationId ||
            version.Connection.Status != ArtimationConnectionStatuses.Active ||
            version.Connection.CurrentPublishedVersionNumber != version.VersionNumber ||
            version.Connection.ServiceType != execution.ServiceType || version.CloudEnvironment != execution.CloudEnvironment ||
            version.Fingerprint != execution.ConnectionFingerprint)
            throw Invalid("connection_mismatch");
        var draft = ArtimationGovernanceRules.NormalizeConnectionDraft(version.Connection.ServiceType, new(
            version.CloudEnvironment, version.AuthenticationMode, version.CredentialReference,
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedHostsJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedScopesJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedFileRootsJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.ApprovedRegistryRootsJson),
            version.MetadataJson));
        if (ArtimationFingerprint.ComputeConnection(version.Connection.ServiceType, draft) != version.Fingerprint ||
            !WebRunnerRules.NormalizeAllowedHosts(draft.ApprovedHosts).SetEquals(
                WebRunnerRules.NormalizeAllowedHosts(request.AllowedHosts)) ||
            request.AllowedFileRoots.Count != 0 || request.AllowedRegistryRoots.Count != 0)
            throw Invalid("connection_integrity");
        var policy = WebRunnerDownloadRules.ParsePolicy(draft.MetadataJson);
        WebRunnerDownloadRules.ValidateDeclaration(policy, declaration);
        var binding = new WebRunnerDownloadExecutionBinding(WebRunnerDownloadRules.Capability,
            DateTime.UtcNow, request.NotAfterUtc, request.TimeoutSeconds,
            request.InvocationId, request.InvocationConcurrencyToken, request.ExecutionId, request.AttemptId,
            request.RunnerInstanceId, request.ActorOrganizationId, request.TargetOrganizationId, request.AssessmentId,
            request.ArtimationDefinitionId, request.ArtimationVersionId,
            execution.ArtifactDefinitionId, execution.ArtifactDefinitionVersionId,
            execution.ConnectionId, execution.ConnectionVersionId, execution.ConnectionFingerprint,
            policy.Fingerprint, ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(request.InputsJson)),
            declaration, draft.ApprovedHosts.ToArray(), "");
        binding = binding with { BindingFingerprint = WebRunnerDownloadRules.ComputeBindingFingerprint(binding) };
        WebRunnerDownloadRules.ValidateBinding(binding, request);
        return request with { WebDownload = binding };
    }
    private static ArtimationValidationException Invalid(string suffix) =>
        new("artimation.web_download." + suffix, "Governed download authority or file contract is invalid or unavailable.");
}
