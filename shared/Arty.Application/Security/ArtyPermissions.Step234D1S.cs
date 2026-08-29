namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class AssessmentObjective
    {
        public const string View =
            "assessment.objective.view";

        public const string EditPreparationStatus =
            "assessment.objective.preparation.edit";

        public const string EditTrendingDetermination =
            "assessment.objective.trending.edit";

        public const string EditImplementationStatement =
            "assessment.objective.implementation.edit";

        public const string EditSummaryNotes =
            "assessment.objective.notes.edit";

        public const string EditC3PaoEvidenceStatus =
            "assessment.objective.c3pao.evidence.edit";

        public const string SetFinalDetermination =
            "assessment.objective.c3pao.determine";

        public const string EditC3PaoAssessmentNotes =
            "assessment.objective.c3pao.notes.edit";

        public const string ViewHistory =
            "assessment.objective.history.view";
    }
}