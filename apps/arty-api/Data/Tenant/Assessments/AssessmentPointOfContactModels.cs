namespace Arty.Api.Data.Tenant.Assessments;

public sealed record
    CreateOrganizationContactRequest(
        string DisplayName,
        string? Email,
        string? Phone,
        string? Title);

public sealed record OrganizationContactResult(
    Guid Id,
    Guid OrganizationId,
    string DisplayName,
    string? Email,
    string? Phone,
    string? Title,
    bool IsActive,
    Guid ConcurrencyToken);

public sealed record
    AssessmentPointOfContactUserOption(
        Guid UserId,
        string DisplayName,
        string? Email);

public sealed record
    AssessmentPointOfContactSelection(
        Guid? ArtyUserId,
        Guid? OrganizationContactId,
        bool IsPrimary);

public sealed record
    ReplaceAssessmentPointsOfContactRequest(
        Guid ExpectedConcurrencyToken,
        IReadOnlyList<
            AssessmentPointOfContactSelection>
            PointsOfContact);

public sealed record
    AssessmentPointOfContactResult(
        Guid AssignmentId,
        string Source,
        Guid? ArtyUserId,
        Guid? OrganizationContactId,
        string DisplayName,
        string? Email,
        string? Phone,
        string? Title,
        bool IsPrimary,
        DateTime AssignedAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentPointOfContactWorkspaceResult(
        Guid AssessmentId,
        IReadOnlyList<
            AssessmentPointOfContactResult>
            PointsOfContact,
        int VersionNumber,
        Guid ConcurrencyToken);

internal sealed record
    AssessmentPointOfContactResolvedSelection(
        Guid? ArtyUserId,
        Guid? OrganizationContactId,
        string DisplayName,
        string? Email,
        string? Phone,
        string? Title,
        bool IsPrimary);

internal sealed record
    AssessmentPointOfContactTenantAssignment(
        Guid AssignmentId,
        Guid? ArtyUserId,
        Guid? OrganizationContactId,
        string DisplayName,
        string? Email,
        string? Phone,
        string? Title,
        bool IsPrimary,
        DateTime AssignedAtUtc,
        Guid ConcurrencyToken);

internal sealed record
    AssessmentPointOfContactTenantSnapshot(
        Guid AssessmentId,
        bool IsFinalized,
        IReadOnlyList<
            AssessmentPointOfContactTenantAssignment>
            PointsOfContact,
        int VersionNumber,
        Guid ConcurrencyToken);