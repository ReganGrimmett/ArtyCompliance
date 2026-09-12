using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services;

public sealed record
    CmmcCorrectedFrameworkMaintenanceState(
        Guid OrganizationId,
        Guid? CurrentFrameworkVersionId,
        string? CurrentVersionLabel,
        string? CurrentVersionStatus,
        string? CurrentControlTitle,
        bool CurrentDiscussionPresent,
        bool CurrentFurtherDiscussionPresent,
        bool CandidateExists,
        string? CandidateStatus,
        bool CandidateIsCurrent,
        string? CandidateControlTitle,
        bool CandidateDiscussionPresent,
        bool CandidateFurtherDiscussionPresent,
        bool ActivationPerformed,
        string State);

public sealed class
    CmmcCorrectedFrameworkActivationMaintenanceService
{
    private const string ReferenceControlCode =
        "AC.L2-3.1.1";

    private const string ReferenceControlExpectedTitle =
        "Authorized Access Control [CUI Data]";

    private readonly ArtyDbContext
        _controlPlaneDb;

    private readonly TenantDbContextResolver
        _tenantResolver;

    public CmmcCorrectedFrameworkActivationMaintenanceService(
        ArtyDbContext controlPlaneDb,
        TenantDbContextResolver tenantResolver)
    {
        _controlPlaneDb =
            controlPlaneDb;

        _tenantResolver =
            tenantResolver;
    }

    public async Task<
        IReadOnlyList<
            CmmcCorrectedFrameworkMaintenanceState>>
        InspectAllAsync(
            CancellationToken cancellationToken = default)
    {
        var organizationIds =
            await LoadProvisionedOrganizationIdsAsync(
                cancellationToken);

        var results =
            new List<
                CmmcCorrectedFrameworkMaintenanceState>();

        var failures =
            new List<Exception>();

        foreach (var organizationId in organizationIds)
        {
            try
            {
                await using var db =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                results.Add(
                    await InspectTenantAsync(
                        db,
                        organizationId,
                        activationPerformed: false,
                        cancellationToken));
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(
                    new InvalidOperationException(
                        $"Corrected CMMC source inspection failed for Organization {organizationId}. Root cause: {exception.Message}",
                        exception));
            }
        }

        ThrowIfFailures(
            "inspection",
            results.Count,
            failures);

        return results;
    }

    /*
     * STEP238IGCA_CONTROLLED_STAGE_ONLY_GATE
     *
     * Staging creates the corrected Draft Framework Version but
     * intentionally does not move CurrentPublishedVersionId and
     * does not migrate Assessment FrameworkVersionId pins.
     */
    public async Task<
        IReadOnlyList<
            CmmcCorrectedFrameworkMaintenanceState>>
        StageAllAsync(
            CancellationToken cancellationToken = default)
    {
        var organizationIds =
            await LoadProvisionedOrganizationIdsAsync(
                cancellationToken);

        var results =
            new List<
                CmmcCorrectedFrameworkMaintenanceState>();

        var failures =
            new List<Exception>();

        foreach (var organizationId in organizationIds)
        {
            try
            {
                await using var db =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                var before =
                    await InspectTenantAsync(
                        db,
                        organizationId,
                        activationPerformed: false,
                        cancellationToken);

                if (
                    string.Equals(
                        before.State,
                        "ActivatedOfficialSource",
                        StringComparison.Ordinal) ||
                    string.Equals(
                        before.State,
                        "ReadyToActivate",
                        StringComparison.Ordinal)
                )
                {
                    results.Add(
                        before);

                    continue;
                }

                if (
                    !string.Equals(
                        before.State,
                        "CandidateNotStaged",
                        StringComparison.Ordinal)
                )
                {
                    throw new InvalidOperationException(
                        $"Corrected CMMC candidate cannot be staged from source state '{before.State}'.");
                }

                await CmmcCorrectedFrameworkCandidateStager
                    .StageAsync(
                        db,
                        organizationId,
                        cancellationToken);

                var after =
                    await InspectTenantAsync(
                        db,
                        organizationId,
                        activationPerformed: false,
                        cancellationToken);

                if (
                    !string.Equals(
                        after.State,
                        "ReadyToActivate",
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        after.CandidateControlTitle,
                        ReferenceControlExpectedTitle,
                        StringComparison.Ordinal) ||
                    !after.CandidateDiscussionPresent ||
                    !after.CandidateFurtherDiscussionPresent ||
                    after.CandidateIsCurrent
                )
                {
                    throw new InvalidOperationException(
                        "Corrected CMMC candidate staging did not produce the expected official-source Draft while preserving the current published pointer.");
                }

                results.Add(
                    after);
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(
                    new InvalidOperationException(
                        $"Corrected CMMC candidate staging failed for Organization {organizationId}. Root cause: {exception.Message}",
                        exception));
            }
        }

        ThrowIfFailures(
            "staging",
            results.Count,
            failures);

        return results;
    }

    /*
     * Activation deliberately does not stage.
     *
     * A candidate must first survive StageAllAsync and appear as
     * ReadyToActivate. The canonical activation service performs
     * downstream semantic reconciliation inside its transaction.
     */
    public async Task<
        IReadOnlyList<
            CmmcCorrectedFrameworkMaintenanceState>>
        ActivateAllAsync(
            CancellationToken cancellationToken = default)
    {
        var organizationIds =
            await LoadProvisionedOrganizationIdsAsync(
                cancellationToken);

        var results =
            new List<
                CmmcCorrectedFrameworkMaintenanceState>();

        var failures =
            new List<Exception>();

        foreach (var organizationId in organizationIds)
        {
            try
            {
                await using var db =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                var before =
                    await InspectTenantAsync(
                        db,
                        organizationId,
                        activationPerformed: false,
                        cancellationToken);

                if (
                    string.Equals(
                        before.State,
                        "ActivatedOfficialSource",
                        StringComparison.Ordinal)
                )
                {
                    await BuiltInCmmcFrameworkSynchronizationVerifier
                        .VerifyAsync(
                            db,
                            organizationId,
                            cancellationToken);

                    results.Add(
                        before);

                    continue;
                }

                if (
                    !string.Equals(
                        before.State,
                        "ReadyToActivate",
                        StringComparison.Ordinal)
                )
                {
                    throw new InvalidOperationException(
                        $"Corrected CMMC activation requires a separately staged and validated candidate. Current state: {before.State}.");
                }

                var activation =
                    await CmmcCorrectedFrameworkActivationService
                        .ActivateAsync(
                            db,
                            organizationId,
                            new CmmcCorrectedFrameworkActivationActor(
                                BuiltInCmmcFrameworkCatalog
                                    .SystemUserId,
                                ActorOrganizationId:
                                    null,
                                AccessPath:
                                    "SystemProvisioning",
                                Designation:
                                    "CmmcOfficialSourceActivation",
                                AccessGrantId:
                                    null),
                            cancellationToken);

                await BuiltInCmmcFrameworkSynchronizationVerifier
                    .VerifyAsync(
                        db,
                        organizationId,
                        cancellationToken);

                var after =
                    await InspectTenantAsync(
                        db,
                        organizationId,
                        activation.Activated,
                        cancellationToken);

                if (
                    !string.Equals(
                        after.State,
                        "ActivatedOfficialSource",
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        after.CurrentControlTitle,
                        ReferenceControlExpectedTitle,
                        StringComparison.Ordinal) ||
                    !after.CurrentDiscussionPresent ||
                    !after.CurrentFurtherDiscussionPresent
                )
                {
                    throw new InvalidOperationException(
                        "Corrected CMMC activation completed without the required official Control title, Discussion, and Further Discussion.");
                }

                results.Add(
                    after);
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(
                    new InvalidOperationException(
                        $"Corrected CMMC activation failed for Organization {organizationId}. Root cause: {exception.Message}",
                        exception));
            }
        }

        ThrowIfFailures(
            "activation",
            results.Count,
            failures);

        return results;
    }

    private async Task<Guid[]>
        LoadProvisionedOrganizationIdsAsync(
            CancellationToken cancellationToken)
    {
        return await _controlPlaneDb
            .TenantDatabases
            .AsNoTracking()
            .Where(
                value =>
                    value.ProvisioningStatus ==
                    TenantProvisioningStatuses
                        .Provisioned)
            .Select(
                value =>
                    value.OrganizationId)
            .Distinct()
            .OrderBy(
                value =>
                    value)
            .ToArrayAsync(
                cancellationToken);
    }

    private static async Task<
        CmmcCorrectedFrameworkMaintenanceState>
        InspectTenantAsync(
            TenantDbContext db,
            Guid organizationId,
            bool activationPerformed,
            CancellationToken cancellationToken)
    {
        var framework =
            await db.Frameworks
                .AsNoTracking()
                .Include(
                    value =>
                        value.Versions)
                .SingleOrDefaultAsync(
                    value =>
                        value.Code ==
                        CmmcCorrectedFrameworkCandidateStager
                            .FrameworkCode,
                    cancellationToken);

        if (framework is null)
        {
            return new(
                organizationId,
                CurrentFrameworkVersionId:
                    null,
                CurrentVersionLabel:
                    null,
                CurrentVersionStatus:
                    null,
                CurrentControlTitle:
                    null,
                CurrentDiscussionPresent:
                    false,
                CurrentFurtherDiscussionPresent:
                    false,
                CandidateExists:
                    false,
                CandidateStatus:
                    null,
                CandidateIsCurrent:
                    false,
                CandidateControlTitle:
                    null,
                CandidateDiscussionPresent:
                    false,
                CandidateFurtherDiscussionPresent:
                    false,
                activationPerformed,
                State:
                    "FrameworkMissing");
        }

        var currentVersion =
            framework.CurrentPublishedVersionId
                .HasValue
                ? framework.Versions
                    .SingleOrDefault(
                        value =>
                            value.Id ==
                            framework
                                .CurrentPublishedVersionId
                                .Value)
                : null;

        var candidate =
            framework.Versions
                .SingleOrDefault(
                    value =>
                        value.Id ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId);

        FrameworkNode? currentControl =
            null;

        if (
            framework.CurrentPublishedVersionId
                .HasValue
        )
        {
            currentControl =
                await db.FrameworkNodes
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.FrameworkVersionId ==
                                framework
                                    .CurrentPublishedVersionId
                                    .Value &&
                            value.Code ==
                                ReferenceControlCode,
                        cancellationToken);
        }

        FrameworkNode? candidateControl =
            null;

        if (candidate is not null)
        {
            candidateControl =
                await db.FrameworkNodes
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.FrameworkVersionId ==
                                candidate.Id &&
                            value.Code ==
                                ReferenceControlCode,
                        cancellationToken);
        }

        var candidateIsCurrent =
            candidate is not null &&
            framework.CurrentPublishedVersionId ==
                candidate.Id;

        var currentDiscussionPresent =
            HasText(
                currentControl?.Discussion);

        var currentFurtherDiscussionPresent =
            HasText(
                currentControl?.FurtherDiscussion);

        var candidateDiscussionPresent =
            HasText(
                candidateControl?.Discussion);

        var candidateFurtherDiscussionPresent =
            HasText(
                candidateControl?.FurtherDiscussion);

        var candidateIdentityValid =
            string.Equals(
                candidateControl?.Title,
                ReferenceControlExpectedTitle,
                StringComparison.Ordinal);

        var state =
            candidateIsCurrent &&
            string.Equals(
                candidate?.Status,
                FrameworkVersionStatuses.Published,
                StringComparison.Ordinal) &&
            candidateIdentityValid &&
            candidateDiscussionPresent &&
            candidateFurtherDiscussionPresent
                ? "ActivatedOfficialSource"
                : candidate is null
                    ? "CandidateNotStaged"
                    : string.Equals(
                            candidate.Status,
                            FrameworkVersionStatuses.Draft,
                            StringComparison.Ordinal) &&
                        candidateIdentityValid &&
                        candidateDiscussionPresent &&
                        candidateFurtherDiscussionPresent
                        ? "ReadyToActivate"
                        : "RequiresReview";

        return new(
            organizationId,
            framework.CurrentPublishedVersionId,
            currentVersion?.VersionLabel,
            currentVersion?.Status,
            currentControl?.Title,
            currentDiscussionPresent,
            currentFurtherDiscussionPresent,
            CandidateExists:
                candidate is not null,
            candidate?.Status,
            candidateIsCurrent,
            candidateControl?.Title,
            candidateDiscussionPresent,
            candidateFurtherDiscussionPresent,
            activationPerformed,
            state);
    }

    private static bool HasText(
        string? value) =>
        !string.IsNullOrWhiteSpace(
            value);

    private static void ThrowIfFailures(
        string operation,
        int completedCount,
        IReadOnlyCollection<Exception> failures)
    {
        if (failures.Count == 0)
        {
            return;
        }

        if (failures.Count == 1)
        {
            throw failures.Single();
        }

        throw new AggregateException(
            $"Corrected CMMC {operation} completed for {completedCount} tenant(s) with {failures.Count} failure(s).",
            failures);
    }
}