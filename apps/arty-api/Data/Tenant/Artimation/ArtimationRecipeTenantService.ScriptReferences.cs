using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationRecipeTenantService
{
    private async Task ValidateScriptReferencesAsync(
        ArtimationDefinition definition,
        ArtimationCompiledRecipe compiled,
        CancellationToken cancellationToken)
    {
        foreach (var node in compiled.Plan.Nodes.Where(x => x.Type == ArtimationWorkflowNodeTypes.Action))
        {
            using var configuration = JsonDocument.Parse(node.ConfigurationJson);
            if (!configuration.RootElement.TryGetProperty("actionType", out var action) ||
                action.GetString() != "script.powershell")
                continue;

            var inputs = ArtimationPowerShellActionBindingRules.ParseWorkflowNode(configuration.RootElement);
            if (!definition.OwnerOrganizationId.HasValue ||
                inputs.ScriptOwnerOrganizationId != definition.OwnerOrganizationId.Value)
                throw new ArtimationPolicyException("artimation.recipe.script.owner_mismatch",
                    "A governed Script must belong to the exact Recipe owner Organization.");

            if (_scriptProtector is null)
                throw new ArtimationPolicyException("artimation.recipe.script.validation_unavailable",
                    "Governed Script publication integrity validation is unavailable.");

            // Same owner tenant only: this read must never open an arbitrary tenant database.
            var source = await new ArtimationScriptTenantService(_db, _scriptProtector)
                .GetPublishedExecutionSourceAsync(inputs.ScriptOwnerOrganizationId,
                    inputs.ScriptDefinitionId, inputs.ScriptVersionId, cancellationToken);
            if (source.Version.SourceType != definition.SourceType)
                throw new ArtimationPolicyException("artimation.recipe.script.source_mismatch",
                    "A governed Script must have the same source authority as its Recipe.");

            ArtimationPowerShellActionBindingRules.ValidateWorkflowParameters(inputs, source.Version.Parameters);
        }
    }
}
