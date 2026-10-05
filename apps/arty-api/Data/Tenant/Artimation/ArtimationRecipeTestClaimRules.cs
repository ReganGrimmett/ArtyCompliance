using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;
internal static class ArtimationRecipeTestClaimRules
{
    internal static string Compute(ArtimationRecipeTestClaim claim)=>ArtimationFingerprint.ComputeObject(new{
        Purpose="RecipeAuthoringTest",SchemaVersion=1,claim.Id,claim.TestRunId,claim.TargetOrganizationId,claim.RequestId,claim.RequestFingerprint,
        claim.RunnerInstanceId,claim.TargetMachineId,claim.AttemptId,claim.LeaseToken,claim.WorkloadBindingId,claim.WorkloadIdentityFingerprint,
        claim.ProtocolVersion,claim.ApplicationVersion,claim.BuildSha256,claim.CreatedAtUtc,claim.OriginalLeaseExpiresAtUtc});
}