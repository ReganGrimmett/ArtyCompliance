namespace Arty.Api.Data.Tenant.Entities;

public class Assessment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Framework { get; set; } = string.Empty;

    public string AssessmentType { get; set; } = string.Empty;

    public string Status { get; set; } = "In Progress";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Artifact> Artifacts { get; set; } = new List<Artifact>();

    public string Level { get; set; } = string.Empty;

    public string Revision { get; set; } = string.Empty;

    public DateTime? AssessmentDate { get; set; }
}