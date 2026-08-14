namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentArtifactVersionBinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid? AssessmentArtifactRequirementId
    {
        get;
        set;
    }

    public Guid ArtifactId { get; set; }

    /*
     * Exact immutable version used by the assessment.
     */
    public Guid ArtifactVersionId { get; set; }

    public string BindingType { get; set; } =
        string.Empty;

    public Guid? BoundByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime BoundAtUtc { get; set; } =
        DateTime.UtcNow;
}