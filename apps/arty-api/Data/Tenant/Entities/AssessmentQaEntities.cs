using System.ComponentModel.DataAnnotations.Schema;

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

    public DateTime? CompletedAtUtc { get; set; }

    public List<AssessmentQaComment> Comments { get; set; } = [];

    public List<AssessmentQaFlag> Flags { get; set; } = [];

    public List<AssessmentQaUpdateRequest> UpdateRequests { get; set; } = [];
    
    public List<AssessmentQaHistory> History { get; set; } = [];
}

public sealed class AssessmentQaComment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public Guid CreatedByUserId { get; set; }

    [NotMapped]
    public Guid AuthorUserId
    {
        get => CreatedByUserId;
        set => CreatedByUserId = value;
    }

    public string Message { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentQaFlag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public string Category { get; set; } =
        string.Empty;

    public string Description { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        string.Empty;

    [NotMapped]
    public Guid CreatedByUserId { get; set; }
}

public sealed class AssessmentQaUpdateRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentQaReviewId { get; set; }

    public Guid TargetId { get; set; }

    public string TargetType { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        string.Empty;

    public string Request { get; set; } =
        string.Empty;
}

public sealed class AssessmentQaHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? AssessmentQaReviewId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string Details { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}


