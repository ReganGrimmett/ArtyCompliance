namespace Arty.Api.Data.Tenant.Entities;

/// <summary>Append-only server admission receipt. It contains identifiers and hashes, never private policy or credentials.</summary>
public sealed partial class ArtimationRunAdmission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public int RequestSchemaVersion { get; set; } = 1;
    public string RequestFingerprint { get; set; } = string.Empty;
    public Guid RequestedByUserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public Guid ArtifactDefinitionId { get; set; }
    public Guid ArtifactDefinitionVersionId { get; set; }
    public Guid ArtimationDefinitionId { get; set; }
    public Guid ArtimationVersionId { get; set; }
    public string RecipeSourceType { get; set; } = string.Empty;
    public Guid? RecipeOwnerOrganizationId { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid ConnectionVersionId { get; set; }
    public Guid? AssessmentId { get; set; }
    public Guid ExecutionBindingId { get; set; }
    public Guid JobId { get; set; }
    public string OperationKind { get; set; } = "Manual";
    public Guid? ParentJobId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}