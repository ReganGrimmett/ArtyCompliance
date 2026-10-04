using System.Collections.Frozen;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Application.Artimation;

/// <summary>
/// Metadata and prerequisite relationships for granular Artimation
/// permissions. This is not a grant store. Actual user grants remain
/// canonical role_permissions rows represented by RolePermission entities
/// and resolved through the active security context.
/// </summary>
public sealed record ArtimationPermissionDefinition(
    string Key,
    string Area,
    string Label,
    IReadOnlyList<string> RequiredPermissions);

/// <summary>
/// Reusable permission presets for configurable Arty roles. A bundle
/// never grants authority by itself and no authorization decision may
/// depend on a role name.
/// </summary>
public sealed record ArtimationPermissionBundleDefinition(
    string StableKey,
    string Label,
    string Description,
    IReadOnlyList<string> Permissions);

public static class ArtimationPermissionCatalog
{
    // STEP241C2_GRANULAR_PERMISSION_CATALOG

    public static IReadOnlyList<ArtimationPermissionDefinition>
        Definitions { get; } =
        Array.AsReadOnly(
            new[]
            {
                Define(
                    P.Automation.View,
                    "Automation",
                    "View Artifact automation",
                    P.Automation.View),

                Define(
                    P.Automation.Edit,
                    "Automation",
                    "Edit Artifact automation",
                    P.Automation.Edit,
                    P.Automation.View),

                Define(
                    P.Automation.Publish,
                    "Automation",
                    "Publish automation versions",
                    P.Automation.Publish,
                    P.Automation.View),

                Define(
                    P.Automation.Activate,
                    "Automation",
                    "Activate automation",
                    P.Automation.Activate,
                    P.Automation.View),

                Define(
                    P.Automation.Deactivate,
                    "Automation",
                    "Deactivate automation",
                    P.Automation.Deactivate,
                    P.Automation.View),

                Define(
                    P.Script.View,
                    "Scripts",
                    "View governed scripts",
                    P.Script.View),

                Define(
                    P.Script.Create,
                    "Scripts",
                    "Create governed scripts",
                    P.Script.Create,
                    P.Script.View,
                    P.Automation.Edit),

                Define(
                    P.Script.Edit,
                    "Scripts",
                    "Edit governed scripts",
                    P.Script.Edit,
                    P.Script.View,
                    P.Automation.Edit),

                Define(
                    P.Script.Validate,
                    "Scripts",
                    "Validate governed script drafts",
                    P.Script.Validate,
                    P.Script.View),

                Define(
                    P.Script.Test,
                    "Scripts",
                    "Run governed script test executions",
                    P.Script.Test,
                    P.Script.View,
                    P.Script.Validate,
                    P.Validation.Test),

                Define(
                    P.Script.Publish,
                    "Scripts",
                    "Publish immutable governed script versions",
                    P.Script.Publish,
                    P.Script.View,
                    P.Automation.Publish),

                Define(
                    P.Script.Retire,
                    "Scripts",
                    "Retire governed scripts",
                    P.Script.Retire,
                    P.Script.View,
                    P.Automation.Deactivate),

                Define(
                    P.Script.Execute,
                    "Scripts",
                    "Execute governed scripts",
                    P.Script.Execute,
                    P.Script.View),

                Define(P.Connection.View, "Connections", "View target Connections", P.Connection.View),
                Define(P.Connection.Create, "Connections", "Create target Connections", P.Connection.Create, P.Connection.View),
                Define(P.Connection.Validate, "Connections", "Validate Connection configuration", P.Connection.Validate, P.Connection.View),
                Define(P.Connection.Publish, "Connections", "Publish immutable Connection versions", P.Connection.Publish, P.Connection.View),
                Define(P.Connection.Activate, "Connections", "Activate target Connections", P.Connection.Activate, P.Connection.View),
                Define(P.Connection.Disable, "Connections", "Disable target Connections", P.Connection.Disable, P.Connection.View),
                Define(P.Connection.Retire, "Connections", "Retire target Connections", P.Connection.Retire, P.Connection.View),
                Define(
                    P.Validation.Manage,
                    "Validation",
                    "Manage validation policy",
                    P.Validation.Manage,
                    P.Automation.View),

                Define(
                    P.Validation.Test,
                    "Validation",
                    "Run validation and test executions",
                    P.Validation.Test,
                    P.Automation.View),

                Define(
                    P.Schedule.Manage,
                    "Schedules",
                    "Manage collection schedules",
                    P.Schedule.Manage,
                    P.Automation.View),

                Define(
                    P.Schedule.Pause,
                    "Schedules",
                    "Pause schedules",
                    P.Schedule.Pause,
                    P.Automation.View),

                Define(
                    P.Schedule.Resume,
                    "Schedules",
                    "Resume schedules",
                    P.Schedule.Resume,
                    P.Automation.View),

                Define(
                    P.Collection.Collect,
                    "Collection",
                    "Run assessed collection",
                    P.Collection.Collect),

                Define(
                    P.Collection.BulkCollect,
                    "Collection",
                    "Run bulk assessed collection",
                    P.Collection.BulkCollect,
                    P.Collection.Collect),

                Define(
                    P.Runs.View,
                    "Runs",
                    "View collection runs",
                    P.Runs.View),

                Define(
                    P.Runs.ViewDiagnostics,
                    "Runs",
                    "View run diagnostics",
                    P.Runs.ViewDiagnostics,
                    P.Runs.View),

                Define(
                    P.Runs.Cancel,
                    "Runs",
                    "Cancel eligible runs",
                    P.Runs.Cancel,
                    P.Runs.View),

                Define(
                    P.Runs.Retry,
                    "Runs",
                    "Retry eligible failed runs",
                    P.Runs.Retry,
                    P.Runs.View),

                Define(
                    P.Runs.Rerun,
                    "Runs",
                    "Re-run completed executions",
                    P.Runs.Rerun,
                    P.Runs.View),

                // STEP241D5EC_REVIEW_PERMISSION_CATALOG
                Define(
                    P.HumanReview.View,
                    "Human Review",
                    "View human-review requests and decisions",
                    P.HumanReview.View,
                    P.Runs.View),

                Define(
                    P.HumanReview.Continue,
                    "Human Review",
                    "Continue eligible workflows after human review",
                    P.HumanReview.Continue,
                    P.HumanReview.View,
                    P.Runs.View,
                    P.Collection.Collect),

                Define(
                    P.HumanReview.Reject,
                    "Human Review",
                    "Reject pending human reviews",
                    P.HumanReview.Reject,
                    P.HumanReview.View,
                    P.Runs.View),

                Define(
                    P.Evidence.View,
                    "Evidence",
                    "View Artimation evidence",
                    P.Evidence.View),

                Define(
                    P.Evidence.Download,
                    "Evidence",
                    "Download Artimation evidence",
                    P.Evidence.Download,
                    P.Evidence.View),

                Define(
                    P.Audit.View,
                    "Audit",
                    "View Artimation audit activity",
                    P.Audit.View),

                Define(
                    P.Audit.Export,
                    "Audit",
                    "Export Artimation audit activity",
                    P.Audit.Export,
                    P.Audit.View),

                Define(
                    P.Runner.Admin,
                    "Runner Administration",
                    "Administer privileged Artimation runners",
                    P.Runner.Admin)
            });

    public static IReadOnlyList<ArtimationPermissionBundleDefinition>
        Bundles { get; } =
        Array.AsReadOnly(
            new[]
            {
                Bundle(
                    "viewer",
                    "Artimation Viewer",
                    "Read configuration, runs, evidence, and audit activity.",
                    P.Automation.View,
                    P.Script.View,
                    P.Runs.View,
                    P.Evidence.View,
                    P.Audit.View),

                Bundle(
                    "author",
                    "Artimation Author",
                    "Author workflows, scripts, validation, and test executions.",
                    P.Automation.View,
                    P.Automation.Edit,
                    P.Script.View,
                    P.Script.Create,
                    P.Script.Edit,
                    P.Script.Validate,
                    P.Script.Test,
                    P.Validation.Manage,
                    P.Validation.Test),

                Bundle(
                    "publisher",
                    "Artimation Publisher",
                    "Publish and control activation of governed automation.",
                    P.Automation.View,
                    P.Automation.Edit,
                    P.Script.View,
                    P.Script.Edit,
                    P.Script.Validate,
                    P.Script.Test,
                    P.Script.Publish,
                    P.Script.Retire,
                    P.Validation.Manage,
                    P.Validation.Test,
                    P.Automation.Publish,
                    P.Automation.Activate,
                    P.Automation.Deactivate),

                Bundle(
                    "operator",
                    "Artimation Operator",
                    "Run collections and manage eligible execution operations.",
                    P.Automation.View,
                    P.Script.View,
                    P.Script.Execute,
                    P.Collection.Collect,
                    P.Collection.BulkCollect,
                    P.Runs.View,
                    P.Runs.ViewDiagnostics,
                    P.Runs.Cancel,
                    P.Runs.Retry,
                    P.Runs.Rerun,
                    P.Evidence.View,
                    P.Evidence.Download,
                    P.Audit.View),

                Bundle(
                    "scheduler",
                    "Artimation Scheduler",
                    "Manage, pause, and resume governed schedules.",
                    P.Automation.View,
                    P.Runs.View,
                    P.Schedule.Manage,
                    P.Schedule.Pause,
                    P.Schedule.Resume),

                Bundle(
                    "connection-admin",
                    "Artimation Connection Administrator",
                    "Manage target Connection configuration and lifecycle through explicit capabilities.",
                    P.Connection.View, P.Connection.Create, P.Connection.Validate,
                    P.Connection.Publish, P.Connection.Activate, P.Connection.Disable, P.Connection.Retire),
                // Metadata only; no role assignment or legacy backfill.
                Bundle(
                    "human-reviewer",
                    "Artimation Human Reviewer",
                    "Review and decide eligible suspended workflows without approving evidence or administering runners.",
                    P.Runs.View,
                    P.HumanReview.View,
                    P.HumanReview.Continue,
                    P.HumanReview.Reject,
                    P.Collection.Collect),

                Bundle(
                    "runner-admin",
                    "Artimation Runner Administrator",
                    "Administer privileged runner infrastructure.",
                    P.Automation.View,
                    P.Runs.View,
                    P.Runs.ViewDiagnostics,
                    P.Audit.View,
                    P.Audit.Export,
                    P.Runner.Admin)
            });

    public static IReadOnlyList<string>
        GranularPermissions { get; } =
        Array.AsReadOnly(
            Definitions
                .Select(
                    value =>
                        value.Key)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray());

    private static readonly
        FrozenDictionary<
            string,
            ArtimationPermissionDefinition>
        ByKey =
            Definitions.ToFrozenDictionary(
                value =>
                    value.Key,
                StringComparer.Ordinal);

    private static readonly
        FrozenDictionary<
            string,
            ArtimationPermissionBundleDefinition>
        BundleByKey =
            Bundles.ToFrozenDictionary(
                value =>
                    value.StableKey,
                StringComparer.Ordinal);

    public static bool IsDefined(
        string? permission) =>
        permission is not null &&
        ByKey.ContainsKey(
            permission);

    public static ArtimationPermissionDefinition?
        Find(
            string? permission) =>
        permission is not null &&
        ByKey.TryGetValue(
            permission,
            out var definition)
            ? definition
            : null;

    public static bool IsGranted(
        IEnumerable<string>? permissions,
        string? permission)
    {
        var definition =
            Find(
                permission);

        if (
            definition is null ||
            permissions is null)
        {
            return false;
        }

        var granted =
            permissions.ToHashSet(
                StringComparer.Ordinal);

        return definition
            .RequiredPermissions
            .All(
                granted.Contains);
    }

    public static IReadOnlyList<string>
        EffectivePermissions(
            IEnumerable<string>? permissions)
    {
        var granted =
            (
                permissions ??
                Array.Empty<string>()
            )
            .ToHashSet(
                StringComparer.Ordinal);

        return Array.AsReadOnly(
            Definitions
                .Where(
                    value =>
                        value.RequiredPermissions
                            .All(
                                granted.Contains))
                .Select(
                    value =>
                        value.Key)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    public static ArtimationPermissionBundleDefinition?
        FindBundle(
            string? stableKey) =>
        stableKey is not null &&
        BundleByKey.TryGetValue(
            stableKey,
            out var bundle)
            ? bundle
            : null;

    private static ArtimationPermissionDefinition
        Define(
            string key,
            string area,
            string label,
            params string[] requiredPermissions) =>
        new(
            key,
            area,
            label,
            Array.AsReadOnly(
                requiredPermissions));

    private static ArtimationPermissionBundleDefinition
        Bundle(
            string stableKey,
            string label,
            string description,
            params string[] permissions) =>
        new(
            stableKey,
            label,
            description,
            Array.AsReadOnly(
                permissions
                    .Distinct(
                        StringComparer.Ordinal)
                    .ToArray()));
}
