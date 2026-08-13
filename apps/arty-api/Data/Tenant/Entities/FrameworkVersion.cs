namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkId { get; set; }

    public string VersionLabel { get; set; } =
        string.Empty;

    public string Revision { get; set; } =
        string.Empty;

    public string? Level { get; set; }

    public string? Profile { get; set; }

    public string Status { get; set; } =
        "Draft";

    /*
     * Builder-defined terminology overrides
     * are stored as JSON so a framework can
     * use its own labels without changing
     * Arty's canonical hierarchy semantics.
     */
    public string? TerminologyJson { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public Guid? PublishedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public FrameworkDefinition Framework { get; set; } =
        null!;

    public ICollection<FrameworkNode>
        Nodes { get; set; } =
            new List<FrameworkNode>();

    public FrameworkScoringProfile?
        ScoringProfile { get; set; }
}