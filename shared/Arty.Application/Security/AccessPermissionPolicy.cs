using Arty.Domain.Security;

namespace Arty.Application.Security;

public static class AccessPermissionPolicy
{
    private static readonly IReadOnlySet<string>
        ExternalReadOnlyPermissions =
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions.Organization.View,

                    ArtyPermissions.Assessment.View,

                    ArtyPermissions.Framework.View,

                    ArtyPermissions.Artifact.View,
                    ArtyPermissions.Artifact.Download,

                    ArtyPermissions.Report.View,

                    ArtyPermissions.Document.View,
                    ArtyPermissions.Ssp.View,

                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Poam.View,

                    ArtyPermissions.Calendar.View,
                    ArtyPermissions.Work.View,
                    ArtyPermissions.Readiness.View,

                    ArtyPermissions.AssessmentExecution.View,
                    ArtyPermissions.AssessmentObjective.View,
                    ArtyPermissions.AssessmentObjective.ViewHistory,
                    ArtyPermissions.Applicability.View,

                    ArtyPermissions.Assurance.View,

                    ArtyPermissions.Search.View,

                    ArtyPermissions.Notification.View,
                    ArtyPermissions.Notification.Manage,

                    ArtyPermissions.Productivity.View,
                    ArtyPermissions.Productivity.Manage
                },
                StringComparer.Ordinal);

    private static readonly IReadOnlySet<string>
        ExternalAssessorPermissions =
            new HashSet<string>(
                ExternalReadOnlyPermissions
                    .Concat(
                        new[]
                        {
                            ArtyPermissions
                                .AssessmentExecution
                                .Determine,
                            ArtyPermissions
                                .AssessmentObjective
                                .EditC3PaoEvidenceStatus,
                            ArtyPermissions
                                .AssessmentObjective
                                .SetFinalDetermination,
                            ArtyPermissions
                                .AssessmentObjective
                                .EditC3PaoAssessmentNotes,

                            ArtyPermissions
                                .Assurance
                                .Comment,

                            ArtyPermissions
                                .Assurance
                                .Review
                        }),
                StringComparer.Ordinal);

    private static readonly IReadOnlySet<string>
        ExternalConsultantPermissions =
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions.Organization.View,

                    ArtyPermissions.Assessment.View,
                    ArtyPermissions.Assessment.Create,
                    ArtyPermissions.Assessment.Manage,

                    ArtyPermissions.Framework.View,

                    ArtyPermissions.Artifact.View,
                    ArtyPermissions.Artifact.Download,
                    ArtyPermissions.Artifact.Upload,
                    ArtyPermissions.Artifact.Reuse,

                    ArtyPermissions.Report.View,
                    ArtyPermissions.Report.Export,

                    ArtyPermissions.Document.View,
                    ArtyPermissions.Document.Create,
                    ArtyPermissions.Document.Manage,
                    ArtyPermissions.Document.Upload,
                    ArtyPermissions.Document.Export,

                    ArtyPermissions.Ssp.View,
                    ArtyPermissions.Ssp.Edit,
                    ArtyPermissions.Ssp.Generate,

                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Finding.Create,
                    ArtyPermissions.Finding.Manage,

                    ArtyPermissions.Poam.View,
                    ArtyPermissions.Poam.Create,
                    ArtyPermissions.Poam.Manage,

                    ArtyPermissions.Calendar.View,
                    ArtyPermissions.Calendar.Create,
                    ArtyPermissions.Calendar.Manage,

                    ArtyPermissions.Work.View,
                    ArtyPermissions.Work.Create,
                    ArtyPermissions.Work.Manage,
                    ArtyPermissions.Work.Assign,

                    ArtyPermissions.Readiness.View,
                    ArtyPermissions.Readiness.Recalculate,

                    ArtyPermissions.AssessmentExecution.View,
                    ArtyPermissions.AssessmentObjective.View,
                    ArtyPermissions.AssessmentObjective.ViewHistory,
                    ArtyPermissions.AssessmentExecution.Edit,
                    ArtyPermissions.AssessmentObjective.EditPreparationStatus,
                    ArtyPermissions.AssessmentObjective.EditTrendingDetermination,
                    ArtyPermissions.AssessmentObjective.EditImplementationStatement,
                    ArtyPermissions.AssessmentObjective.EditSummaryNotes,

                    ArtyPermissions.Applicability.View,
                    ArtyPermissions.Applicability.ManageScope,

                    ArtyPermissions.Assurance.View,
                    ArtyPermissions.Assurance.Comment,

                    ArtyPermissions.Search.View,

                    ArtyPermissions.Notification.View,
                    ArtyPermissions.Notification.Manage,

                    ArtyPermissions.Productivity.View,
                    ArtyPermissions.Productivity.Manage
                },
                StringComparer.Ordinal);

    private static readonly IReadOnlySet<string>
        ExternalReviewerPermissions =
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions.Organization.View,

                    ArtyPermissions.Assessment.View,

                    ArtyPermissions.Framework.View,

                    ArtyPermissions.Artifact.View,
                    ArtyPermissions.Artifact.Download,
                    ArtyPermissions.Artifact.Review,

                    ArtyPermissions.Report.View,

                    ArtyPermissions.Document.View,
                    ArtyPermissions.Document.Review,

                    ArtyPermissions.Ssp.View,
                    ArtyPermissions.Ssp.Review,

                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Finding.Review,

                    ArtyPermissions.Poam.View,
                    ArtyPermissions.Poam.Validate,

                    ArtyPermissions.Calendar.View,
                    ArtyPermissions.Work.View,
                    ArtyPermissions.Readiness.View,

                    ArtyPermissions.AssessmentExecution.View,
                    ArtyPermissions.AssessmentObjective.View,
                    ArtyPermissions.AssessmentObjective.ViewHistory,
                    ArtyPermissions.Applicability.View,

                    ArtyPermissions.Assurance.View,
                    ArtyPermissions.Assurance.Comment,
                    ArtyPermissions.Assurance.Review,

                    ArtyPermissions.Search.View,

                    ArtyPermissions.Notification.View,
                    ArtyPermissions.Notification.Manage,

                    ArtyPermissions.Productivity.View,
                    ArtyPermissions.Productivity.Manage
                },
                StringComparer.Ordinal);

    public static IReadOnlySet<string> Apply(
        AccessPath accessPath,
        AccessDesignation? designation,
        IEnumerable<string> rolePermissions)
    {
        var effectivePermissions =
            rolePermissions
                .Where(ArtyPermissions.IsDefined)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (
            accessPath ==
                AccessPath.DirectMember ||
            accessPath ==
                AccessPath.ProviderDelegated)
        {
            return effectivePermissions;
        }

        if (
            accessPath !=
                AccessPath.ExternalGrant ||
            !designation.HasValue)
        {
            return new HashSet<string>(
                StringComparer.Ordinal);
        }

        var ceiling =
            designation.Value switch
            {
                AccessDesignation.Assessor =>
                    ExternalAssessorPermissions,

                AccessDesignation.Consultant =>
                    ExternalConsultantPermissions,

                AccessDesignation.Reviewer =>
                    ExternalReviewerPermissions,

                AccessDesignation.Other =>
                    ExternalReadOnlyPermissions,

                _ =>
                    new HashSet<string>(
                        StringComparer.Ordinal)
            };

        effectivePermissions.IntersectWith(
            ceiling);

        return effectivePermissions;
    }

    public static bool IsValidExternalGrantShape(
        AccessDesignation? designation,
        Guid? actorOrganizationId,
        Guid? organizationRelationshipId)
    {
        return
            designation.HasValue &&
            !actorOrganizationId.HasValue &&
            !organizationRelationshipId.HasValue;
    }
}