namespace Arty.Application.Frameworks;

public static class CmmcPolicyProfiles
{
    public const string Cmmc32Cfr170V1 =
        "CMMC-32CFR170-V1";
}

public static class CmmcAssessmentVersionRules
{
    public static bool RequiresCurrentPublishedVersion(
        string? frameworkLayer,
        string? frameworkProfile) =>
        string.Equals(
            frameworkLayer,
            FrameworkLayers.Authoritative,
            StringComparison.Ordinal) &&
        string.Equals(
            frameworkProfile,
            CmmcPolicyProfiles.Cmmc32Cfr170V1,
            StringComparison.Ordinal);

    public static bool CanCreateAgainstVersion(
        string? frameworkLayer,
        string? frameworkProfile,
        Guid? currentPublishedVersionId,
        Guid selectedVersionId)
    {
        if (selectedVersionId == Guid.Empty)
        {
            return false;
        }

        if (!RequiresCurrentPublishedVersion(
                frameworkLayer,
                frameworkProfile))
        {
            return true;
        }

        return
            currentPublishedVersionId.HasValue &&
            currentPublishedVersionId.Value ==
                selectedVersionId;
    }
}