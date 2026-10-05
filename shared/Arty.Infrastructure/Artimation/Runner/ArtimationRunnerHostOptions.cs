using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using System.Text.Json.Serialization;

namespace Arty.Infrastructure.Artimation.Runner;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerHostOptions(
    string ApiBaseUri, Guid RunnerInstanceId, string RunnerType, string ApplicationVersion,
    string BuildSha256, Guid[] TargetOrganizationIds, Guid? TargetMachineId = null,
    int RequestTimeoutSeconds = 10, int HeartbeatIntervalSeconds = 15,
    int MaximumResponseBytes = 2097152, int MaximumActionsPerBatch = 8,
    int MaximumTransportAttempts = 3, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool AllowInteractiveMicrosoftAuthentication = false)
{
    public ArtimationRunnerHostOptions Validate()
    {
        if (!Uri.TryCreate(ApiBaseUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment) || uri.AbsolutePath != "/" ||
            RunnerInstanceId == Guid.Empty || !ArtimationRunnerTypes.All.Contains(RunnerType) ||
            string.IsNullOrWhiteSpace(ApplicationVersion) || ApplicationVersion.Length > 128 ||
            !ArtimationGovernanceRules.IsSha256(BuildSha256) || BuildSha256 != BuildSha256.ToLowerInvariant() ||
            TargetOrganizationIds is null || TargetOrganizationIds.Length is < 1 or > 100 ||
            TargetOrganizationIds.Any(value => value == Guid.Empty) ||
            TargetOrganizationIds.Distinct().Count() != TargetOrganizationIds.Length ||
            RunnerType == ArtimationRunnerTypes.Windows && (!TargetMachineId.HasValue || TargetMachineId == Guid.Empty) ||
            RunnerType == ArtimationRunnerTypes.Web && TargetMachineId.HasValue ||
            RequestTimeoutSeconds is < 1 or > 15 || HeartbeatIntervalSeconds is < 5 or > 30 ||
            MaximumResponseBytes is < 65536 or > 16777216 || MaximumActionsPerBatch is < 1 or > 8 ||
            MaximumTransportAttempts is < 1 or > 3 ||
            AllowInteractiveMicrosoftAuthentication && (RunnerType != ArtimationRunnerTypes.Web || TargetOrganizationIds.Length != 1))
            throw new ArtimationRunnerHostException("artimation.runner.host.configuration_invalid");
        return this;
    }

    public void RequireRegistration(ArtimationRunnerDescriptor runner)
    {
        if (runner is null || !runner.IsEnabled || runner.Id == Guid.Empty ||
            runner.ConcurrencyToken == Guid.Empty || runner.RunnerInstanceId != RunnerInstanceId ||
            runner.RunnerType != RunnerType || runner.ProtocolVersion != ArtimationProtocol.CurrentVersion ||
            runner.ApplicationVersion != ApplicationVersion || runner.BuildSha256 != BuildSha256 ||
            runner.MaxConcurrentJobs is < 1 or > 100)
            throw new ArtimationRunnerHostException("artimation.runner.host.registration_mismatch");
    }

    public void RequireClaim(ArtimationRunnerClaimControl claim, DateTime now)
    {
        if (claim is null || claim.RequestId == Guid.Empty || !TargetOrganizationIds.Contains(claim.TargetOrganizationId) ||
            claim.JobId == Guid.Empty || claim.AttemptId == Guid.Empty || claim.ExecutionId == Guid.Empty ||
            claim.LeaseToken == Guid.Empty || claim.RunnerInstanceId != RunnerInstanceId ||
            claim.AttemptNumber < 1 || claim.ProtocolVersion != ArtimationProtocol.CurrentVersion ||
            claim.ApplicationVersion != ApplicationVersion || claim.BuildSha256 != BuildSha256 ||
            claim.TimeoutSeconds is < 5 or > 600 || claim.LeaseExpiresAtUtc.Kind != DateTimeKind.Utc ||
            claim.LeaseExpiresAtUtc <= now || claim.JobState != "Dispatching" || claim.AttemptState != "Dispatching")
            throw new ArtimationRunnerHostException("artimation.runner.host.claim_mismatch");
    }
}