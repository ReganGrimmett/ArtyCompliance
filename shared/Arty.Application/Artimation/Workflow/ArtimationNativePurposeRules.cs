namespace Arty.Application.Artimation.Workflow;

/// <summary>Immutable test identity delivered only by authenticated runner admission. This is an integrity context, not a credential.</summary>
public sealed record ArtimationRecipeAuthoringTestBinding(
    Guid TestRunId, Guid SnapshotId, Guid RecipeDefinitionId, Guid ExecutionId,
    Guid AttemptId, Guid RunnerInstanceId, Guid TargetOrganizationId, Guid RequestedByUserId,
    string DraftFingerprint, string ScopeFingerprint, Guid ConnectionId,
    Guid ConnectionVersionId, string ConnectionFingerprint, DateTime AdmittedNotAfterUtc);

public static class ArtimationNativePurposeRules
{
    public static bool IsValid(ArtimationNativeActionRequest request)
    {
        if(!IsValid(request.ArtimationVersionId,request.ActorOrganizationId,request.TargetOrganizationId,
            request.AssessmentId,request.ArtimationDefinitionId,request.ExecutionId,request.RunnerInstanceId,request.AuthoringTest))return false;
        return request.AuthoringTest is not { } test||test.AttemptId==request.AttemptId&&
            request.NotAfterUtc.Kind==DateTimeKind.Utc&&request.NotAfterUtc<=test.AdmittedNotAfterUtc&&
            (request.PowerShell is not { } script||script.ConnectionId==test.ConnectionId&&script.ConnectionVersionId==test.ConnectionVersionId&&script.ConnectionFingerprint==test.ConnectionFingerprint);
    }
    public static bool IsValid(Guid version,Guid actor,Guid target,Guid? assessment,Guid recipe,
        Guid execution,Guid runner,ArtimationRecipeAuthoringTestBinding? test)
    {
        if(test is null)return version!=Guid.Empty;
        return version==Guid.Empty&&actor==target&&assessment is null&&test.TargetOrganizationId==target&&
            test.RecipeDefinitionId==recipe&&test.ExecutionId==execution&&test.RunnerInstanceId==runner&&
            new[]{test.TestRunId,test.SnapshotId,test.RecipeDefinitionId,test.ExecutionId,test.AttemptId,
                test.RunnerInstanceId,test.TargetOrganizationId,test.RequestedByUserId,test.ConnectionId,test.ConnectionVersionId}.All(x=>x!=Guid.Empty)&&
            ArtimationGovernanceRules.IsSha256(test.DraftFingerprint)&&ArtimationGovernanceRules.IsSha256(test.ScopeFingerprint)&&
            ArtimationGovernanceRules.IsSha256(test.ConnectionFingerprint)&&test.AdmittedNotAfterUtc.Kind==DateTimeKind.Utc&&
            test.AdmittedNotAfterUtc>DateTime.UtcNow;
    }
    public static string? Fingerprint(ArtimationRecipeAuthoringTestBinding? test)=>test is null?null:ArtimationFingerprint.ComputeObject(test);
}