namespace Arty.Api.Data.Tenant.Entities;

public sealed class
    GovernedRichTextCommentThread
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    /*
     * Canonical rich-text owner:
     * ArtifactNarrative / AssessmentObjectiveNarrative / future
     * governed resource type.
     */
    public string ResourceType { get; set; } =
        string.Empty;

    public Guid ResourceId { get; set; }

    public Guid? AssessmentId { get; set; }

    /*
     * Exact field inside the resource bundle.
     * Example: Description, SummaryNotes.
     */
    public string FieldKey { get; set; } =
        string.Empty;

    /*
     * Human-readable snapshot for recovery/display only.
     * The authoritative anchor identity is Thread.Id in the
     * rich-text mark; this is not a mutable document position.
     */
    public string? AnchorTextSnapshot { get; set; }

    public string Status { get; set; } =
        "Open";

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? ResolvedByUserId { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ICollection<
        GovernedRichTextComment>
        Comments { get; set; } =
            new List<
                GovernedRichTextComment>();

    public ICollection<
        GovernedRichTextCommentAuditEvent>
        AuditEvents { get; set; } =
            new List<
                GovernedRichTextCommentAuditEvent>();
}

public sealed class
    GovernedRichTextComment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ThreadId { get; set; }

    public Guid OrganizationId { get; set; }

    /*
     * Comment rows are append-only. A future comment-edit feature
     * must use revisions rather than mutating historical text.
     */
    public string Body { get; set; } =
        string.Empty;

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public GovernedRichTextCommentThread
        Thread { get; set; } =
            null!;
}

public sealed class
    GovernedRichTextCommentAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ThreadId { get; set; }

    public Guid? CommentId { get; set; }

    public Guid OrganizationId { get; set; }

    public string ResourceType { get; set; } =
        string.Empty;

    public Guid ResourceId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string FieldKey { get; set; } =
        string.Empty;

    public string EventType { get; set; } =
        string.Empty;

    public string MetadataJson { get; set; } =
        "{}";

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;

    public GovernedRichTextCommentThread
        Thread { get; set; } =
            null!;
}
