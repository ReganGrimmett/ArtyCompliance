namespace Arty.Application.Reporting.Contracts;


public sealed record ReportingSnapshotReadModel
{

    public required Guid SnapshotId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string SnapshotType { get; init; }


    public required string PayloadVersion { get; init; }


    public required DateTime CreatedAtUtc { get; init; }


    public required string PayloadHash { get; init; }

}
