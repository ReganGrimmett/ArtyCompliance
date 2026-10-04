using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

// Scalar persisted pins only. This is the released Manual anonymous-object formula with unchanged labels.
internal static class ArtimationRunAdmissionFingerprint
{
    internal static string Manual(Guid target,ArtimationActorContext actor,AdmitManualArtimationRunCommand command,
        Guid artifactId,Guid artifactVersionId,string artifactFingerprint,Guid recipeId,Guid recipeVersionId,
        string sourceType,Guid? ownerOrganizationId,string recipeFingerprint,string? executablePlanFingerprint,
        string connectionFingerprint,int maxAttempts,int retryBaseDelaySeconds,int timeoutSeconds,string? runtimeContextFingerprint) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion=1,OperationKind="Manual",TargetOrganizationId=target,
            actor.UserId,actor.ActorOrganizationId,actor.AccessPath,actor.Designation,actor.AccessGrantId,
            command.AssessmentId,ArtifactDefinitionId=artifactId,ArtifactVersionId=artifactVersionId,
            ArtifactFingerprint=artifactFingerprint,ArtimationDefinitionId=recipeId,ArtimationVersionId=recipeVersionId,
            SourceType=sourceType,OwnerOrganizationId=ownerOrganizationId,RecipeFingerprint=recipeFingerprint,
            ExecutablePlanFingerprint=executablePlanFingerprint,command.ConnectionId,command.ConnectionVersionId,
            ConnectionFingerprint=connectionFingerprint,MaxAttempts=maxAttempts,
            RetryBaseDelaySeconds=retryBaseDelaySeconds,TimeoutSeconds=timeoutSeconds,RuntimeContextFingerprint=runtimeContextFingerprint
        });
}