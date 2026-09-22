namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class CompliancePendingChangeBannerScopes
{
    public const string Workspace = "Workspace";
    public const string OverviewOnly = "OverviewOnly";

    public static string RequireValid(string? value) =>
        value is Workspace or OverviewOnly
            ? value
            : throw new ComplianceOperationsSettingsValidationException(
                "compliance.settings.alert_rules.banner_scope_invalid",
                "Pending change banner scope must be Workspace or OverviewOnly.");
}
