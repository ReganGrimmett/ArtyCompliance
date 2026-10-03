using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationScriptRulesTests
{
    [Fact]
    public void Valid_script_draft_has_content_and_contract_fingerprints()
    {
        var seal =
            ArtimationScriptRules.Seal(
                Draft());

        Assert.Equal(64, seal.ContentSha256.Length);
        Assert.Equal(64, seal.ContractFingerprint.Length);
        Assert.Equal(64, seal.DraftFingerprint.Length);

        Assert.Equal(
            "Entra_Users.csv",
            Assert.Single(
                seal.Draft.Outputs).FileName);
    }

    [Fact]
    public void Script_content_is_required()
    {
        var draft =
            Draft() with
            {
                Content = "   "
            };

        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationScriptRules.Seal(
                            draft));

        Assert.Equal(
            "artimation.script.content.required",
            exception.Code);
    }

    [Fact]
    public void Unsupported_runtime_engine_is_rejected()
    {
        var draft =
            Draft() with
            {
                RuntimeEngine = "cmd.exe"
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationScriptRules.Seal(
                        draft));
    }

    [Fact]
    public void Duplicate_parameters_are_rejected_case_insensitively()
    {
        var draft =
            Draft() with
            {
                Parameters =
                    new[]
                    {
                        new ArtimationScriptParameterDefinition(
                            "TenantId",
                            "string",
                            true),
                        new ArtimationScriptParameterDefinition(
                            "tenantid",
                            "string",
                            true)
                    }
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationScriptRules.Seal(
                        draft));
    }

    [Fact]
    public void File_output_requires_safe_leaf_file_name()
    {
        var draft =
            Draft() with
            {
                Outputs =
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "users",
                            "file",
                            true,
                            @"..\Entra_Users.csv",
                            "text/csv")
                    }
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationScriptRules.Seal(
                        draft));
    }

    [Fact]
    public void Exactly_one_primary_output_is_required()
    {
        var draft =
            Draft() with
            {
                Outputs =
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "users",
                            "file",
                            false,
                            "Entra_Users.csv",
                            "text/csv")
                    }
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationScriptRules.Seal(
                        draft));
    }

    [Fact]
    public void Invalid_module_version_is_rejected()
    {
        var draft =
            Draft() with
            {
                RequiredModules =
                    new[]
                    {
                        new ArtimationScriptModuleRequirement(
                            "Microsoft.Graph",
                            "latest")
                    }
            };

        Assert.Throws<
            ArtimationValidationException>(
                () =>
                    ArtimationScriptRules.Seal(
                        draft));
    }

    [Fact]
    public void Runner_capabilities_are_deduplicated_and_sorted()
    {
        var draft =
            Draft() with
            {
                RequiredRunnerCapabilities =
                    new[]
                    {
                        "powershell.graph",
                        "powershell.core",
                        "powershell.graph"
                    }
            };

        var seal =
            ArtimationScriptRules.Seal(
                draft);

        Assert.Equal(
            new[]
            {
                "powershell.core",
                "powershell.graph"
            },
            seal.Draft
                .RequiredRunnerCapabilities);
    }

    private static ArtimationScriptDraft Draft() =>
        new(
            "Entra Users Export",
            "Exports Entra users as CSV evidence.",
            ArtimationScriptRuntimeEngines.PowerShell7,
            "param([string]$TenantId)`n'Test'`n",
            new[]
            {
                new ArtimationScriptParameterDefinition(
                    "TenantId",
                    ArtimationScriptParameterValueTypes.String,
                    true)
            },
            new[]
            {
                new ArtimationScriptOutputDefinition(
                    "users",
                    ArtimationScriptOutputKinds.File,
                    true,
                    "Entra_Users.csv",
                    "text/csv")
            },
            new[]
            {
                new ArtimationScriptModuleRequirement(
                    "Microsoft.Graph.Authentication",
                    "2.0")
            },
            new[]
            {
                "powershell.core"
            });
}