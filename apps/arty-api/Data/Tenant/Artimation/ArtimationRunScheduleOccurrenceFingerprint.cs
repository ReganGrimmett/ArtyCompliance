using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

internal static class ArtimationRunScheduleOccurrenceFingerprint
{
    internal static string Compute(ArtimationRunScheduleOccurrence value) => ArtimationFingerprint.ComputeObject(new
    {
        SchemaVersion = 1, value.Id, value.TargetOrganizationId, value.ScheduleId, value.ScheduleVersionId,
        value.ScheduleFingerprint, value.EvaluationFromUtc, value.ScheduledForUtc, value.SkippedThroughUtc,
        value.RangeDisposition, value.Outcome, value.NextOccurrenceUtc, value.PreviousScheduleConcurrencyToken,
        value.ResultScheduleConcurrencyToken, value.RequestedByUserId, value.ActorOrganizationId,
        value.AccessPath, value.Designation, value.AccessGrantId, value.RunAdmissionId, value.ExecutionBindingId,
        value.JobId, value.CreatedAtUtc
    });
    internal static string Request(string manualRequestFingerprint, Guid scheduleId, Guid versionId,
        string scheduleFingerprint, DateTime dueUtc) => ArtimationFingerprint.ComputeObject(new
    {
        SchemaVersion = 1, OperationKind = "Scheduled", ScheduleId = scheduleId, ScheduleVersionId = versionId,
        ScheduleFingerprint = scheduleFingerprint, ScheduledForUtc = dueUtc, RequestFingerprint = manualRequestFingerprint
    });
    internal static string Key(Guid target, Guid versionId, DateTime dueUtc) => "schedule." + ArtimationFingerprint.ComputeObject(new
        { SchemaVersion = 1, TargetOrganizationId = target, ScheduleVersionId = versionId, ScheduledForUtc = dueUtc });
}