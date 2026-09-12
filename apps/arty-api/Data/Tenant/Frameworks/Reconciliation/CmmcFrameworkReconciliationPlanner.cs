using System.Text;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Frameworks;

namespace Arty.Api.Data.Tenant.Frameworks.Reconciliation;

public static class CmmcFrameworkReconciliationPlanner
{
    private static readonly Regex Whitespace =
        new(
            "\\s+",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static CmmcFrameworkReconciliationPlan Create(
        CmmcFrameworkWorkbook workbook,
        CmmcWorkbookValidationResult validation,
        CmmcBaselineFramework currentSpecification)
    {
        ArgumentNullException.ThrowIfNull(
            workbook);

        ArgumentNullException.ThrowIfNull(
            validation);

        ArgumentNullException.ThrowIfNull(
            currentSpecification);

        if (
            !string.Equals(
                currentSpecification.Code,
                CmmcFrameworkWorkbookConstants.FrameworkCode,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Reconciliation requires the existing '{CmmcFrameworkWorkbookConstants.FrameworkCode}' canonical specification.");
        }

        var canonicalFrameworkId =
            BuiltInCmmcFrameworkCatalog
                .DeterministicGuid(
                    $"framework:{currentSpecification.Key}");

        var currentVersionId =
            BuiltInCmmcFrameworkCatalog
                .DeterministicGuid(
                    $"version:{currentSpecification.Key}:release:{currentSpecification.ReleaseKey}");

        var existingDomains =
            currentSpecification.Requirements
                .GroupBy(
                    x =>
                        x.FamilyCode,
                    StringComparer.Ordinal)
                .ToDictionary(
                    x =>
                        x.Key,
                    x =>
                        x.First()
                            .FamilyName,
                    StringComparer.Ordinal);

        var incomingDomains =
            workbook.Domains
                .ToDictionary(
                    x =>
                        x.Abbreviation,
                    x =>
                        x.Name,
                    StringComparer.Ordinal);

        var existingControls =
            currentSpecification.Requirements
                .ToDictionary(
                    x =>
                        x.Code,
                    StringComparer.Ordinal);

        var incomingControls =
            workbook.Controls
                .ToDictionary(
                    x =>
                        x.FullControlId,
                    StringComparer.Ordinal);

        var existingObjectives =
            currentSpecification.Requirements
                .SelectMany(
                    requirement =>
                        requirement.Objectives)
                .ToDictionary(
                    x =>
                        x.Code,
                    StringComparer.Ordinal);

        var incomingObjectives =
            workbook.Objectives
                .ToDictionary(
                    x =>
                        x.FullObjectiveId,
                    StringComparer.Ordinal);

        var domains =
            Counts(
                existingDomains.Keys,
                incomingDomains.Keys,
                matchedKey =>
                    !Equivalent(
                        existingDomains[matchedKey],
                        incomingDomains[matchedKey]));

        var controls =
            Counts(
                existingControls.Keys,
                incomingControls.Keys,
                matchedKey =>
                {
                    var existing =
                        existingControls[matchedKey];

                    var incoming =
                        incomingControls[matchedKey];

                    return
                        !Equivalent(
                            existing.Description,
                            incoming.ControlStatement) ||
                        !Equivalent(
                            existing.Title,
                            incoming.ControlTitle);
                });

        var objectives =
            Counts(
                existingObjectives.Keys,
                incomingObjectives.Keys,
                matchedKey =>
                {
                    var existing =
                        existingObjectives[matchedKey];

                    var incoming =
                        incomingObjectives[matchedKey];

                    return
                        !Equivalent(
                            existing.Description,
                            incoming.ObjectiveStatement);
                });

        var notes =
            new List<string>
            {
                "Canonical FrameworkId is derived from the existing CMMC framework key. No replacement logical Framework is planned.",
                "Framework Version identity remains release-specific and historical versions are not rewritten.",
                "Domain reconciliation uses Domain Abbreviation.",
                "Control reconciliation uses Full Control ID.",
                "Objective reconciliation uses Full Objective ID.",
                "Runtime tenant usage impact is intentionally not fabricated by this source-only planner; it must be projected from the tenant database before activation."
            };

        if (
            !validation.SourceAlignmentValidated)
        {
            notes.Add(
                "Discussion/Further Discussion authoritative source alignment is still pending Step 238C.");
        }

        var safeToStage =
            validation.CanActivate;

        return new CmmcFrameworkReconciliationPlan(
            currentSpecification.Code,
            currentSpecification.Key,
            canonicalFrameworkId,
            currentSpecification.ReleaseKey,
            currentVersionId,
            domains,
            controls,
            objectives,
            FrameworkIdentityPreserved:
                true,
            CreatesDuplicateLogicalFramework:
                false,
            SourceAlignmentValidated:
                validation.SourceAlignmentValidated,
            SafeToStage:
                safeToStage,
            Status:
                safeToStage
                    ? "SAFE TO STAGE"
                    : "REQUIRES REVIEW",
            Notes:
                notes);
    }

    public static string BuildReport(
        CmmcFrameworkReconciliationPlan plan)
    {
        ArgumentNullException.ThrowIfNull(
            plan);

        var builder =
            new StringBuilder();

        builder.AppendLine(
            "CMMC Framework Reconciliation");

        builder.AppendLine();
        builder.AppendLine(
            "Canonical FrameworkId");

        builder.AppendLine(
            plan.CanonicalFrameworkId
                .ToString());

        builder.AppendLine();
        builder.AppendLine(
            "Canonical Framework Key");

        builder.AppendLine(
            plan.FrameworkKey);

        builder.AppendLine();
        builder.AppendLine(
            "Current Framework Version");

        builder.AppendLine(
            plan.CurrentFrameworkVersionId
                .ToString());

        builder.AppendLine();
        builder.AppendLine(
            "Incoming Dataset");

        builder.AppendLine(
            "CMMC Level 2 Rev 2");

        AppendCount(
            builder,
            "DOMAINS",
            plan.Domains);

        AppendCount(
            builder,
            "CONTROLS",
            plan.Controls);

        AppendCount(
            builder,
            "OBJECTIVES",
            plan.Objectives);

        builder.AppendLine();
        builder.AppendLine(
            "IDENTITY");

        builder.AppendLine(
            $"Framework identity preserved : {YesNo(plan.FrameworkIdentityPreserved)}");

        builder.AppendLine(
            $"Duplicate logical Framework   : {YesNo(plan.CreatesDuplicateLogicalFramework)}");

        builder.AppendLine();
        builder.AppendLine(
            "SOURCE ALIGNMENT");

        builder.AppendLine(
            plan.SourceAlignmentValidated
                ? "VALIDATED"
                : "REQUIRED");

        builder.AppendLine();
        builder.AppendLine(
            "RUNTIME DOWNSTREAM IMPACT");

        builder.AppendLine(
            "PENDING TENANT-DATABASE IMPACT PROJECTION");

        builder.AppendLine();
        builder.AppendLine(
            "STATUS");

        builder.AppendLine(
            plan.Status);

        builder.AppendLine();
        builder.AppendLine(
            "NOTES");

        foreach (var note in plan.Notes)
        {
            builder.Append("- ");
            builder.AppendLine(
                note);
        }

        return builder.ToString();
    }

    private static CmmcReconciliationCount Counts(
        IEnumerable<string> existingKeys,
        IEnumerable<string> incomingKeys,
        Func<string, bool> contentChanged)
    {
        var existing =
            existingKeys.ToHashSet(
                StringComparer.Ordinal);

        var incoming =
            incomingKeys.ToHashSet(
                StringComparer.Ordinal);

        var matched =
            existing
                .Intersect(
                    incoming,
                    StringComparer.Ordinal)
                .OrderBy(
                    x => x,
                    StringComparer.Ordinal)
                .ToArray();

        return new CmmcReconciliationCount(
            Existing:
                existing.Count,
            Incoming:
                incoming.Count,
            Matched:
                matched.Length,
            Create:
                incoming.Except(
                        existing,
                        StringComparer.Ordinal)
                    .Count(),
            ContentUpdate:
                matched.Count(
                    contentChanged),
            Missing:
                existing.Except(
                        incoming,
                        StringComparer.Ordinal)
                    .Count());
    }

    private static bool Equivalent(
        string? left,
        string? right)
    {
        return string.Equals(
            Normalize(
                left),
            Normalize(
                right),
            StringComparison.Ordinal);
    }

    private static string Normalize(
        string? value)
    {
        return Whitespace
            .Replace(
                value?.Trim() ??
                    string.Empty,
                " ");
    }

    private static void AppendCount(
        StringBuilder builder,
        string label,
        CmmcReconciliationCount value)
    {
        builder.AppendLine();
        builder.AppendLine(
            label);

        builder.AppendLine(
            $"Existing       {value.Existing}");

        builder.AppendLine(
            $"Incoming       {value.Incoming}");

        builder.AppendLine(
            $"Matched        {value.Matched}");

        builder.AppendLine(
            $"Create         {value.Create}");

        builder.AppendLine(
            $"Content Update {value.ContentUpdate}");

        builder.AppendLine(
            $"Missing        {value.Missing}");
    }

    private static string YesNo(
        bool value) =>
        value
            ? "YES"
            : "NO";
}
