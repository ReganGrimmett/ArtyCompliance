namespace Arty.Api.Data.Entities;

/// <summary>Directory rotation bookkeeping only. It grants no tenant or execution authority.</summary>
public sealed class ArtimationRunScheduleWorkerCheckpoint
{
    public string PartitionKey { get; set; } = "default";
    public Guid? LastTargetOrganizationId { get; set; }
    public Guid? ClaimId { get; set; }
    public DateTime? ClaimExpiresAtUtc { get; set; }
    public Guid? LastFailureTargetOrganizationId { get; set; }
    public string? LastFailureCode { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}