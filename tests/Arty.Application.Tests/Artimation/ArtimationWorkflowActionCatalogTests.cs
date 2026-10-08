using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkflowActionCatalogTests
{
    [Fact]
    public void Frame_scope_is_optional_typed_and_available_only_for_supported_selector_actions()
    {
        foreach (var action in ArtimationWorkflowActionCatalog.All.Where(x => x.ActionType.StartsWith("browser.", StringComparison.Ordinal)))
        {
            var frame = action.Inputs.SingleOrDefault(x => x.Name == "frameSelector");
            if (frame is not null)
            { Assert.NotNull(frame); Assert.False(frame.Required); Assert.Equal("string", frame.ValueType); Assert.Equal(2000, frame.MaximumLength); }
            else Assert.False(action.Version == 2 && action.Inputs.Any(input => input.Name == "selector"));
        }
    }

    [Fact]
    public void Catalog_contains_all_required_categories()
    {
        var categories =
            ArtimationWorkflowActionCatalog.All
                .Select(
                    value =>
                        value.Category)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Equal(
            ArtimationWorkflowActionCategories.All,
            categories);
    }

    [Fact]
    public void Action_version_identities_are_unique()
    {
        var identities =
            ArtimationWorkflowActionCatalog.All
                .Select(
                    value =>
                        $"{value.ActionType}:{value.Version}")
                .ToArray();

        Assert.Equal(
            identities.Length,
            identities
                .Distinct(
                    StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void Catalog_has_expected_canonical_cardinality()
    {
        Assert.Equal(
            71,
            ArtimationWorkflowActionCatalog.All.Count);
    }

    [Fact]
    public void Primary_browser_authoring_uses_human_readable_semantic_inputs()
    {
        var primary = ArtimationWorkflowActionCatalog.All
            .Where(action => action.Category == ArtimationWorkflowActionCategories.Browser && action.IsPrimaryAuthoring)
            .ToArray();

        Assert.Contains(primary, action => action.ActionType == "browser.authenticate-microsoft" && action.Version == 2 &&
            action.Inputs.Any(input => input.Name == "destination" && input.DisplayLabel == "Microsoft URL"));
        Assert.Contains(primary, action => action.ActionType == "browser.click" && action.Version == 4 &&
            action.Inputs.Any(input => input.Name == "target" && input.DisplayLabel == "What should ARTY click?") &&
            action.Inputs.Single(input => input.Name == "selection").Options!.SequenceEqual(
                ["Require one visible match", "Topmost visible", "Bottommost visible", "Leftmost visible", "Rightmost visible"]));
        Assert.Contains(primary, action => action.ActionType == "browser.conditional-access.open-setting" && action.Version == 2 &&
            action.ServiceTypePrefixes.SequenceEqual(["browser.microsoft-entra"]) &&
            action.Inputs.Single(input => input.Name == "section").Options!.SequenceEqual(
                ["Users", "Target resources", "Network", "Conditions", "Grant", "Session"]) &&
            action.Inputs.Single(input => input.Name == "condition").Options!.SequenceEqual(
                ["Device platforms", "Locations", "Client apps", "Filter for devices", "Authentication flows"]));
        Assert.Contains(primary, action => action.ActionType == "browser.page-zoom" && action.Version == 1 &&
            action.Inputs.Single(input => input.Name == "zoomLevel") is
                { MinimumInteger: 25, MaximumInteger: 200, DefaultValue: "100" });
        Assert.Contains(primary, action => action.ActionType == "browser.assert-checked" && action.Version == 3 &&
            action.Label == "Verify selection" &&
            action.Inputs.Single(input => input.Name == "state").Options!.SequenceEqual(["Selected", "Not selected"]));
        Assert.Contains(ArtimationWorkflowActionCatalog.All, action =>
            action.ActionType == "browser.conditional-access.open-setting" && action.Version == 1 && !action.IsPrimaryAuthoring);
        Assert.Contains(primary, action => action.ActionType == "browser.screenshot" && action.Version == 5 &&
            !action.Inputs.Single(input => input.Name == "capture").Required &&
            action.Inputs.Single(input => input.Name == "captureMode").Options!.SequenceEqual(["Visible application window", "Full page", "Named area"]));
        Assert.Contains(ArtimationWorkflowActionCatalog.All, action => action.ActionType == "browser.screenshot" && action.Version == 4 &&
            !action.IsPrimaryAuthoring &&
            action.Inputs.Single(input => input.Name == "captureMode").Options!.Contains("Full Microsoft window"));
        Assert.DoesNotContain(primary.SelectMany(action => action.Inputs), input =>
            input.Name is "selector" or "frameSelector" or "contextSelectors" or "xpath" or "locator");
    }

    [Fact]
    public void Enabled_actions_reference_canonical_permissions()
    {
        foreach (
            var action in
            ArtimationWorkflowActionCatalog.All
                .Where(
                    value =>
                        value.EnabledForPublication))
        {
            Assert.NotNull(
                action.RequiredPermission);

            Assert.True(
                ArtyPermissions.IsDefined(
                    action.RequiredPermission));
        }
    }

    [Fact]
    public void Current_web_runner_primitives_are_publication_enabled()
    {
        var enabled =
            ArtimationWorkflowActionCatalog.All
                .Where(
                    value =>
                        value.EnabledForPublication && value.Version == 1 &&
                        value.SupportedRunnerTypes.Contains(
                            ArtimationRunnerTypes.Web,
                            StringComparer.Ordinal))
                .Select(
                    value =>
                        value.ActionType)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            new[]
            {
                "browser.assert-checked",
                "browser.assert-text",
                "browser.authenticate-microsoft",
                "browser.clear",
                "browser.click",
                "browser.conditional-access.open-setting",
                "browser.double-click",
                "browser.download",
                "browser.extract-attribute",
                "browser.extract-table",
                "browser.extract-text",
                "browser.fill",
                "browser.find",
                "browser.hover",
                "browser.keyboard",
                "browser.navigate",
                "browser.page-zoom",
                "browser.screenshot",
                "browser.scroll",
                "browser.select-option",
                "browser.wait",
                "browser.wait-load",
                "browser.wait-state"
            },
            enabled);
    }

    [Fact]
    public void Current_windows_runner_primitives_are_publication_enabled()
    {
        var enabled =
            ArtimationWorkflowActionCatalog.All
                .Where(
                    value =>
                        value.EnabledForPublication && value.Version == 1 &&
                        value.SupportedRunnerTypes.Contains(
                            ArtimationRunnerTypes.Windows,
                            StringComparer.Ordinal))
                .Select(
                    value =>
                        value.ActionType)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            new[]
            {
                "script.powershell",
                "windows.directory-listing",
                "windows.file-metadata",
                "windows.file-sha256",
                "windows.process-snapshot",
                "windows.read-text-file",
                "windows.registry-value",
                "windows.system-info"
            },
            enabled);
    }

    [Fact]
    public void Future_runner_capabilities_are_catalogued_but_disabled()
    {
        foreach (
            var actionType in
            new[]
            {
                "browser.upload",
                "graph.query",
                "data.transform",
                "validation.output"
            })
        {
            Assert.True(
                ArtimationWorkflowActionCatalog.TryGet(
                    actionType,
                    1,
                    out var descriptor));

            Assert.NotNull(
                descriptor);

            Assert.False(
                descriptor!.EnabledForPublication);

            Assert.False(
                string.IsNullOrWhiteSpace(
                    descriptor.AvailabilityReason));
        }
    }

    [Fact]
    public void Evidence_registration_is_locked_system_managed_boundary()
    {
        Assert.True(
            ArtimationWorkflowActionCatalog.TryGet(
                "evidence.register-output",
                1,
                out var descriptor));

        Assert.NotNull(
            descriptor);

        Assert.False(
            descriptor!.IsAuthorable);

        Assert.False(
            descriptor.EnabledForPublication);

        Assert.Equal(
            ArtimationWorkflowActionRiskClassifications.SystemManaged,
            descriptor.RiskClassification);
    }
}
