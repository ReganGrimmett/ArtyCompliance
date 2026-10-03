namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationScriptTenantService
{
    /*
     * Server/runtime-only draft test boundary.
     * This method is intentionally not mapped to an authoring endpoint.
     */
    public async Task<
        ArtimationScriptValidatedDraftRuntimeState>
        PrepareValidatedTestDraftAsync(
            Guid scriptDefinitionId,
            Guid expectedConcurrencyToken,
            Guid validationSnapshotId,
            Arty.Application.Artimation
                .ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        EnsureWritable(
            definition);

        EnsureToken(
            definition.ConcurrencyToken,
            expectedConcurrencyToken);

        var current =
            await RequireCurrentDraftAsync(
                definition,
                cancellationToken);

        var validation =
            await LoadValidationAsync(
                definition.Id,
                validationSnapshotId,
                cancellationToken);

        RequireMatchingValidation(
            validation,
            current.Seal);

        return new(
            definition.Id,
            definition.SourceType,
            definition.OwnerOrganizationId,
            definition.ConcurrencyToken,
            validation.Id,
            current.Seal.Draft,
            current.Seal.ContentSha256,
            current.Seal.ContractFingerprint,
            current.Seal.DraftFingerprint);
    }

    internal async Task AddTestRunAuditAsync(
        Guid scriptDefinitionId,
        Arty.Application.Artimation
            .ArtimationActorContext actor,
        string eventType,
        object metadata,
        CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        AddAudit(
            definition,
            
                null,
            actor,
            eventType,
            metadata);
    }
}