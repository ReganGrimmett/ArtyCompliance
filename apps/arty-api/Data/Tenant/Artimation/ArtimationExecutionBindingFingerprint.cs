using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

internal static class ArtimationExecutionBindingFingerprint
{
    // Verify persisted properties against their stored seal as well as reconstructing that seal from published authority.
    // This catches corrupted scalar pins whose old BindingFingerprint was left unchanged.
    internal static string Compute(ArtimationExecutionBinding binding) =>
        ArtimationFingerprint.ComputeObject(new
        {
            binding.ExecutionId, binding.CorrelationId, UserId = binding.RequestedByUserId,
            binding.ActorOrganizationId, binding.TargetOrganizationId, binding.AccessPath, binding.Designation,
            binding.AccessGrantId, binding.AssessmentId, frameworkId = binding.FrameworkId,
            frameworkVersionId = binding.FrameworkVersionId, binding.ArtifactDefinitionId,
            binding.ArtifactDefinitionVersionId, binding.ArtifactDefinitionFingerprint,
            mappingFingerprint = binding.ArtifactMappingFingerprint, binding.ArtimationDefinitionId,
            binding.ArtimationVersionId, SourceType = binding.RecipeSourceType,
            OwnerOrganizationId = binding.RecipeOwnerOrganizationId, Fingerprint = binding.RecipeFingerprint,
            binding.ExecutablePlanSchemaVersion, binding.ExecutablePlanFingerprint, binding.WorkflowCompatibilityMode,
            binding.RunnerType, binding.ServiceType, binding.ConnectionId, binding.ConnectionVersionId,
            binding.ConnectionFingerprint, binding.CloudEnvironment,
            destinationProfileFingerprint = binding.DestinationProfileFingerprint
        });

}
