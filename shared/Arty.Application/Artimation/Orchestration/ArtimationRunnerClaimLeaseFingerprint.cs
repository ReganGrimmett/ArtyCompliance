using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Application.Artimation.Orchestration;

/// <summary>Frozen native selector hash; never a substitute for workload or execution authority.</summary>
public static class ArtimationRunnerClaimLeaseFingerprint
{
    public static string Compute(Guid requestId, Guid targetOrganizationId, Guid jobId, Guid attemptId,
        Guid executionId, Guid runnerInstanceId, int attemptNumber, Guid leaseToken, int protocolVersion,
        string applicationVersion, string buildSha256, int timeoutSeconds) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            RequestId = requestId, TargetOrganizationId = targetOrganizationId, JobId = jobId,
            AttemptId = attemptId, ExecutionId = executionId, RunnerInstanceId = runnerInstanceId,
            AttemptNumber = attemptNumber, LeaseToken = leaseToken, ProtocolVersion = protocolVersion,
            ApplicationVersion = applicationVersion, BuildSha256 = buildSha256, TimeoutSeconds = timeoutSeconds
        })))).ToLowerInvariant();
}