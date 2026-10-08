using Arty.Application.Security;

namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowActionCategories
{
    public const string Browser = "Browser";
    public const string Script = "Script";
    public const string GraphApi = "Microsoft Graph/API";
    public const string Data = "Data";
    public const string Validation = "Validation";
    public const string Logic = "Logic";
    public const string Evidence = "Evidence";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Browser,
                Script,
                GraphApi,
                Data,
                Validation,
                Logic,
                Evidence
            },
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowActionRiskClassifications
{
    public const string ReadOnly = "ReadOnly";
    public const string Interactive = "Interactive";
    public const string GovernedExecution = "GovernedExecution";
    public const string SystemManaged = "SystemManaged";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                ReadOnly,
                Interactive,
                GovernedExecution,
                SystemManaged
            },
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowActionValueTypes
{
    public const string String = "string";
    public const string Integer = "integer";
    public const string Boolean = "boolean";
    public const string Json = "json";
    public const string File = "file";
    public const string Screenshot = "screenshot";
    public const string Table = "table";
}

public sealed record ArtimationWorkflowActionInputDescriptor(
    string Name,
    string ValueType,
    bool Required,
    int? MaximumLength = null,
    int? MinimumInteger = null,
    int? MaximumInteger = null,
    string? DisplayLabel = null,
    string? HelpText = null,
    IReadOnlyList<string>? Options = null,
    string? DefaultValue = null);

public sealed record ArtimationWorkflowActionOutputDescriptor(
    string Name,
    string ValueType,
    bool Required);

public sealed record ArtimationWorkflowActionDescriptor(
    string ActionType,
    int Version,
    string Label,
    string Category,
    string? RequiredPermission,
    IReadOnlyList<string> SupportedRunnerTypes,
    IReadOnlyList<string> ServiceTypePrefixes,
    string RiskClassification,
    bool IsAuthorable,
    bool EnabledForPublication,
    string? AvailabilityReason,
    int MaximumTimeoutSeconds,
    IReadOnlyList<ArtimationWorkflowActionInputDescriptor> Inputs,
    IReadOnlyList<ArtimationWorkflowActionOutputDescriptor> Outputs,
    bool IsPrimaryAuthoring = true);

public static class ArtimationWorkflowActionCatalog
{
    // Only these exact action versions have native private-byte capture and the
    // authenticated journal receipt validator. Future binary actions fail closed
    // until their canonical evidence adapter is implemented.
    public static bool HasCanonicalEvidenceManifestAdapter(string actionType, int version) =>
        version == 1 && actionType is "script.powershell" or "browser.screenshot" or "browser.download" or "browser.extract-table" ||
        version == 2 && actionType is "browser.screenshot" or "browser.extract-table" ||
        version is 3 or 4 or 5 && actionType == "browser.screenshot";

    public static bool IsSemanticBrowserAction(string actionType, int version) =>
        actionType switch
        {
            "browser.navigate" or "browser.authenticate-microsoft" => version == 2,
            "browser.click" => version is 3 or 4,
            "browser.conditional-access.open-setting" => version is 1 or 2,
            "browser.page-zoom" => version == 1,
            "browser.fill" or "browser.wait" or "browser.select-option" or "browser.assert-text" => version == 3,
            "browser.assert-checked" => version == 3,
            "browser.screenshot" => version is 4 or 5,
            "browser.find" => version == 1,
            _ => false
        };
    public const int CatalogContractVersion = 1;

    private static readonly IReadOnlyList<
        ArtimationWorkflowActionDescriptor>
        Catalog =
            BuildCatalog();

    private static readonly IReadOnlyDictionary<
        string,
        ArtimationWorkflowActionDescriptor>
        ByIdentity =
            Catalog.ToDictionary(
                value =>
                    Identity(
                        value.ActionType,
                        value.Version),
                StringComparer.Ordinal);

    static ArtimationWorkflowActionCatalog()
    {
        if (
            Catalog.Count !=
            ByIdentity.Count)
        {
            throw new InvalidOperationException(
                "Artimation action catalog contains duplicate action/version identities.");
        }

        foreach (var action in Catalog)
        {
            if (
                string.IsNullOrWhiteSpace(
                    action.ActionType) ||
                action.Version < 1 ||
                string.IsNullOrWhiteSpace(
                    action.Label))
            {
                throw new InvalidOperationException(
                    "Artimation action catalog contains an invalid identity.");
            }

            if (
                !ArtimationWorkflowActionCategories.All.Contains(
                    action.Category))
            {
                throw new InvalidOperationException(
                    $"Artimation action '{action.ActionType}' contains an invalid category.");
            }

            if (
                !ArtimationWorkflowActionRiskClassifications.All.Contains(
                    action.RiskClassification))
            {
                throw new InvalidOperationException(
                    $"Artimation action '{action.ActionType}' contains an invalid risk classification.");
            }

            if (
                action.MaximumTimeoutSeconds < 1 ||
                action.MaximumTimeoutSeconds > 600)
            {
                throw new InvalidOperationException(
                    $"Artimation action '{action.ActionType}' contains an invalid timeout limit.");
            }

            if (
                action.SupportedRunnerTypes.Count == 0 ||
                action.SupportedRunnerTypes.Any(
                    value =>
                        !ArtimationRunnerTypes.All.Contains(
                            value)))
            {
                throw new InvalidOperationException(
                    $"Artimation action '{action.ActionType}' contains an invalid runner contract.");
            }

            if (
                action.RequiredPermission is not null &&
                !ArtyPermissions.IsDefined(
                    action.RequiredPermission))
            {
                throw new InvalidOperationException(
                    $"Artimation action '{action.ActionType}' references an undefined permission.");
            }

            if (
                action.EnabledForPublication &&
                !action.IsAuthorable)
            {
                throw new InvalidOperationException(
                    $"System-managed Artimation action '{action.ActionType}' cannot be publication-enabled.");
            }
        }
    }

    public static IReadOnlyList<
        ArtimationWorkflowActionDescriptor>
        All =>
            Catalog;

    public static bool TryGet(
        string? actionType,
        int version,
        out ArtimationWorkflowActionDescriptor? descriptor)
    {
        descriptor =
            null;

        if (
            string.IsNullOrWhiteSpace(
                actionType) ||
            version < 1)
        {
            return false;
        }

        return ByIdentity.TryGetValue(
            Identity(
                actionType.Trim(),
                version),
            out descriptor);
    }

    public static bool IsServiceSupported(
        ArtimationWorkflowActionDescriptor descriptor,
        string serviceType)
    {
        ArgumentNullException.ThrowIfNull(
            descriptor);

        if (
            descriptor.ServiceTypePrefixes.Count ==
            0)
        {
            return true;
        }

        if (
            string.IsNullOrWhiteSpace(
                serviceType))
        {
            return false;
        }

        return descriptor.ServiceTypePrefixes.Any(
            prefix =>
                string.Equals(
                    serviceType,
                    prefix,
                    StringComparison.OrdinalIgnoreCase) ||
                serviceType.StartsWith(
                    prefix + ".",
                    StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<
        ArtimationWorkflowActionDescriptor>
        BuildCatalog()
    {
        var actions =
            new List<
                ArtimationWorkflowActionDescriptor>();

        // --------------------------------------------------------
        // Current Web Runner primitives.
        // --------------------------------------------------------

        actions.Add(
            ReadyBrowser(
                "browser.navigate",
                "Navigate",
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                Inputs(
                    Text(
                        "url",
                        required: true,
                        maximumLength: 4096)),
                NoOutputs()));

        actions.Add(
            ReadyBrowser(
                "browser.click",
                "Click",
                ArtimationWorkflowActionRiskClassifications.Interactive,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000)),
                NoOutputs()));

        actions.Add(
            ReadyBrowser(
                "browser.fill",
                "Fill",
                ArtimationWorkflowActionRiskClassifications.Interactive,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000),
                    Text(
                        "value",
                        required: true,
                        maximumLength: 16000)),
                NoOutputs()));

        actions.Add(
            ReadyBrowser(
                "browser.wait",
                "Wait",
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000)),
                NoOutputs()));

        actions.Add(
            ReadyBrowser(
                "browser.screenshot",
                "Screenshot",
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                Inputs(
                    Text(
                        "fileName",
                        required: false,
                        maximumLength: 260),
                    Flag(
                        "fullPage",
                        required: false),
                    Text(
                        "selector",
                        required: false,
                        maximumLength: 2000)),
                Outputs(
                    Output(
                        "file",
                        ArtimationWorkflowActionValueTypes.Screenshot,
                        required: true))));

        actions.Add(
            ReadyBrowser(
                "browser.extract-text",
                "Extract Text",
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000),
                    Text(
                        "outputKey",
                        required: true,
                        maximumLength: 128)),
                Outputs(
                    Output(
                        "value",
                        ArtimationWorkflowActionValueTypes.String,
                        required: true))));

        actions.Add(
            ReadyBrowser(
                "browser.extract-attribute",
                "Extract Attribute",
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000),
                    Text(
                        "attributeName",
                        required: true,
                        maximumLength: 256),
                    Text(
                        "outputKey",
                        required: true,
                        maximumLength: 128)),
                Outputs(
                    Output(
                        "value",
                        ArtimationWorkflowActionValueTypes.String,
                        required: true))));

        actions.Add(
            ReadyBrowser(
                "browser.select-option",
                "Select",
                ArtimationWorkflowActionRiskClassifications.Interactive,
                Inputs(
                    Text(
                        "selector",
                        required: true,
                        maximumLength: 2000),
                    Text(
                        "value",
                        required: true,
                        maximumLength: 4000)),
                NoOutputs()));

        // --------------------------------------------------------
        // These assertions inspect the active bound page without journaling its visible content.
        actions.Add(ReadyBrowser("browser.authenticate-microsoft", "Sign in to Microsoft",
            ArtimationWorkflowActionRiskClassifications.Interactive, [], []));
        actions.Add(ReadyBrowser("browser.assert-text", "Verify Visible Text",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Text("selector", true, 2000), Text("text", true, 1024), Flag("exact", false)), NoOutputs()));
        actions.Add(ReadyBrowser("browser.assert-checked", "Verify Checked Control",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Text("selector", true, 2000), Flag("checked", true)), NoOutputs()) with { IsPrimaryAuthoring = false });

        // Current Windows Runner primitives.
        // --------------------------------------------------------

        actions.Add(
            ReadyWindows(
                "windows.system-info",
                "System Information",
                Inputs(),
                Outputs(
                    Output(
                        "result",
                        ArtimationWorkflowActionValueTypes.Json,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.file-metadata",
                "File Metadata",
                Inputs(
                    Text(
                        "path",
                        required: true,
                        maximumLength: 4096)),
                Outputs(
                    Output(
                        "result",
                        ArtimationWorkflowActionValueTypes.Json,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.file-sha256",
                "File SHA-256",
                Inputs(
                    Text(
                        "path",
                        required: true,
                        maximumLength: 4096)),
                Outputs(
                    Output(
                        "value",
                        ArtimationWorkflowActionValueTypes.String,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.read-text-file",
                "Read Text File",
                Inputs(
                    Text(
                        "path",
                        required: true,
                        maximumLength: 4096),
                    Integer(
                        "maxBytes",
                        required: false,
                        minimum: 1,
                        maximum: 16777216)),
                Outputs(
                    Output(
                        "value",
                        ArtimationWorkflowActionValueTypes.String,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.directory-listing",
                "Directory Listing",
                Inputs(
                    Text(
                        "path",
                        required: true,
                        maximumLength: 4096),
                    Text(
                        "searchPattern",
                        required: false,
                        maximumLength: 512),
                    Integer(
                        "maxItems",
                        required: false,
                        minimum: 1,
                        maximum: 10000)),
                Outputs(
                    Output(
                        "result",
                        ArtimationWorkflowActionValueTypes.Json,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.registry-value",
                "Registry Value",
                Inputs(
                    Text(
                        "registryPath",
                        required: true,
                        maximumLength: 4096),
                    Text(
                        "registryValueName",
                        required: true,
                        maximumLength: 512)),
                Outputs(
                    Output(
                        "result",
                        ArtimationWorkflowActionValueTypes.Json,
                        required: true))));

        actions.Add(
            ReadyWindows(
                "windows.process-snapshot",
                "Process Snapshot",
                Inputs(
                    Text(
                        "processName",
                        required: false,
                        maximumLength: 512)),
                Outputs(
                    Output(
                        "result",
                        ArtimationWorkflowActionValueTypes.Json,
                        required: true))));

        foreach (var interaction in new[]
        {
            ("browser.scroll", "Scroll Into View"),
            ("browser.clear", "Clear"),
            ("browser.hover", "Hover"),
            ("browser.double-click", "Double Click")
        })
        {
            actions.Add(ReadyBrowser(interaction.Item1, interaction.Item2,
                ArtimationWorkflowActionRiskClassifications.Interactive,
                Inputs(Text("selector", true, 2000)), NoOutputs()));
        }
        actions.Add(ReadyBrowser("browser.keyboard", "Press Key",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(Text("selector", true, 2000), Text("key", true, 32)), NoOutputs()));
        actions.Add(ReadyBrowser("browser.wait-state", "Wait for Selector State",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Text("selector", true, 2000), Text("state", true, 32)), NoOutputs()));
        actions.Add(ReadyBrowser("browser.extract-table", "Extract HTML Table",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Text("selector", true, 2000), Text("outputKey", true, 128),
                Integer("maxRows", false, 1, 1000), Integer("maxColumns", false, 1, 50),
                Integer("maxBytes", false, 256, 60000)),
            Outputs(Output("table", ArtimationWorkflowActionValueTypes.Json, true))));
        actions.Add(ReadyBrowser("browser.wait-load", "Wait for Page Load",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Text("state", false, 32)), NoOutputs()));
        actions.Add(ReadyBrowser("browser.download", "Download HTTPS Link File",
            ArtimationWorkflowActionRiskClassifications.GovernedExecution,
            Inputs(Text("selector", true, 2000), Text("fileName", true, 200),
                Text("contentType", true, 161), Integer("maxBytes", true, 1, 33554432)),
            Outputs(Output("file", ArtimationWorkflowActionValueTypes.File, true))));
        // --------------------------------------------------------
        // Required future Browser actions.
        //
        // Present in the canonical server catalog now so the GUI
        // can truthfully show capability status later. Publication
        // remains blocked until Step 241F implements and validates
        // the runner behavior.
        // --------------------------------------------------------

        foreach (
            var browserAction in
            new[]
            {
                ("browser.upload", "Approved Upload"),
                ("browser.paginate", "Pagination")
            })
        {
            actions.Add(
                Planned(
                    browserAction.Item1,
                    browserAction.Item2,
                    ArtimationWorkflowActionCategories.Browser,
                    ArtyPermissions.Artimation.Collection.Collect,
                    new[]
                    {
                        ArtimationRunnerTypes.Web
                    },
                    ArtimationWorkflowActionRiskClassifications.Interactive,
                    "Step 241F runner capability is not yet validated."));
        }

        // --------------------------------------------------------
        // Governed PowerShell.
        // --------------------------------------------------------

        actions.Add(
            new ArtimationWorkflowActionDescriptor(
                "script.powershell", 1, "Run PowerShell",
                ArtimationWorkflowActionCategories.Script,
                ArtyPermissions.Artimation.Script.Execute,
                [ArtimationRunnerTypes.Windows], [],
                ArtimationWorkflowActionRiskClassifications.GovernedExecution,
                IsAuthorable: true, EnabledForPublication: true, AvailabilityReason: null,
                MaximumTimeoutSeconds: 600,
                Inputs:
                [
                    Text("scriptOwnerOrganizationId", true, 36),
                    Text("scriptDefinitionId", true, 36),
                    Text("scriptVersionId", true, 36),
                    new("parameters", ArtimationWorkflowActionValueTypes.Json, true)
                ],
                // These are verified metadata, not binary evidence or upload authority.
                // The governed evidence pipeline owns captured bytes and storage.
                Outputs:
                [
                    Output("manifest", ArtimationWorkflowActionValueTypes.Json, true),
                    Output("script", ArtimationWorkflowActionValueTypes.Json, true),
                    Output("connection", ArtimationWorkflowActionValueTypes.Json, true),
                    Output("runner", ArtimationWorkflowActionValueTypes.Json, true),
                    Output("outputs", ArtimationWorkflowActionValueTypes.Json, true)
                ]));

        // --------------------------------------------------------
        // Graph/API.
        // --------------------------------------------------------

        actions.Add(
            Planned(
                "graph.query",
                "Microsoft Graph Query",
                ArtimationWorkflowActionCategories.GraphApi,
                ArtyPermissions.Artimation.Collection.Collect,
                new[]
                {
                    ArtimationRunnerTypes.Web,
                    ArtimationRunnerTypes.Windows
                },
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                "Graph/API workflow execution is not yet enabled.",
                new[]
                {
                    "microsoft.graph"
                }));

        actions.Add(
            Planned(
                "api.request",
                "API Request",
                ArtimationWorkflowActionCategories.GraphApi,
                ArtyPermissions.Artimation.Collection.Collect,
                new[]
                {
                    ArtimationRunnerTypes.Web,
                    ArtimationRunnerTypes.Windows
                },
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                "Generic API workflow execution is not yet enabled."));

        // --------------------------------------------------------
        // Data.
        // --------------------------------------------------------

        foreach (
            var dataAction in
            new[]
            {
                ("data.transform", "Transform Data"),
                ("data.normalize", "Normalize Data"),
                ("data.csv", "Create CSV"),
                ("data.json", "Create JSON")
            })
        {
            actions.Add(
                Planned(
                    dataAction.Item1,
                    dataAction.Item2,
                    ArtimationWorkflowActionCategories.Data,
                    ArtyPermissions.Artimation.Collection.Collect,
                    new[]
                    {
                        ArtimationRunnerTypes.Web,
                        ArtimationRunnerTypes.Windows
                    },
                    ArtimationWorkflowActionRiskClassifications.ReadOnly,
                    "Step 241D.5 workflow execution support is not yet enabled."));
        }

        // --------------------------------------------------------
        // Validation.
        // --------------------------------------------------------

        actions.Add(
            Planned(
                "validation.output",
                "Validate Output",
                ArtimationWorkflowActionCategories.Validation,
                ArtyPermissions.Artimation.Validation.Test,
                new[]
                {
                    ArtimationRunnerTypes.Web,
                    ArtimationRunnerTypes.Windows
                },
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                "Step 241D.5 validation execution is not yet enabled."));

        // --------------------------------------------------------
        // Logic.
        // --------------------------------------------------------

        actions.Add(
            Planned(
                "logic.set-variable",
                "Set Variable",
                ArtimationWorkflowActionCategories.Logic,
                ArtyPermissions.Artimation.Automation.Edit,
                new[]
                {
                    ArtimationRunnerTypes.Web,
                    ArtimationRunnerTypes.Windows
                },
                ArtimationWorkflowActionRiskClassifications.ReadOnly,
                "Step 241D.5 workflow execution support is not yet enabled."));

        // --------------------------------------------------------
        // Evidence registration is intentionally system-managed.
        // It is not an editable user workflow action.
        // --------------------------------------------------------

        actions.Add(
            new ArtimationWorkflowActionDescriptor(
                "evidence.register-output",
                1,
                "Register Evidence Output",
                ArtimationWorkflowActionCategories.Evidence,
                null,
                new[]
                {
                    ArtimationRunnerTypes.Web,
                    ArtimationRunnerTypes.Windows
                },
                Array.Empty<string>(),
                ArtimationWorkflowActionRiskClassifications.SystemManaged,
                IsAuthorable:
                    false,
                EnabledForPublication:
                    false,
                AvailabilityReason:
                    "Evidence registration is a locked orchestrator boundary.",
                MaximumTimeoutSeconds:
                    600,
                Inputs:
                    Inputs(),
                Outputs:
                    Outputs(
                        Output(
                            "evidence",
                            ArtimationWorkflowActionValueTypes.File,
                            required: true))));

        // Version 1 descriptors and plans remain immutable. Version 2 adds explicit,
        // optional frame targeting only to these existing selector primitives.
        foreach (var original in actions.Where(action => action.ActionType.StartsWith("browser.", StringComparison.Ordinal) &&
            action.ActionType != "browser.download" && action.Inputs.Any(input => input.Name == "selector")).ToArray())
            actions.Add(original with { Version = 2, Label = original.Label + " in Frame",
                Inputs = original.Inputs.Concat([Text("frameSelector", false, 2000)]).ToArray() });
        var capture = actions.Single(action => action.ActionType == "browser.screenshot" && action.Version == 2);
        actions.Add(capture with { Version = 3, Label = "Capture Bounded Evidence Region",
            Inputs = capture.Inputs.Where(input => input.Name != "selector").Concat([
                Text("selector", true, 2000), Text("contextSelectors", true, 8192)]).ToArray() });

        // Semantic versions preserve human intent in the immutable Recipe while the
        // runner owns locator selection. Selector-based versions remain executable for
        // historical publications but are not offered in the normal authoring palette.
        actions.Add(ReadySemanticBrowser("browser.authenticate-microsoft", 2, "Sign in to Microsoft",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(SemanticText("destination", "Microsoft URL", true, 4096,
                    "Paste the Microsoft page ARTY should open. If sign-in is required, ARTY pauses while you authenticate directly with Microsoft.",
                    defaultValue: "https://entra.microsoft.com/"),
                SemanticText("continueWhen", "Continue when", false, 96,
                    "ARTY resumes after Microsoft sign-in succeeds and the requested destination opens.",
                    ["Microsoft sign-in completes and the destination opens"],
                    "Microsoft sign-in completes and the destination opens")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.navigate", 2, "Open Destination",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("destination", "Destination URL or known destination", true, 4096,
                "Enter a familiar destination such as Microsoft Entra, or paste an approved HTTPS address.")), NoOutputs()));
        var semanticClick = ReadySemanticBrowser("browser.click", 3, "Click",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(SemanticText("target", "What should ARTY click?", true, 512,
                    "Enter the words shown on the button, menu, link, or control."),
                SemanticText("area", "Optional context", false, 512,
                    "Optionally name the visible area containing the control when the same words appear more than once."),
                SemanticText("match", "Match", false, 32,
                    "Best visible match uses the page and preceding Recipe steps. Choose exact wording when required.",
                    ["Best visible match", "Exact visible wording"], "Best visible match")), NoOutputs());
        actions.Add(semanticClick with { IsPrimaryAuthoring = false });
        actions.Add(semanticClick with
        {
            Version = 4,
            IsPrimaryAuthoring = true,
            Inputs = semanticClick.Inputs.Concat([
                SemanticText("selection", "When several items match", false, 32,
                    "Require one visible match for the safest behavior, or choose the intended position on screen.",
                    ["Require one visible match", "Topmost visible", "Bottommost visible", "Leftmost visible", "Rightmost visible"],
                    "Require one visible match")]).ToArray()
        });
        actions.Add(ReadySemanticBrowser("browser.conditional-access.open-setting", 1, "Open Conditional Access Setting",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(SemanticText("setting", "Conditional Access setting", true, 32,
                "Choose the policy section ARTY should open. ARTY follows the setting's current linked value without requiring its wording.",
                ["Users", "Target resources", "Network", "Conditions", "Grant", "Session"], "Users")),
            NoOutputs()) with { ServiceTypePrefixes = ["browser.microsoft-entra"], IsPrimaryAuthoring = false });
        actions.Add(ReadySemanticBrowser(ArtimationConditionalAccessNavigationRules.ActionType,
            ArtimationConditionalAccessNavigationRules.GuidedVersion, "Conditional Access",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(
                SemanticText("policyName", "Policy name", true, 200,
                    "Enter the policy name shown in Microsoft Entra. Example: Require MFA. ARTY opens that policy automatically."),
                SemanticText("section", "Section", true, 32,
                    "Choose the part of the policy you want to inspect. Example: Grant opens the policy's access requirements.",
                    ArtimationConditionalAccessNavigationRules.Sections),
                SemanticText("condition", "Condition", false, 32,
                    "Choose the condition panel to inspect. Example: Device platforms opens the policy's device-platform settings.",
                    ArtimationConditionalAccessNavigationRules.Conditions),
                SemanticText("view", "View", false, 16,
                    "Choose whether to display included or excluded assignments. This opens the corresponding tab; it does not change the policy.",
                    ArtimationConditionalAccessNavigationRules.Views)),
            NoOutputs()) with { ServiceTypePrefixes = ["browser.microsoft-entra"] });
        actions.Add(ReadySemanticBrowser("browser.page-zoom", 1, "Page Zoom",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(Integer("zoomLevel", true, 25, 200) with
            {
                DisplayLabel = "Zoom level (%)",
                HelpText = "Set browser page zoom from 25% to 200%. Use less than 100% to zoom out, 100% for normal size, or more than 100% to zoom in.",
                DefaultValue = "100"
            }), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.fill", 3, "Enter Text",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(SemanticText("field", "Field", true, 512,
                    "Enter the label shown beside the field."),
                SemanticText("value", "Text", true, 16000,
                    "Enter the text ARTY should place in the field."),
                SemanticFlag("replaceExisting", "Replace existing value", false,
                    "Choose Yes to clear the field before entering the new text.", "true"),
                SemanticText("area", "Optional context", false, 512,
                    "Optionally name the visible form or panel containing the field.")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.wait", 3, "Wait For",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("condition", "Wait for", false, 64,
                    "Choose whether ARTY should wait for visible content or for an available control.",
                    ["Visible text or control appears", "Control becomes available"], "Visible text or control appears"),
                SemanticText("target", "Text or control", true, 512,
                    "Enter visible words or the name of a control that must appear before ARTY continues."),
                SemanticText("area", "Optional context", false, 512,
                    "Optionally name the visible area where ARTY should wait.")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.find", 1, "Find",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("itemKind", "Find", false, 32,
                    "Choose the kind of visible item ARTY should locate.",
                    ["Visible item", "Policy", "Text"], "Visible item"),
                SemanticText("target", "Name or text", true, 512,
                    "Enter the visible name or text of the item ARTY must find."),
                SemanticText("match", "Match", false, 32,
                    "Choose whether ARTY may use the best visible match or must match the exact visible name.",
                    ["Best visible match", "Exact name"], "Best visible match"),
                SemanticText("area", "Optional context", false, 512,
                    "Optionally name the visible area containing the item.")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.select-option", 3, "Select",
            ArtimationWorkflowActionRiskClassifications.Interactive,
            Inputs(SemanticText("field", "Field", true, 512,
                    "Enter the visible label of the list or dropdown."),
                SemanticText("option", "Option", true, 1024,
                    "Enter the visible option ARTY should choose."),
                SemanticText("area", "Area", false, 512,
                    "Optionally name the visible form or panel containing the list.")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.assert-text", 3, "Verify",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("text", "Expected text", true, 1024,
                    "Enter the words that must be visible before this step succeeds."),
                SemanticText("area", "Within", false, 512,
                    "Optionally name the visible area where the words must appear."),
                SemanticFlag("exact", "Exact wording", false,
                    "Choose Yes only when the visible wording must match exactly.", "false")), NoOutputs()));
        actions.Add(ReadySemanticBrowser("browser.assert-checked", 3, "Verify selection",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("control", "Control", true, 512,
                    "Enter the label shown beside the checkbox, switch, or selection control."),
                SemanticText("state", "Expected state", false, 32,
                    "Choose the state ARTY must confirm before the Recipe continues.",
                    ["Selected", "Not selected"], "Selected"),
                SemanticText("area", "Within", false, 512,
                    "Optionally name the visible panel containing the control.")), NoOutputs()));
        var microsoftCapture = ReadySemanticBrowser("browser.screenshot", 4, "Screenshot",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("capture", "Evidence name (optional)", false, 260,
                    "ARTY generates an evidence name automatically. Enter one only when a clearer business name is useful."),
                SemanticText("captureMode", "What should ARTY capture?", true, 32,
                    "Capture the visible area, the full Microsoft portal content window, or one named area.",
                    ["Visible page", "Full Microsoft window", "Named area"], "Visible page"),
                SemanticText("area", "Named area", false, 512,
                    "When Named area is selected, enter the visible heading or name of that area.")),
            Outputs(Output("file", ArtimationWorkflowActionValueTypes.Screenshot, required: true)));
        actions.Add(microsoftCapture with { IsPrimaryAuthoring = false });
        actions.Add(ReadySemanticBrowser("browser.screenshot", 5, "Screenshot",
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            Inputs(SemanticText("capture", "Evidence name (optional)", false, 260,
                    "ARTY generates an evidence name automatically. Enter one only when a clearer business name is useful."),
                SemanticText("captureMode", "What should ARTY capture?", true, 32,
                    "Capture the visible application window, the complete page, or one named area.",
                    ["Visible application window", "Full page", "Named area"], "Visible application window"),
                SemanticText("area", "Named area", false, 512,
                    "When Named area is selected, enter the visible heading or name of that area.")),
            Outputs(Output("file", ArtimationWorkflowActionValueTypes.Screenshot, required: true))));
        return actions;
    }

    private static ArtimationWorkflowActionDescriptor
        ReadyBrowser(
            string actionType,
            string label,
            string risk,
            IReadOnlyList<
                ArtimationWorkflowActionInputDescriptor> inputs,
            IReadOnlyList<
                ArtimationWorkflowActionOutputDescriptor> outputs)
    {
        return new ArtimationWorkflowActionDescriptor(
            actionType,
            1,
            label,
            ArtimationWorkflowActionCategories.Browser,
            ArtyPermissions.Artimation.Collection.Collect,
            new[]
            {
                ArtimationRunnerTypes.Web
            },
            Array.Empty<string>(),
            risk,
            IsAuthorable:
                true,
            EnabledForPublication:
                true,
            AvailabilityReason:
                null,
            MaximumTimeoutSeconds:
                600,
            Inputs:
                inputs,
            Outputs:
                outputs,
            IsPrimaryAuthoring:
                false);
    }

    private static ArtimationWorkflowActionDescriptor ReadySemanticBrowser(
        string actionType,
        int version,
        string label,
        string risk,
        IReadOnlyList<ArtimationWorkflowActionInputDescriptor> inputs,
        IReadOnlyList<ArtimationWorkflowActionOutputDescriptor> outputs) =>
        new(
            actionType,
            version,
            label,
            ArtimationWorkflowActionCategories.Browser,
            ArtyPermissions.Artimation.Collection.Collect,
            [ArtimationRunnerTypes.Web],
            Array.Empty<string>(),
            risk,
            IsAuthorable: true,
            EnabledForPublication: true,
            AvailabilityReason: null,
            MaximumTimeoutSeconds: 600,
            Inputs: inputs,
            Outputs: outputs,
            IsPrimaryAuthoring: true);

    private static ArtimationWorkflowActionDescriptor
        ReadyWindows(
            string actionType,
            string label,
            IReadOnlyList<
                ArtimationWorkflowActionInputDescriptor> inputs,
            IReadOnlyList<
                ArtimationWorkflowActionOutputDescriptor> outputs)
    {
        return new ArtimationWorkflowActionDescriptor(
            actionType,
            1,
            label,
            ArtimationWorkflowActionCategories.Data,
            ArtyPermissions.Artimation.Collection.Collect,
            new[]
            {
                ArtimationRunnerTypes.Windows
            },
            Array.Empty<string>(),
            ArtimationWorkflowActionRiskClassifications.ReadOnly,
            IsAuthorable:
                true,
            EnabledForPublication:
                true,
            AvailabilityReason:
                null,
            MaximumTimeoutSeconds:
                600,
            Inputs:
                inputs,
            Outputs:
                outputs);
    }

    private static ArtimationWorkflowActionDescriptor
        Planned(
            string actionType,
            string label,
            string category,
            string requiredPermission,
            IReadOnlyList<string> runners,
            string risk,
            string availabilityReason,
            IReadOnlyList<string>? serviceTypePrefixes = null)
    {
        return new ArtimationWorkflowActionDescriptor(
            actionType,
            1,
            label,
            category,
            requiredPermission,
            runners,
            serviceTypePrefixes ??
                Array.Empty<string>(),
            risk,
            IsAuthorable:
                true,
            EnabledForPublication:
                false,
            AvailabilityReason:
                availabilityReason,
            MaximumTimeoutSeconds:
                600,
            Inputs:
                Inputs(),
            Outputs:
                NoOutputs());
    }

    private static ArtimationWorkflowActionInputDescriptor
        Text(
            string name,
            bool required,
            int maximumLength)
    {
        return new ArtimationWorkflowActionInputDescriptor(
            name,
            ArtimationWorkflowActionValueTypes.String,
            required,
            MaximumLength:
                maximumLength);
    }

    private static ArtimationWorkflowActionInputDescriptor
        Integer(
            string name,
            bool required,
            int minimum,
            int maximum)
    {
        return new ArtimationWorkflowActionInputDescriptor(
            name,
            ArtimationWorkflowActionValueTypes.Integer,
            required,
            MinimumInteger:
                minimum,
            MaximumInteger:
                maximum);
    }

    private static ArtimationWorkflowActionInputDescriptor
        Flag(
            string name,
            bool required)
    {
        return new ArtimationWorkflowActionInputDescriptor(
            name,
            ArtimationWorkflowActionValueTypes.Boolean,
            required);
    }

    private static ArtimationWorkflowActionInputDescriptor SemanticText(
        string name,
        string displayLabel,
        bool required,
        int maximumLength,
        string helpText,
        IReadOnlyList<string>? options = null,
        string? defaultValue = null) =>
        new(
            name,
            ArtimationWorkflowActionValueTypes.String,
            required,
            MaximumLength: maximumLength,
            DisplayLabel: displayLabel,
            HelpText: helpText,
            Options: options,
            DefaultValue: defaultValue);

    private static ArtimationWorkflowActionInputDescriptor SemanticFlag(
        string name,
        string displayLabel,
        bool required,
        string helpText,
        string? defaultValue = null) =>
        new(
            name,
            ArtimationWorkflowActionValueTypes.Boolean,
            required,
            DisplayLabel: displayLabel,
            HelpText: helpText,
            DefaultValue: defaultValue);

    private static ArtimationWorkflowActionOutputDescriptor
        Output(
            string name,
            string valueType,
            bool required)
    {
        return new ArtimationWorkflowActionOutputDescriptor(
            name,
            valueType,
            required);
    }

    private static IReadOnlyList<
        ArtimationWorkflowActionInputDescriptor>
        Inputs(
            params ArtimationWorkflowActionInputDescriptor[] values)
    {
        return values;
    }

    private static IReadOnlyList<
        ArtimationWorkflowActionOutputDescriptor>
        Outputs(
            params ArtimationWorkflowActionOutputDescriptor[] values)
    {
        return values;
    }

    private static IReadOnlyList<
        ArtimationWorkflowActionOutputDescriptor>
        NoOutputs()
    {
        return Array.Empty<
            ArtimationWorkflowActionOutputDescriptor>();
    }

    private static string Identity(
        string actionType,
        int version)
    {
        return actionType +
            ":" +
            version.ToString(
                System.Globalization.CultureInfo.InvariantCulture);
    }
}
