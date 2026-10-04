using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationScriptTenantService
{
    private const int MaximumManifestBytes = 262_144;

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private static readonly Regex ScriptKeyPattern =
        new(
            "^[a-z0-9][a-z0-9._-]{2,127}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private readonly TenantDbContext _db;
    private readonly IArtimationScriptContentProtector _protector;

    public ArtimationScriptTenantService(
        TenantDbContext db,
        IArtimationScriptContentProtector protector)
    {
        _db = db ??
            throw new ArgumentNullException(
                nameof(db));

        _protector = protector ??
            throw new ArgumentNullException(
                nameof(protector));
    }

    public async Task<ArtimationScriptDefinitionState>
        CreateAsync(
            CreateArtimationScriptCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        RequireOwnerActor(
            command.Actor,
            command.OwnerOrganizationId);

        var sourceType =
            NormalizeSourceType(
                command.SourceType);

        var key =
            NormalizeKey(
                command.Key);

        if (
            await _db.ArtimationScriptDefinitions
                .AnyAsync(
                    value => value.Key == key,
                    cancellationToken))
        {
            throw Policy(
                "artimation.script.key.conflict",
                $"Governed Script key '{key}' already exists.");
        }

        var userId =
            RequireUser(command.Actor);

        var now =
            DateTime.UtcNow;

        var definition =
            new ArtimationScriptDefinition
            {
                Key = key,
                SourceType = sourceType,
                OwnerOrganizationId =
                    command.OwnerOrganizationId,
                Status =
                    ArtimationLifecycleStatuses.Draft,
                ConcurrencyToken =
                    Guid.NewGuid(),
                CreatedByUserId =
                    userId,
                UpdatedByUserId =
                    userId,
                CreatedAtUtc =
                    now,
                UpdatedAtUtc =
                    now
            };

        _db.ArtimationScriptDefinitions.Add(
            definition);

        AddAudit(
            definition,
            null,
            command.Actor,
            "artimation.script.created",
            new
            {
                definition.Key,
                definition.SourceType,
                definition.OwnerOrganizationId
            });

        await SaveAsync(cancellationToken);

        return State(definition);
    }

    public async Task<
        IReadOnlyList<ArtimationScriptDefinitionState>>
        ListAsync(
            Guid ownerOrganizationId,
            ArtimationActorContext actor,
            int take = 100,
            CancellationToken cancellationToken = default)
    {
        RequireOwnerActor(
            actor,
            ownerOrganizationId);

        var boundedTake =
            Math.Clamp(
                take,
                1,
                200);

        return await _db
            .ArtimationScriptDefinitions
            .AsNoTracking()
            .Where(
                value =>
                    value.OwnerOrganizationId ==
                        ownerOrganizationId)
            .OrderBy(value => value.Key)
            .Take(boundedTake)
            .Select(
                value =>
                    new ArtimationScriptDefinitionState(
                        value.Id,
                        value.Key,
                        value.SourceType,
                        value.OwnerOrganizationId,
                        value.Status,
                        value.CurrentPublishedVersionNumber,
                        value.DraftBaseVersionNumber,
                        value.DraftContentCiphertext != null,
                        value.ConcurrencyToken,
                        value.CreatedAtUtc,
                        value.UpdatedAtUtc))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<ArtimationScriptDefinitionState>
        GetAsync(
            Guid scriptDefinitionId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        return State(definition);
    }

    public async Task<ArtimationScriptDraftState>
        GetDraftAsync(
            Guid scriptDefinitionId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        var current =
            await RequireCurrentDraftAsync(
                definition,
                cancellationToken);

        return DraftState(
            definition,
            current);
    }

    public async Task<ArtimationScriptDefinitionState>
        SaveDraftAsync(
            SaveArtimationScriptDraftCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetOwnedDefinitionAsync(
                command.ScriptDefinitionId,
                command.Actor,
                cancellationToken);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        var seal =
            ArtimationScriptRules.Seal(
                command.Draft);

        var protectedContent =
            await _protector.ProtectAsync(
                definition.OwnerOrganizationId,
                definition.Id,
                "draft",
                seal.Draft.Content,
                cancellationToken);

        definition.DraftMetadataJson =
            CanonicalMetadataJson(
                seal.Draft);

        definition.DraftContentCiphertext =
            protectedContent.Ciphertext;

        definition.DraftContentProtectionKeyId =
            protectedContent.KeyId;

        definition.DraftContentProtectionAlgorithm =
            protectedContent.Algorithm;

        definition.DraftContentSha256 =
            seal.ContentSha256;

        definition.DraftContractFingerprint =
            seal.ContractFingerprint;

        definition.DraftFingerprint =
            seal.DraftFingerprint;

        definition.DraftBaseVersionNumber =
            definition.CurrentPublishedVersionNumber;

        definition.UpdatedByUserId =
            RequireUser(command.Actor);

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            definition,
            null,
            command.Actor,
            "artimation.script.draft_saved",
            new
            {
                seal.ContentSha256,
                seal.ContractFingerprint,
                seal.DraftFingerprint,
                definition.DraftBaseVersionNumber
            });

        await SaveAsync(cancellationToken);

        return State(definition);
    }

    public async Task<ArtimationScriptValidationSnapshotState>
        ValidateDraftAsync(
            ValidateArtimationScriptDraftCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetOwnedDefinitionAsync(
                command.ScriptDefinitionId,
                command.Actor,
                cancellationToken);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        var current =
            await RequireCurrentDraftAsync(
                definition,
                cancellationToken);

        var snapshot =
            new ArtimationScriptValidationSnapshot
            {
                ScriptDefinitionId =
                    definition.Id,
                DraftFingerprint =
                    current.Seal.DraftFingerprint,
                ContentSha256 =
                    current.Seal.ContentSha256,
                ContractFingerprint =
                    current.Seal.ContractFingerprint,
                ValidatorContractVersion =
                    ArtimationScriptValidationContracts
                        .CurrentVersion,
                Succeeded = true,
                DiagnosticsJson = "[]",
                ValidatedByUserId =
                    RequireUser(command.Actor),
                ValidatedAtUtc =
                    SnapshotTimestampUtc()
            };

        snapshot.SnapshotFingerprint =
            ValidationSnapshotFingerprint(
                snapshot);

        _db.ArtimationScriptValidationSnapshots.Add(
            snapshot);

        AddAudit(
            definition,
            null,
            command.Actor,
            "artimation.script.validated",
            new
            {
                ValidationSnapshotId =
                    snapshot.Id,
                snapshot.DraftFingerprint,
                snapshot.ContentSha256,
                snapshot.ContractFingerprint,
                snapshot.SnapshotFingerprint
            });

        await SaveAsync(cancellationToken);

        return ValidationState(snapshot);
    }

    /*
     * Trusted runtime boundary only.
     * No authoring endpoint accepts a client-supplied successful
     * test result. Step 241E runner execution calls this after a
     * fenced governed test run produces its typed manifest.
     */
    public async Task<ArtimationScriptTestSnapshotState>
        RecordTestSnapshotAsync(
            RecordArtimationScriptTestSnapshotCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetOwnedDefinitionAsync(
                command.ScriptDefinitionId,
                command.Actor,
                cancellationToken);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        var current =
            await RequireCurrentDraftAsync(
                definition,
                cancellationToken);

        var validation =
            await LoadValidationAsync(
                definition.Id,
                command.ValidationSnapshotId,
                cancellationToken);

        RequireMatchingValidation(
            validation,
            current.Seal);

        ValidateTestIdentity(
            command,
            current.Seal);

        var manifest =
            NormalizeOutputManifest(
                command.OutputManifestJson,
                current.Seal.Draft.Outputs,
                command.Succeeded);

        using var manifestDocument =
            JsonDocument.Parse(manifest);

        var manifestFingerprint =
            ArtimationFingerprint.ComputeObject(
                manifestDocument.RootElement.Clone());

        var snapshot =
            new ArtimationScriptTestSnapshot
            {
                ScriptDefinitionId =
                    definition.Id,
                ValidationSnapshotId =
                    validation.Id,
                DraftFingerprint =
                    current.Seal.DraftFingerprint,
                ContentSha256 =
                    current.Seal.ContentSha256,
                ContractFingerprint =
                    current.Seal.ContractFingerprint,
                ExecutionId =
                    command.ExecutionId,
                TargetOrganizationId =
                    command.TargetOrganizationId,
                ConnectionId =
                    command.ConnectionId,
                ConnectionVersionId =
                    command.ConnectionVersionId,
                ConnectionFingerprint =
                    command.ConnectionFingerprint
                        .Trim()
                        .ToLowerInvariant(),
                RunnerInstanceId =
                    command.RunnerInstanceId,
                RunnerType =
                    command.RunnerType.Trim(),
                RunnerApplicationVersion =
                    RequireText(
                        command.RunnerApplicationVersion,
                        100,
                        "artimation.script.test.runner_version"),
                RunnerBuildSha256 =
                    command.RunnerBuildSha256
                        .Trim()
                        .ToLowerInvariant(),
                RuntimeEngine =
                    command.RuntimeEngine.Trim(),
                Succeeded =
                    command.Succeeded,
                OutputManifestJson =
                    manifest,
                OutputManifestFingerprint =
                    manifestFingerprint,
                FailureCode =
                    NormalizeFailureCode(
                        command.Succeeded,
                        command.FailureCode),
                TestedByUserId =
                    RequireUser(command.Actor),
                TestedAtUtc =
                    SnapshotTimestampUtc()
            };

        snapshot.SnapshotFingerprint =
            TestSnapshotFingerprint(
                snapshot);

        _db.ArtimationScriptTestSnapshots.Add(
            snapshot);

        AddAudit(
            definition,
            null,
            command.Actor,
            "artimation.script.test_snapshot_recorded",
            new
            {
                TestSnapshotId =
                    snapshot.Id,
                snapshot.ValidationSnapshotId,
                snapshot.ExecutionId,
                snapshot.TargetOrganizationId,
                snapshot.ConnectionId,
                snapshot.ConnectionVersionId,
                snapshot.ConnectionFingerprint,
                snapshot.RunnerInstanceId,
                snapshot.RunnerType,
                snapshot.RunnerApplicationVersion,
                snapshot.RunnerBuildSha256,
                snapshot.Succeeded,
                snapshot.OutputManifestFingerprint,
                snapshot.FailureCode
            });

        await SaveAsync(cancellationToken);

        return TestState(snapshot);
    }

    public async Task<ArtimationScriptPublishedVersionState>
        PublishAsync(
            PublishArtimationScriptCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetOwnedDefinitionAsync(
                command.ScriptDefinitionId,
                command.Actor,
                cancellationToken);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            definition.DraftBaseVersionNumber !=
                definition.CurrentPublishedVersionNumber)
        {
            throw new ArtimationConcurrencyException(
                "Governed Script draft is based on an older published version.");
        }

        var current =
            await RequireCurrentDraftAsync(
                definition,
                cancellationToken);

        var validation =
            await LoadValidationAsync(
                definition.Id,
                command.ValidationSnapshotId,
                cancellationToken);

        RequireMatchingValidation(
            validation,
            current.Seal);

        var test =
            await _db.ArtimationScriptTestSnapshots
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.TestSnapshotId &&
                        value.ScriptDefinitionId ==
                            definition.Id,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "The exact governed Script test snapshot was not found.");

        RequireMatchingTest(
            test,
            validation,
            current.Seal);

        var versionNumber =
            checked(
                (
                    definition.CurrentPublishedVersionNumber ??
                    0
                ) +
                1);

        var protectedContent =
            await _protector.ProtectAsync(
                definition.OwnerOrganizationId,
                definition.Id,
                "version:" +
                    versionNumber.ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture),
                current.Seal.Draft.Content,
                cancellationToken);

        var publicationFingerprint =
            ArtimationFingerprint.ComputeObject(
                new
                {
                    definition.Id,
                    definition.Key,
                    definition.SourceType,
                    definition.OwnerOrganizationId,
                    versionNumber,
                    current.Seal.ContentSha256,
                    current.Seal.ContractFingerprint,
                    ValidationSnapshotFingerprint =
                        ValidationSnapshotFingerprint(
                            validation),
                    TestSnapshotFingerprint =
                        TestSnapshotFingerprint(
                            test)
                });

        var now =
            DateTime.UtcNow;

        var version =
            new ArtimationScriptVersion
            {
                ScriptDefinitionId =
                    definition.Id,
                VersionNumber =
                    versionNumber,
                Name =
                    current.Seal.Draft.Name,
                Description =
                    current.Seal.Draft.Description,
                RuntimeEngine =
                    current.Seal.Draft.RuntimeEngine,
                ContentCiphertext =
                    protectedContent.Ciphertext,
                ContentProtectionKeyId =
                    protectedContent.KeyId,
                ContentProtectionAlgorithm =
                    protectedContent.Algorithm,
                ContentSha256 =
                    current.Seal.ContentSha256,
                ParametersJson =
                    CanonicalJson(
                        current.Seal.Draft.Parameters),
                OutputsJson =
                    CanonicalJson(
                        current.Seal.Draft.Outputs),
                RequiredModulesJson =
                    CanonicalJson(
                        current.Seal.Draft.RequiredModules),
                RequiredRunnerCapabilitiesJson =
                    CanonicalJson(
                        current.Seal.Draft
                            .RequiredRunnerCapabilities),
                ContractFingerprint =
                    current.Seal.ContractFingerprint,
                PublicationFingerprint =
                    publicationFingerprint,
                ValidationSnapshotId =
                    validation.Id,
                TestSnapshotId =
                    test.Id,
                PublishedByUserId =
                    RequireUser(command.Actor),
                PublishedAtUtc =
                    now
            };

        _db.ArtimationScriptVersions.Add(
            version);

        definition.CurrentPublishedVersionNumber =
            versionNumber;

        definition.Status =
            ArtimationLifecycleStatuses.Published;

        ClearDraft(definition);

        definition.UpdatedByUserId =
            RequireUser(command.Actor);

        definition.UpdatedAtUtc =
            now;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            definition,
            version.Id,
            command.Actor,
            "artimation.script.published",
            new
            {
                version.VersionNumber,
                version.ContentSha256,
                version.ContractFingerprint,
                version.PublicationFingerprint,
                version.ValidationSnapshotId,
                version.TestSnapshotId,
                version.RuntimeEngine
            });

        await SaveAsync(cancellationToken);

        return VersionState(
            definition,
            version);
    }

    public async Task<
        IReadOnlyList<ArtimationScriptPublishedVersionState>>
        ListVersionsAsync(
            Guid scriptDefinitionId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        var versions =
            await _db.ArtimationScriptVersions
                .AsNoTracking()
                .Where(
                    value =>
                        value.ScriptDefinitionId ==
                            definition.Id)
                .OrderByDescending(
                    value =>
                        value.VersionNumber)
                .ToArrayAsync(
                    cancellationToken);

        return versions
            .Select(
                value =>
                    VersionState(
                        definition,
                        value))
            .ToArray();
    }

    public async Task<ArtimationScriptPublishedSourceState>
        GetPublishedSourceAsync(
            Guid scriptDefinitionId,
            Guid scriptVersionId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        var definition =
            await GetOwnedDefinitionAsync(
                scriptDefinitionId,
                actor,
                cancellationToken);

        var version =
            await _db.ArtimationScriptVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scriptVersionId &&
                        value.ScriptDefinitionId ==
                            definition.Id,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "Published governed Script version was not found.");

        ValidatePublishedVersion(version);

        var content =
            await _protector.UnprotectAsync(
                definition.OwnerOrganizationId,
                definition.Id,
                "version:" +
                    version.VersionNumber.ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture),
                version.ContentCiphertext,
                version.ContentProtectionKeyId,
                version.ContentProtectionAlgorithm,
                cancellationToken);

        var seal =
            ArtimationScriptRules.Seal(
                new ArtimationScriptDraft(
                    version.Name,
                    version.Description,
                    version.RuntimeEngine,
                    content,
                    Deserialize<
                        ArtimationScriptParameterDefinition>(
                            version.ParametersJson),
                    Deserialize<
                        ArtimationScriptOutputDefinition>(
                            version.OutputsJson),
                    Deserialize<
                        ArtimationScriptModuleRequirement>(
                            version.RequiredModulesJson),
                    Deserialize<string>(
                        version.RequiredRunnerCapabilitiesJson)));

        if (
            !string.Equals(
                seal.ContentSha256,
                version.ContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                seal.ContractFingerprint,
                version.ContractFingerprint,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.version.integrity_failed",
                "Published governed Script source no longer matches its immutable hashes.");
        }

        return new(
            VersionState(
                definition,
                version),
            content);
    }

    /*
     * Server/runtime-only exact published source resolution.
     *
     * This method is intentionally not mapped to an HTTP endpoint.
     * Human source browsing remains governed by direct-owner authority.
     * Runtime callers must already possess a pinned target execution
     * binding and must select the exact owner/definition/version.
     */
    public async Task<ArtimationScriptPublishedSourceState>
        GetPublishedExecutionSourceAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            Guid scriptVersionId,
            CancellationToken cancellationToken = default)
    {
        if (
            ownerOrganizationId == Guid.Empty ||
            scriptDefinitionId == Guid.Empty ||
            scriptVersionId == Guid.Empty)
        {
            throw new ArtimationNotFoundException(
                "Published governed Script execution identity is invalid.");
        }

        var definition =
            await _db.ArtimationScriptDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scriptDefinitionId &&
                        value.OwnerOrganizationId ==
                            ownerOrganizationId,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "Published governed Script was not found in the selected owning Organization.");

        if (
            string.Equals(
                definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.runtime.retired",
                "Retired governed Scripts cannot authorize new runtime execution.");
        }

        var version =
            await _db.ArtimationScriptVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scriptVersionId &&
                        value.ScriptDefinitionId ==
                            definition.Id,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "The exact published governed Script Version was not found.");

        ValidatePublishedVersion(
            version);

        var content =
            await _protector.UnprotectAsync(
                definition.OwnerOrganizationId,
                definition.Id,
                "version:" +
                    version.VersionNumber.ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture),
                version.ContentCiphertext,
                version.ContentProtectionKeyId,
                version.ContentProtectionAlgorithm,
                cancellationToken);

        var seal =
            ArtimationScriptRules.Seal(
                new ArtimationScriptDraft(
                    version.Name,
                    version.Description,
                    version.RuntimeEngine,
                    content,
                    Deserialize<
                        ArtimationScriptParameterDefinition>(
                            version.ParametersJson),
                    Deserialize<
                        ArtimationScriptOutputDefinition>(
                            version.OutputsJson),
                    Deserialize<
                        ArtimationScriptModuleRequirement>(
                            version.RequiredModulesJson),
                    Deserialize<string>(
                        version.RequiredRunnerCapabilitiesJson)));

        if (
            !string.Equals(
                seal.ContentSha256,
                version.ContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                seal.ContractFingerprint,
                version.ContractFingerprint,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.version.integrity_failed",
                "Published governed Script source no longer matches its immutable hashes.");
        }

        return new(
            VersionState(
                definition,
                version),
            content);
    }
    /// <summary>Bound runtime callers require the original approved publication chain before private source delivery.</summary>
    internal async Task<ArtimationScriptPublishedSourceState> GetVerifiedPublishedExecutionSourceAsync(
        Guid ownerOrganizationId, Guid scriptDefinitionId, Guid scriptVersionId,
        CancellationToken cancellationToken = default)
    {
        var before = await LoadRuntimePublicationApprovalAsync(ownerOrganizationId,
            scriptDefinitionId, scriptVersionId, cancellationToken);
        var source = await GetPublishedExecutionSourceAsync(ownerOrganizationId,
            scriptDefinitionId, scriptVersionId, cancellationToken);
        var seal = ArtimationScriptRules.Seal(new ArtimationScriptDraft(source.Version.Name,
            source.Version.Description, source.Version.RuntimeEngine, source.Content, source.Version.Parameters,
            source.Version.Outputs, source.Version.RequiredModules, source.Version.RequiredRunnerCapabilities));
        RequireMatchingValidation(before.Validation, seal);
        RequireMatchingTest(before.Test, before.Validation, seal);
        if (source.Version.PublicationFingerprint != before.Version.PublicationFingerprint ||
            source.Version.ContentSha256 != before.Version.ContentSha256 ||
            source.Version.ContractFingerprint != before.Version.ContractFingerprint ||
            source.Version.SourceType != before.Definition.SourceType || source.Version.OwnerOrganizationId != ownerOrganizationId)
            throw Policy("artimation.script.runtime.publication_changed", "The exact approved Script publication changed during source resolution.");
        // Unprotect may await a remote key provider. Reload liveness and the complete immutable approval chain afterward.
        var after = await LoadRuntimePublicationApprovalAsync(ownerOrganizationId,
            scriptDefinitionId, scriptVersionId, cancellationToken);
        if (after.Version.PublicationFingerprint != before.Version.PublicationFingerprint ||
            after.Version.ContentSha256 != source.Version.ContentSha256 ||
            after.Version.ContractFingerprint != source.Version.ContractFingerprint ||
            after.Definition.SourceType != source.Version.SourceType)
            throw Policy("artimation.script.runtime.publication_changed", "The exact approved Script publication changed during source resolution.");
        cancellationToken.ThrowIfCancellationRequested();
        return source;
    }

    // Output admission reads the immutable approval contract only. It never decrypts
    // script content, repeats execution, or resolves environment credentials.
    internal async Task<ArtimationScriptPublishedVersionState> RequireVerifiedOutputPolicyAsync(
        Guid owner, Guid definitionId, Guid versionId, CancellationToken cancellationToken)
    {
        var approval = await LoadRuntimePublicationApprovalAsync(owner, definitionId, versionId, cancellationToken);
        var version = VersionState(approval.Definition, approval.Version);
        var normalized = ArtimationScriptRules.Seal(new ArtimationScriptDraft(version.Name, version.Description,
            version.RuntimeEngine, "# Metadata contract validation", version.Parameters, version.Outputs,
            version.RequiredModules, version.RequiredRunnerCapabilities));
        if (normalized.ContractFingerprint != version.ContractFingerprint)
            throw Policy("artimation.script.runtime.approval_invalid", "The immutable governed output contract is invalid.");
        return version;
    }
    /// <summary>Final delivery checks the already prepared plaintext against current approval metadata without calling unprotect again.</summary>
    internal async Task<ArtimationScriptPublishedSourceState> RequireVerifiedPublishedBindingAsync(
        Guid ownerOrganizationId, Guid scriptDefinitionId, Guid scriptVersionId, string preparedContent,
        CancellationToken cancellationToken = default)
    {
        var approval = await LoadRuntimePublicationApprovalAsync(ownerOrganizationId,
            scriptDefinitionId, scriptVersionId, cancellationToken);
        var version = VersionState(approval.Definition, approval.Version);
        var seal = ArtimationScriptRules.Seal(new ArtimationScriptDraft(version.Name, version.Description,
            version.RuntimeEngine, preparedContent, version.Parameters, version.Outputs,
            version.RequiredModules, version.RequiredRunnerCapabilities));
        RequireMatchingValidation(approval.Validation, seal);
        RequireMatchingTest(approval.Test, approval.Validation, seal);
        if (seal.ContentSha256 != version.ContentSha256 || seal.ContractFingerprint != version.ContractFingerprint)
            throw Policy("artimation.script.runtime.publication_changed", "Prepared governed Script source does not match its exact approved publication.");
        cancellationToken.ThrowIfCancellationRequested();
        return new(version, preparedContent);
    }
    private async Task<(ArtimationScriptDefinition Definition, ArtimationScriptVersion Version,
        ArtimationScriptValidationSnapshot Validation, ArtimationScriptTestSnapshot Test)>
        LoadRuntimePublicationApprovalAsync(Guid owner, Guid definitionId, Guid versionId, CancellationToken cancellationToken)
    {
        var definition = await _db.ArtimationScriptDefinitions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == definitionId && value.OwnerOrganizationId == owner, cancellationToken)
            ?? throw new ArtimationNotFoundException("The exact governed Script owner publication was not found.");
        var version = await _db.ArtimationScriptVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == versionId && value.ScriptDefinitionId == definitionId, cancellationToken)
            ?? throw new ArtimationNotFoundException("The exact governed Script publication was not found.");
        if (definition.Status is not (ArtimationLifecycleStatuses.Draft or ArtimationLifecycleStatuses.Published) ||
            definition.SourceType is not (ArtimationRecipeSourceTypes.Organization or ArtimationRecipeSourceTypes.Provider) ||
            !definition.CurrentPublishedVersionNumber.HasValue || definition.CurrentPublishedVersionNumber < version.VersionNumber)
            throw Policy("artimation.script.runtime.retired", "The governed Script is unavailable for runtime source delivery.");
        ValidatePublishedVersion(version);
        var validation = await LoadValidationAsync(definitionId, version.ValidationSnapshotId, cancellationToken);
        var test = await _db.ArtimationScriptTestSnapshots.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == version.TestSnapshotId && value.ScriptDefinitionId == definitionId, cancellationToken)
            ?? throw new ArtimationNotFoundException("The approved governed Script test snapshot was not found.");
        if (!validation.Succeeded || validation.ValidatorContractVersion != ArtimationScriptValidationContracts.CurrentVersion ||
            !test.Succeeded || test.ValidationSnapshotId != validation.Id ||
            validation.ContentSha256 != version.ContentSha256 || test.ContentSha256 != version.ContentSha256 ||
            validation.ContractFingerprint != version.ContractFingerprint || test.ContractFingerprint != version.ContractFingerprint ||
            test.DraftFingerprint != validation.DraftFingerprint || test.RuntimeEngine != version.RuntimeEngine ||
            test.RunnerType != ArtimationRunnerTypes.Windows || test.SnapshotFingerprint != TestSnapshotFingerprint(test))
            throw Policy("artimation.script.runtime.approval_invalid", "The governed Script publication does not match its exact successful approval snapshots.");
        var manifest = NormalizeOutputManifest(test.OutputManifestJson,
            Deserialize<ArtimationScriptOutputDefinition>(version.OutputsJson), true);
        using var manifestDocument = JsonDocument.Parse(manifest);
        if (test.OutputManifestFingerprint != ArtimationFingerprint.ComputeObject(manifestDocument.RootElement.Clone()))
            throw Policy("artimation.script.runtime.approval_invalid", "The governed Script approval output manifest does not match its immutable seal.");
        // Preserve exactly PublishAsync's historical formula, property labels and snapshot timestamp precision.
        var publication = ArtimationFingerprint.ComputeObject(new
        {
            definition.Id, definition.Key, definition.SourceType, definition.OwnerOrganizationId,
            versionNumber = version.VersionNumber, version.ContentSha256, version.ContractFingerprint,
            ValidationSnapshotFingerprint = ValidationSnapshotFingerprint(validation),
            TestSnapshotFingerprint = TestSnapshotFingerprint(test)
        });
        if (publication != version.PublicationFingerprint)
            throw Policy("artimation.script.runtime.approval_invalid", "The governed Script publication does not match its immutable approved publication seal.");
        return (definition, version, validation, test);
    }
    public async Task<ArtimationScriptDefinitionState>
        RetireAsync(
            RetireArtimationScriptCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetOwnedDefinitionAsync(
                command.ScriptDefinitionId,
                command.Actor,
                cancellationToken);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            return State(definition);
        }

        definition.Status =
            ArtimationLifecycleStatuses.Retired;

        ClearDraft(definition);

        definition.UpdatedByUserId =
            RequireUser(command.Actor);

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            definition,
            null,
            command.Actor,
            "artimation.script.retired",
            new
            {
                definition.CurrentPublishedVersionNumber
            });

        await SaveAsync(cancellationToken);

        return State(definition);
    }

    private async Task<ArtimationScriptDefinition>
        GetOwnedDefinitionAsync(
            Guid scriptDefinitionId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken)
    {
        if (scriptDefinitionId == Guid.Empty)
        {
            throw new ArtimationNotFoundException(
                "Governed Script identity is required.");
        }

        var definition =
            await _db.ArtimationScriptDefinitions
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scriptDefinitionId,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "Governed Script was not found.");

        RequireOwnerActor(
            actor,
            definition.OwnerOrganizationId);

        return definition;
    }

    private async Task<CurrentDraft>
        RequireCurrentDraftAsync(
            ArtimationScriptDefinition definition,
            CancellationToken cancellationToken)
    {
        if (
            string.IsNullOrWhiteSpace(
                definition.DraftMetadataJson) ||
            string.IsNullOrWhiteSpace(
                definition.DraftContentCiphertext) ||
            string.IsNullOrWhiteSpace(
                definition.DraftContentProtectionKeyId) ||
            string.IsNullOrWhiteSpace(
                definition.DraftContentProtectionAlgorithm) ||
            string.IsNullOrWhiteSpace(
                definition.DraftContentSha256) ||
            string.IsNullOrWhiteSpace(
                definition.DraftContractFingerprint) ||
            string.IsNullOrWhiteSpace(
                definition.DraftFingerprint))
        {
            throw Policy(
                "artimation.script.draft.required",
                "Governed Script does not contain a complete draft.");
        }

        StoredMetadata metadata;

        try
        {
            metadata =
                JsonSerializer.Deserialize<StoredMetadata>(
                    definition.DraftMetadataJson,
                    JsonOptions) ??
                throw new JsonException(
                    "Script metadata is empty.");
        }
        catch (JsonException)
        {
            throw Policy(
                "artimation.script.draft.metadata_invalid",
                "Persisted governed Script draft metadata is invalid.");
        }

        var content =
            await _protector.UnprotectAsync(
                definition.OwnerOrganizationId,
                definition.Id,
                "draft",
                definition.DraftContentCiphertext,
                definition.DraftContentProtectionKeyId,
                definition.DraftContentProtectionAlgorithm,
                cancellationToken);

        var seal =
            ArtimationScriptRules.Seal(
                new ArtimationScriptDraft(
                    metadata.Name,
                    metadata.Description,
                    metadata.RuntimeEngine,
                    content,
                    metadata.Parameters ??
                        Array.Empty<
                            ArtimationScriptParameterDefinition>(),
                    metadata.Outputs ??
                        Array.Empty<
                            ArtimationScriptOutputDefinition>(),
                    metadata.RequiredModules ??
                        Array.Empty<
                            ArtimationScriptModuleRequirement>(),
                    metadata.RequiredRunnerCapabilities ??
                        Array.Empty<string>()));

        if (
            !string.Equals(
                seal.ContentSha256,
                definition.DraftContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                seal.ContractFingerprint,
                definition.DraftContractFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                seal.DraftFingerprint,
                definition.DraftFingerprint,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.draft.integrity_failed",
                "Persisted governed Script draft no longer matches its immutable hashes.");
        }

        return new(
            seal,
            content);
    }

    private async Task<ArtimationScriptValidationSnapshot>
        LoadValidationAsync(
            Guid scriptDefinitionId,
            Guid validationSnapshotId,
            CancellationToken cancellationToken)
    {
        if (validationSnapshotId == Guid.Empty)
        {
            throw Policy(
                "artimation.script.validation.required",
                "A sealed validation snapshot is required.");
        }

        var validation =
            await _db.ArtimationScriptValidationSnapshots
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            validationSnapshotId &&
                        value.ScriptDefinitionId ==
                            scriptDefinitionId,
                    cancellationToken) ??
            throw new ArtimationNotFoundException(
                "The exact governed Script validation snapshot was not found.");

        if (
            !string.Equals(
                validation.SnapshotFingerprint,
                ValidationSnapshotFingerprint(
                    validation),
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.validation.integrity_failed",
                "Governed Script validation snapshot integrity validation failed.");
        }

        return validation;
    }

    private static void RequireMatchingValidation(
        ArtimationScriptValidationSnapshot validation,
        ArtimationScriptDraftSeal seal)
    {
        if (
            !validation.Succeeded ||
            validation.ValidatorContractVersion !=
                ArtimationScriptValidationContracts.CurrentVersion ||
            !string.Equals(
                validation.DraftFingerprint,
                seal.DraftFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                validation.ContentSha256,
                seal.ContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                validation.ContractFingerprint,
                seal.ContractFingerprint,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.validation.required",
                "The exact current governed Script draft must pass validation before testing or publication.");
        }
    }

    private static void RequireMatchingTest(
        ArtimationScriptTestSnapshot test,
        ArtimationScriptValidationSnapshot validation,
        ArtimationScriptDraftSeal seal)
    {
        if (
            !string.Equals(
                test.SnapshotFingerprint,
                TestSnapshotFingerprint(test),
                StringComparison.Ordinal) ||
            !test.Succeeded ||
            test.ValidationSnapshotId != validation.Id ||
            !string.Equals(
                test.DraftFingerprint,
                seal.DraftFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                test.ContentSha256,
                seal.ContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                test.ContractFingerprint,
                seal.ContractFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                test.RuntimeEngine,
                seal.Draft.RuntimeEngine,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.test.required",
                "The exact current governed Script draft must have a successful sealed runner test before publication.");
        }
    }

    private static void ValidateTestIdentity(
        RecordArtimationScriptTestSnapshotCommand command,
        ArtimationScriptDraftSeal seal)
    {
        if (
            command.ValidationSnapshotId == Guid.Empty ||
            command.ExecutionId == Guid.Empty ||
            command.TargetOrganizationId == Guid.Empty ||
            command.ConnectionId == Guid.Empty ||
            command.ConnectionVersionId == Guid.Empty ||
            command.RunnerInstanceId == Guid.Empty)
        {
            throw Policy(
                "artimation.script.test.identity_invalid",
                "A sealed Script test requires execution, target, connection, and runner identities.");
        }

        if (
            !string.Equals(
                command.RunnerType,
                ArtimationRunnerTypes.Windows,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.test.runner_invalid",
                "Governed PowerShell tests require the Windows Runner.");
        }

        if (
            !string.Equals(
                command.RuntimeEngine,
                seal.Draft.RuntimeEngine,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.test.runtime_mismatch",
                "The tested PowerShell runtime must match the exact Script draft.");
        }

        if (
            !ArtimationGovernanceRules.IsSha256(
                command.ConnectionFingerprint) ||
            !ArtimationGovernanceRules.IsSha256(
                command.RunnerBuildSha256))
        {
            throw Policy(
                "artimation.script.test.fingerprint_invalid",
                "Connection and runner build fingerprints must be canonical SHA-256 values.");
        }
    }

    private static string NormalizeOutputManifest(
        string json,
        IReadOnlyList<
            ArtimationScriptOutputDefinition>
                declaredOutputs,
        bool requireComplete)
    {
        if (
            string.IsNullOrWhiteSpace(json) ||
            Encoding.UTF8.GetByteCount(json) >
                MaximumManifestBytes)
        {
            throw Policy(
                "artimation.script.test.manifest_invalid",
                "Governed Script test output manifest is missing or exceeds its size limit.");
        }

        string canonical;

        try
        {
            canonical =
                ArtimationFingerprint.CanonicalizeJson(
                    json);
        }
        catch (Exception exception)
            when (
                exception is JsonException ||
                exception is ArgumentException)
        {
            throw Policy(
                "artimation.script.test.manifest_invalid",
                "Governed Script test output manifest is invalid JSON.");
        }

        using var document =
            JsonDocument.Parse(canonical);

        var root =
            document.RootElement;

        if (
            root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(
                "outputs",
                out var outputs) ||
            outputs.ValueKind != JsonValueKind.Array)
        {
            throw Policy(
                "artimation.script.test.manifest_shape",
                "Governed Script test output manifest must contain an outputs array.");
        }

        EnsureManifestFields(root, "outputs");

        var declared =
            declaredOutputs.ToDictionary(
                value => value.Key,
                StringComparer.Ordinal);

        var observed =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var output in
                outputs.EnumerateArray())
        {
            if (
                output.ValueKind != JsonValueKind.Object ||
                !TryText(
                    output,
                    "key",
                    out var key) ||
                !TryText(
                    output,
                    "kind",
                    out var kind) ||
                !TryText(
                    output,
                    "sha256",
                    out var sha256) ||
                !output.TryGetProperty(
                    "bytes",
                    out var bytesElement) ||
                bytesElement.ValueKind !=
                    JsonValueKind.Number ||
                !bytesElement.TryGetInt64(
                    out var bytes) ||
                bytes < 0 ||
                !ArtimationGovernanceRules.IsSha256(
                    sha256))
            {
                throw Policy(
                    "artimation.script.test.manifest_output_invalid",
                    "Governed Script test output manifest contains an invalid output record.");
            }

            EnsureManifestFields(
                output, "key", "kind", "fileName", "contentType", "bytes", "sha256");

            if (
                !declared.TryGetValue(
                    key,
                    out var expected) ||
                !observed.Add(key) ||
                !string.Equals(
                    expected.Kind,
                    kind,
                    StringComparison.Ordinal))
            {
                throw Policy(
                    "artimation.script.test.manifest_contract_mismatch",
                    "Governed Script test outputs do not match the declared Script output contract.");
            }

            var expectedFileName =
                WindowsPowerShellRunnerRules.OutputFileName(expected);
            var expectedContentType =
                expected.ContentType ?? "application/json";

            if (!TryText(output, "fileName", out var fileName) ||
                !TryText(output, "contentType", out var contentType) ||
                !string.Equals(expectedFileName, fileName, StringComparison.Ordinal) ||
                !string.Equals(expectedContentType, contentType, StringComparison.OrdinalIgnoreCase))
            {
                throw Policy(
                    "artimation.script.test.manifest_contract_mismatch",
                    "Governed Script test output metadata does not match the declared Script contract.");
            }
        }

        if (
            requireComplete &&
            (
                observed.Count != declared.Count ||
                declared.Keys.Any(
                    value =>
                        !observed.Contains(value))
            ))
        {
            throw Policy(
                "artimation.script.test.manifest_contract_mismatch",
                "A successful governed Script test must contain every declared output exactly once.");
        }

        return canonical;
    }

    private static void EnsureManifestFields(
        JsonElement value,
        params string[] allowedFields)
    {
        var observed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (!allowedFields.Contains(property.Name, StringComparer.Ordinal) ||
                !observed.Add(property.Name))
            {
                // Do not echo unknown property names or values: they can contain
                // script source, credentials, output bytes or diagnostics.
                throw Policy(
                    "artimation.script.test.manifest_fields_invalid",
                    "Governed Script test output manifest contains unexpected or duplicate fields.");
            }
        }
    }

    private static bool TryText(
        JsonElement element,
        string propertyName,
        out string value)
    {
        value = string.Empty;

        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                property.GetString()))
        {
            return false;
        }

        value = property.GetString()!;

        return true;
    }

    private static string? NormalizeFailureCode(
        bool succeeded,
        string? failureCode)
    {
        if (succeeded)
        {
            if (
                !string.IsNullOrWhiteSpace(
                    failureCode))
            {
                throw Policy(
                    "artimation.script.test.outcome_invalid",
                    "A successful governed Script test cannot contain a failure code.");
            }

            return null;
        }

        if (string.IsNullOrWhiteSpace(failureCode))
        {
            throw Policy(
                "artimation.script.test.failure_code_required",
                "A failed governed Script test requires a failure code.");
        }

        return ArtimationScriptDiagnosticRules.NormalizeFailureCode(failureCode);
    }

    private static string CanonicalMetadataJson(
        NormalizedArtimationScriptDraft draft)
    {
        return CanonicalJson(
            new StoredMetadata(
                draft.Name,
                draft.Description,
                draft.RuntimeEngine,
                draft.Parameters,
                draft.Outputs,
                draft.RequiredModules,
                draft.RequiredRunnerCapabilities));
    }

    private static string CanonicalJson(
        object value)
    {
        return ArtimationFingerprint.CanonicalizeJson(
            JsonSerializer.Serialize(
                value,
                JsonOptions));
    }

    private static DateTime SnapshotTimestampUtc()
    {
        // PostgreSQL timestamps retain microseconds. Normalize before sealing so
        // the exact immutable timestamp and fingerprint survive a fresh reload.
        var value = DateTime.UtcNow;
        return new DateTime(value.Ticks - value.Ticks % 10, DateTimeKind.Utc);
    }

    private static string ValidationSnapshotFingerprint(
        ArtimationScriptValidationSnapshot value)
    {
        return ArtimationFingerprint.ComputeObject(
            new
            {
                value.Id,
                value.ScriptDefinitionId,
                value.DraftFingerprint,
                value.ContentSha256,
                value.ContractFingerprint,
                value.ValidatorContractVersion,
                value.Succeeded,
                value.DiagnosticsJson,
                value.ValidatedByUserId,
                value.ValidatedAtUtc
            });
    }

    private static string TestSnapshotFingerprint(
        ArtimationScriptTestSnapshot value)
    {
        return ArtimationFingerprint.ComputeObject(
            new
            {
                value.Id,
                value.ScriptDefinitionId,
                value.ValidationSnapshotId,
                value.DraftFingerprint,
                value.ContentSha256,
                value.ContractFingerprint,
                value.ExecutionId,
                value.TargetOrganizationId,
                value.ConnectionId,
                value.ConnectionVersionId,
                value.ConnectionFingerprint,
                value.RunnerInstanceId,
                value.RunnerType,
                value.RunnerApplicationVersion,
                value.RunnerBuildSha256,
                value.RuntimeEngine,
                value.Succeeded,
                value.OutputManifestFingerprint,
                value.FailureCode,
                value.TestedByUserId,
                value.TestedAtUtc
            });
    }

    private static void ValidatePublishedVersion(
        ArtimationScriptVersion value)
    {
        if (
            value.VersionNumber < 1 ||
            !ArtimationGovernanceRules.IsSha256(
                value.ContentSha256) ||
            !ArtimationGovernanceRules.IsSha256(
                value.ContractFingerprint) ||
            !ArtimationGovernanceRules.IsSha256(
                value.PublicationFingerprint) ||
            string.IsNullOrWhiteSpace(
                value.ContentCiphertext) ||
            string.IsNullOrWhiteSpace(
                value.ContentProtectionKeyId) ||
            !string.Equals(
                value.ContentProtectionAlgorithm,
                ArtimationScriptContentProtectionAlgorithms
                    .Aes256Gcm,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.version.invalid",
                "Published governed Script version integrity validation failed.");
        }
    }

    private static void ClearDraft(
        ArtimationScriptDefinition definition)
    {
        definition.DraftMetadataJson = null;
        definition.DraftContentCiphertext = null;
        definition.DraftContentProtectionKeyId = null;
        definition.DraftContentProtectionAlgorithm = null;
        definition.DraftContentSha256 = null;
        definition.DraftContractFingerprint = null;
        definition.DraftFingerprint = null;
        definition.DraftBaseVersionNumber = null;
    }

    private static void RequireOwnerActor(
        ArtimationActorContext actor,
        Guid ownerOrganizationId)
    {
        try
        {
            ArtimationGovernanceRules
                .ValidateDirectOwnerActor(
                    actor,
                    ownerOrganizationId);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw new UnauthorizedAccessException(
                "Governed Script lifecycle operations require the owning Organization direct workspace.",
                exception);
        }
    }

    private static Guid RequireUser(
        ArtimationActorContext actor)
    {
        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Governed Script lifecycle operations require an authenticated user.");
        }

        return actor.UserId.Value;
    }

    private static string NormalizeSourceType(
        string value)
    {
        if (
            string.Equals(
                value,
                ArtimationRecipeSourceTypes.Provider,
                StringComparison.Ordinal))
        {
            return ArtimationRecipeSourceTypes.Provider;
        }

        if (
            string.Equals(
                value,
                ArtimationRecipeSourceTypes.Organization,
                StringComparison.Ordinal))
        {
            return ArtimationRecipeSourceTypes.Organization;
        }

        throw Policy(
            "artimation.script.source_invalid",
            "Governed Script source must be Provider or Organization.");
    }

    private static string NormalizeKey(
        string value)
    {
        var normalized =
            value?.Trim().ToLowerInvariant() ??
            string.Empty;

        if (
            !ScriptKeyPattern.IsMatch(
                normalized))
        {
            throw Policy(
                "artimation.script.key_invalid",
                "Governed Script key must use the stable lowercase key format.");
        }

        return normalized;
    }

    private static string RequireText(
        string? value,
        int maximumLength,
        string code)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;

        if (
            normalized.Length < 1 ||
            normalized.Length > maximumLength)
        {
            throw Policy(
                code,
                $"Value must be 1-{maximumLength} characters.");
        }

        return normalized;
    }

    private static void EnsureWritable(
        ArtimationScriptDefinition definition)
    {
        if (
            string.Equals(
                definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw Policy(
                "artimation.script.retired",
                "Retired governed Scripts cannot be changed.");
        }
    }

    private static void EnsureToken(
        Guid current,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            current != expected)
        {
            throw new ArtimationConcurrencyException(
                "Governed Script concurrency token does not match.");
        }
    }

    private void AddAudit(
        ArtimationScriptDefinition definition,
        Guid? versionId,
        ArtimationActorContext actor,
        string eventType,
        object metadata)
    {
        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType = eventType,
                ArtimationScriptDefinitionId =
                    definition.Id,
                ArtimationScriptVersionId =
                    versionId,
                UserId = actor.UserId,
                ActorOrganizationId =
                    actor.ActorOrganizationId,
                TargetOrganizationId =
                    actor.TargetOrganizationId,
                AccessPath =
                    actor.AccessPath,
                Designation =
                    actor.Designation,
                AccessGrantId =
                    actor.AccessGrantId,
                MetadataJson =
                    CanonicalJson(metadata),
                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();

            throw new ArtimationConcurrencyException(
                "Governed Script state changed concurrently. Re-read before retrying.");
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();

            throw Policy(
                "artimation.script.persistence_conflict",
                "Governed Script persistence conflicts with an existing immutable record.");
        }
    }

    private static ArtimationScriptDefinitionState
        State(
            ArtimationScriptDefinition value)
    {
        return new(
            value.Id,
            value.Key,
            value.SourceType,
            value.OwnerOrganizationId,
            value.Status,
            value.CurrentPublishedVersionNumber,
            value.DraftBaseVersionNumber,
            value.DraftContentCiphertext != null,
            value.ConcurrencyToken,
            value.CreatedAtUtc,
            value.UpdatedAtUtc);
    }

    private static ArtimationScriptDraftState
        DraftState(
            ArtimationScriptDefinition definition,
            CurrentDraft current)
    {
        return new(
            definition.Id,
            definition.DraftBaseVersionNumber,
            current.Seal.Draft,
            current.Seal.ContentSha256,
            current.Seal.ContractFingerprint,
            current.Seal.DraftFingerprint,
            definition.ConcurrencyToken);
    }

    private static ArtimationScriptValidationSnapshotState
        ValidationState(
            ArtimationScriptValidationSnapshot value)
    {
        return new(
            value.Id,
            value.ScriptDefinitionId,
            value.DraftFingerprint,
            value.ContentSha256,
            value.ContractFingerprint,
            value.ValidatorContractVersion,
            value.Succeeded,
            value.DiagnosticsJson,
            value.ValidatedByUserId,
            value.ValidatedAtUtc,
            value.SnapshotFingerprint);
    }

    private static ArtimationScriptTestSnapshotState
        TestState(
            ArtimationScriptTestSnapshot value)
    {
        return new(
            value.Id,
            value.ScriptDefinitionId,
            value.ValidationSnapshotId,
            value.DraftFingerprint,
            value.ContentSha256,
            value.ContractFingerprint,
            value.ExecutionId,
            value.TargetOrganizationId,
            value.ConnectionId,
            value.ConnectionVersionId,
            value.ConnectionFingerprint,
            value.RunnerInstanceId,
            value.RunnerType,
            value.RunnerApplicationVersion,
            value.RunnerBuildSha256,
            value.RuntimeEngine,
            value.Succeeded,
            value.OutputManifestJson,
            value.OutputManifestFingerprint,
            value.FailureCode,
            value.TestedByUserId,
            value.TestedAtUtc,
            value.SnapshotFingerprint);
    }

    private static ArtimationScriptPublishedVersionState
        VersionState(
            ArtimationScriptDefinition definition,
            ArtimationScriptVersion version)
    {
        ValidatePublishedVersion(version);

        return new(
            definition.Id,
            version.Id,
            version.VersionNumber,
            definition.Key,
            definition.SourceType,
            definition.OwnerOrganizationId,
            version.Name,
            version.Description,
            version.RuntimeEngine,
            version.ContentSha256,
            version.ContractFingerprint,
            version.PublicationFingerprint,
            version.ValidationSnapshotId,
            version.TestSnapshotId,
            version.PublishedByUserId,
            version.PublishedAtUtc,
            Deserialize<
                ArtimationScriptParameterDefinition>(
                    version.ParametersJson),
            Deserialize<
                ArtimationScriptOutputDefinition>(
                    version.OutputsJson),
            Deserialize<
                ArtimationScriptModuleRequirement>(
                    version.RequiredModulesJson),
            Deserialize<string>(
                version.RequiredRunnerCapabilitiesJson));
    }

    private static T[] Deserialize<T>(
        string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T[]>(
                    json,
                    JsonOptions) ??
                Array.Empty<T>();
        }
        catch (JsonException)
        {
            throw Policy(
                "artimation.script.contract_invalid",
                "Persisted governed Script contract JSON is invalid.");
        }
    }

    private static ArtimationPolicyException Policy(
        string code,
        string message)
    {
        return new(
            code,
            message);
    }

    private sealed record StoredMetadata(
        string Name,
        string? Description,
        string RuntimeEngine,
        ArtimationScriptParameterDefinition[]? Parameters,
        ArtimationScriptOutputDefinition[]? Outputs,
        ArtimationScriptModuleRequirement[]? RequiredModules,
        string[]? RequiredRunnerCapabilities);

    private sealed record CurrentDraft(
        ArtimationScriptDraftSeal Seal,
        string Content);
}