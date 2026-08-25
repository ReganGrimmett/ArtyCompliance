namespace Arty.Application.Calendar.Contracts;


public sealed record ReminderPreferenceReadModel
{

    public required Guid OrganizationId { get; init; }


    public bool AssessmentRemindersEnabled { get; init; }


    public bool EvidenceExpirationRemindersEnabled { get; init; }


    public bool PoamDeadlineRemindersEnabled { get; init; }


    public int DefaultReminderDaysBefore { get; init; }

}
