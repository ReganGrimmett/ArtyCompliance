using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationWorkflowExecutionTenantService
{
    private static async Task<ArtimationNativeActionRequest> BindCollectionSessionAsync(
        TenantDbContext db, RuntimeAuthority runtime, ArtimationNativeActionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.MicrosoftAuthentication is null || !runtime.Job.AssessmentId.HasValue)
            return request;

        var session = await db.ArtimationAssessmentCollectionSessions.AsNoTracking()
            .Include(value => value.Items)
            .SingleOrDefaultAsync(value => value.Id == runtime.Job.CorrelationId &&
                value.TargetOrganizationId == runtime.Job.TargetOrganizationId &&
                value.AssessmentId == runtime.Job.AssessmentId &&
                value.State == ArtimationAssessmentCollectionSessionStates.Ready,
                cancellationToken);
        if (session is null || session.ReusePolicyFingerprint is null ||
            session.ExpiresAtUtc <= DateTime.UtcNow)
            return request;

        var item = session.Items.SingleOrDefault(value => value.JobId == runtime.Job.Id);
        if (item is null) return request;
        var admittedItems = session.Items.Where(value => value.JobId.HasValue)
            .OrderBy(value => value.Ordinal).ToArray();
        if (admittedItems.Length < 2) return request;

        var directory = ArtimationMicrosoftDirectoryMetadata.Read(runtime.ConnectionVersion.MetadataJson);
        if (directory is null) return request;
        var notAfter = request.NotAfterUtc <= session.ExpiresAtUtc ? request.NotAfterUtc : session.ExpiresAtUtc;
        var candidate = new WebBrowserCollectionSessionBinding(session.Id, runtime.Attempt.RunnerInstanceId,
            session.RequestedByUserId, session.ActorOrganizationId, session.TargetOrganizationId, session.AssessmentId,
            runtime.Binding.ConnectionId, runtime.Binding.ConnectionVersionId, runtime.Binding.ConnectionFingerprint,
            directory.IdentityProviderId, directory.DirectoryTenantId, directory.CloudEnvironment, item.Ordinal,
            item.Ordinal == admittedItems[^1].Ordinal, session.ExpiresAtUtc, session.ReusePolicyFingerprint,
            string.Empty, string.Empty);
        candidate = candidate with { AuthorityFingerprint = WebBrowserCollectionSessionRules.ComputeAuthorityFingerprint(candidate) };
        candidate = candidate with { BindingFingerprint = WebBrowserCollectionSessionRules.ComputeBindingFingerprint(candidate) };
        var bound = request with { NotAfterUtc = notAfter, CollectionSession = candidate };
        WebBrowserCollectionSessionRules.Require(candidate, bound);
        return bound;
    }
}