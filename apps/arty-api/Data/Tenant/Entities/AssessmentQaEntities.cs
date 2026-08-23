namespace Arty.Api.Data.Tenant.Entities;

public static class AssessmentQaStatuses
{
    public const string Pending = "Pending";
    public const string InReview = "InReview";
    public const string Completed = "Completed";
    public const string Returned = "Returned";
}

public sealed class AssessmentQaReview
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid? AssignedUserId { get; set; }

    public string Status { get; set; } =
        AssessmentQaStatuses.Pending;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public List<AssessmentQaComment> Comments { get; set; } = [];

    public List<AssessmentQaFlag> Flags { get; set; } = [];

    public List<AssessmentQaUpdateRequest> UpdateRequests { get; set; } = [];
}

public sealed class AssessmentQaComment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public Guid AuthorUserId { get; set; }

    public string Message { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentQaFlag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public string Category { get; set; } =
        string.Empty;

    public string Description { get; set; } =
        string.Empty;

    public bool Resolved { get; set; }
}

public sealed class AssessmentQaUpdateRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public Guid RequestedByUserId { get; set; }

    public string RequestType { get; set; } =
        string.Empty;

    public string Description { get; set; } =
        string.Empty;

    public bool Completed { get; set; }
}

public sealed class AssessmentQaHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ActorUserId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
