using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsPermissionCatalogTests
{
    [Fact]
    public void Every_granular_key_is_registered_and_unique()
    {
        var definitions = ComplianceOperationsPermissionCatalog.Definitions;
        Assert.Equal(97, definitions.Count);
        Assert.Equal(97, definitions.Select(value => value.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.All(definitions, value => Assert.True(ArtyPermissions.IsDefined(value.Key)));
        Assert.Equal(ArtyPermissions.All.Count, ArtyPermissions.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Every_action_requires_its_explicit_grant_and_workspace_entry()
    {
        foreach (var value in ComplianceOperationsPermissionCatalog.Definitions)
        {
            Assert.Contains(value.Key, value.RequiredPermissions);
            Assert.Contains(P.Workspace.View, value.RequiredPermissions);
            Assert.All(value.RequiredPermissions, key => Assert.True(ArtyPermissions.IsDefined(key)));
            Assert.True(ComplianceOperationsPermissionCatalog.IsGranted(value.RequiredPermissions, value.Key));
            Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(
                value.RequiredPermissions.Where(key => key != value.Key), value.Key));
        }
    }

    [Fact]
    public void Workspace_entry_never_implies_inventory_or_decision_permissions()
    {
        Assert.Equal(new[] { P.Workspace.View },
            ComplianceOperationsPermissionCatalog.EffectivePermissions(new[] { P.Workspace.View }));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(
            new[] { P.Workspace.View, "compliance.operations.manage", "*" }, P.ChangeReviews.Approve));
    }

    [Fact]
    public void View_does_not_imply_export_classification_confirmation_or_attestation()
    {
        var views = ComplianceOperationsPermissionCatalog.Definitions
            .Where(value => value.Key.EndsWith(".view")).Select(value => value.Key).ToArray();
        foreach (var action in new[] { P.Users.Export, P.Users.Classify, P.Devices.Reconcile,
            P.ServiceAccounts.Confirm, P.Software.AuthorizeProduct, P.ChangeReviews.Approve,
            P.ScheduledReviews.Attest })
            Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(views, action));
    }

    [Fact]
    public void Settings_sections_are_independent()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.SettingsAlertRules.Manage)!.RequiredPermissions;
        Assert.True(ComplianceOperationsPermissionCatalog.IsGranted(grants, P.SettingsAlertRules.Manage));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(grants, P.SettingsSoftwareRules.Manage));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(grants, P.Sources.Configure));
    }

    [Fact]
    public void Bulk_approval_requires_individual_approval()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.ChangeReviews.BulkApprove)!.RequiredPermissions;
        Assert.Contains(P.ChangeReviews.Approve, grants);
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(
            grants.Where(key => key != P.ChangeReviews.Approve), P.ChangeReviews.BulkApprove));
    }

    [Fact]
    public void Change_decision_requires_the_subject_area_review_right()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.ChangeReviews.Approve)!.RequiredPermissions
            .Concat(new[] { P.Users.View, P.Users.ReviewChanges }).ToArray();
        Assert.True(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ChangeReviews.Approve, "Users"));
        Assert.False(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ChangeReviews.Approve, "Devices"));
        Assert.False(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ChangeReviews.Approve, "Unknown"));
    }

    [Fact]
    public void Certification_and_change_review_are_independent()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.ScheduledReviews.Attest)!.RequiredPermissions
            .Concat(new[] { P.Users.View, P.Users.ReviewChanges }).ToArray();
        Assert.False(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ScheduledReviews.Attest, "Users"));
        Assert.True(ComplianceOperationsPermissionCatalog.CanAccessSubject(
            grants.Append(P.Users.Certify), P.ScheduledReviews.Attest, "Users"));
    }

    [Fact]
    public void Source_evidence_requires_subject_technical_visibility()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.ChangeReviews.ViewSourceEvidence)!.RequiredPermissions
            .Concat(new[] { P.Users.View }).ToArray();
        Assert.False(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ChangeReviews.ViewSourceEvidence, "Users"));
        Assert.True(ComplianceOperationsPermissionCatalog.CanAccessSubject(
            grants.Append(P.Users.ViewSourceDetails), P.ChangeReviews.ViewSourceEvidence, "Users"));
    }

    [Fact]
    public void Export_does_not_disclose_an_ungranted_subject()
    {
        var grants = ComplianceOperationsPermissionCatalog.Find(P.ChangeReviews.Export)!.RequiredPermissions
            .Concat(new[] { P.Devices.View }).ToArray();
        Assert.False(ComplianceOperationsPermissionCatalog.CanAccessSubject(grants, P.ChangeReviews.Export, "Devices"));
        Assert.True(ComplianceOperationsPermissionCatalog.CanAccessSubject(
            grants.Append(P.Devices.Export), P.ChangeReviews.Export, "Devices"));
    }

    [Fact]
    public void External_grant_ceilings_are_not_expanded_by_the_new_catalog()
    {
        foreach (var designation in Enum.GetValues<AccessDesignation>())
        {
            var granted = AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant, designation, ArtyPermissions.All);
            Assert.Empty(granted.Where(ComplianceOperationsPermissionCatalog.IsDefined));
        }
    }

    [Fact]
    public void Existing_role_store_remains_the_only_source_of_grants()
    {
        Assert.Empty(ComplianceOperationsPermissionCatalog.EffectivePermissions(null));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(new[] { "Owner", "Admin" }, P.Workspace.View));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(ArtyPermissions.All, "COMPLIANCE.OPERATIONS.VIEW"));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(ArtyPermissions.All, "compliance.operations.*"));
    }

    [Fact]
    public void Provider_self_and_portfolio_require_the_existing_provider_capability()
    {
        Assert.Contains(ArtyPermissions.ProviderOperations.View,
            ComplianceOperationsPermissionCatalog.Find(P.Workspace.ViewProviderSelf)!.RequiredPermissions);
        Assert.Contains(ArtyPermissions.ProviderOperations.View,
            ComplianceOperationsPermissionCatalog.Find(P.Workspace.ViewPortfolio)!.RequiredPermissions);
    }

    [Fact]
    public void Canonical_remediation_and_import_permissions_are_not_replaced()
    {
        Assert.Contains(ArtyPermissions.Finding.Create,
            ComplianceOperationsPermissionCatalog.Find(P.Software.MarkUnauthorized)!.RequiredPermissions);
        Assert.Contains(ArtyPermissions.Artifact.Reuse,
            ComplianceOperationsPermissionCatalog.Find(P.AssessmentImport.Import)!.RequiredPermissions);
        Assert.Contains(ArtyPermissions.Assessment.Manage,
            ComplianceOperationsPermissionCatalog.Find(P.AssessmentImport.Import)!.RequiredPermissions);
    }

    [Fact]
    public void Ordinary_viewing_excludes_technical_audit_and_alert_viewer_history()
    {
        var grants = new[] { P.Workspace.View, P.ChangeReviews.View, P.Audit.View };
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(grants, P.Audit.ViewAlertViewers));
        Assert.False(ComplianceOperationsPermissionCatalog.IsGranted(grants, P.Audit.ViewTechnical));
    }
}
