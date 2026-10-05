namespace Arty.Api.Data.Tenant.Entities;
/// <summary>Append-only authenticated request receipt. Never reset or retarget a committed test claim.</summary>
public sealed class ArtimationRecipeTestClaim
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid TestRunId {get;set;}
    public Guid TargetOrganizationId {get;set;}
    public Guid RequestId {get;set;}
    public string RequestFingerprint {get;set;}=string.Empty;
    public Guid RunnerInstanceId {get;set;}
    public Guid TargetMachineId {get;set;}
    public Guid AttemptId {get;set;}
    public Guid LeaseToken {get;set;}
    public Guid WorkloadBindingId {get;set;}
    public string WorkloadIdentityFingerprint {get;set;}=string.Empty;
    public int ProtocolVersion {get;set;}
    public string ApplicationVersion {get;set;}=string.Empty;
    public string BuildSha256 {get;set;}=string.Empty;
    public DateTime CreatedAtUtc {get;set;}
    public DateTime OriginalLeaseExpiresAtUtc {get;set;}
    public string Fingerprint {get;set;}=string.Empty;
}