using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Documents;

public sealed class
    AssessmentDocumentWorkspaceTenantServiceTests
{
    [Fact]
    public async Task Workspace_ReturnsOnlyDocumentsForSelectedAssessment()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var first =
            await CreateAssessmentAsync(
                db);

        var second =
            await CreateAssessmentAsync(
                db);

        await CreateContentDocumentAsync(
            db,
            organizationId,
            userId,
            first.Id,
            "First Policy");

        await CreateContentDocumentAsync(
            db,
            organizationId,
            userId,
            second.Id,
            "Second Policy");

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var workspace =
            await service.GetWorkspaceAsync(
                db,
                organizationId,
                first.Id);

        Assert.Single(
            workspace.Documents);

        Assert.Equal(
            "First Policy",
            workspace.Documents[0].Title);
    }

    [Fact]
    public async Task PreparationCapture_PinsExactContentRevision()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        var created =
            await CreateContentDocumentAsync(
                db,
                organizationId,
                userId,
                assessment.Id,
                "Access Policy");

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var capture =
            await service.CaptureAsync(
                db,
                organizationId,
                assessment.Id,
                new CreateAssessmentDocumentCaptureRequest(
                    assessment.ConcurrencyToken,
                    AssessmentDocumentCapturePurposes
                        .PreparationPackage));

        Assert.Equal(
            1,
            capture.CaptureNumber);

        Assert.Equal(
            1,
            capture.ItemCount);

        Assert.Equal(
            64,
            capture.SnapshotSha256Hash.Length);

        Assert.Equal(
            created.Revision.RevisionId,
            capture.Items[0]
                .ManagedDocumentContentRevisionId);

        Assert.Equal(
            created.Revision.ContentSha256Hash,
            capture.Items[0]
                .ContentSha256Hash);
    }

    [Fact]
    public async Task Capture_BlocksWhileDocumentHasActiveEditLease()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        var registry =
            await CreateBaseDocumentAsync(
                db,
                organizationId,
                userId,
                assessment.Id,
                "Policy");

        var editing =
            CreateEditingService(
                organizationId,
                userId);

        await editing.AcquireLeaseAsync(
            db,
            organizationId,
            registry.Document.DocumentId,
            new AcquireManagedDocumentEditLeaseRequest(
                registry.Document.ConcurrencyToken,
                Guid.NewGuid()));

        var currentAssessment =
            await db.Assessments
                .SingleAsync(
                    x =>
                        x.Id ==
                            assessment.Id);

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.CaptureAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        new CreateAssessmentDocumentCaptureRequest(
                            currentAssessment
                                .ConcurrencyToken,
                            AssessmentDocumentCapturePurposes
                                .PreparationPackage)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task Capture_RejectsQuarantinedCurrentBinaryVersion()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        var setup =
            await CreateBaseDocumentAsync(
                db,
                organizationId,
                userId,
                assessment.Id,
                "Binary Policy");

        var registry =
            CreateRegistryService(
                organizationId,
                userId);

        await registry.AddVersionAsync(
            db,
            organizationId,
            setup.Document.DocumentId,
            new CreateManagedDocumentVersionRequest(
                setup.Document.ConcurrencyToken,
                "policy.pdf",
                $"organizations/{organizationId:D}/documents/policy.pdf",
                "application/pdf",
                100,
                new string('a', 64)));

        var currentAssessment =
            await db.Assessments
                .SingleAsync(
                    x =>
                        x.Id ==
                            assessment.Id);

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.CaptureAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        new CreateAssessmentDocumentCaptureRequest(
                            currentAssessment
                                .ConcurrencyToken,
                            AssessmentDocumentCapturePurposes
                                .PreparationPackage)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task Capture_RejectsStaleAssessmentConcurrencyToken()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        await CreateContentDocumentAsync(
            db,
            organizationId,
            userId,
            assessment.Id,
            "Policy");

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.CaptureAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        new CreateAssessmentDocumentCaptureRequest(
                            Guid.NewGuid(),
                            AssessmentDocumentCapturePurposes
                                .PreparationPackage)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task LaterDocumentChange_DoesNotMutateEarlierCapture()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        var created =
            await CreateContentDocumentAsync(
                db,
                organizationId,
                userId,
                assessment.Id,
                "Policy");

        var workspace =
            CreateWorkspaceService(
                organizationId,
                userId);

        var firstCapture =
            await workspace.CaptureAsync(
                db,
                organizationId,
                assessment.Id,
                new CreateAssessmentDocumentCaptureRequest(
                    assessment.ConcurrencyToken,
                    AssessmentDocumentCapturePurposes
                        .PreparationPackage));

        var editing =
            CreateEditingService(
                organizationId,
                userId);

        var currentDocument =
            await db.ManagedDocuments
                .SingleAsync(
                    x =>
                        x.Id ==
                            created.DocumentId);

        var lease =
            await editing.AcquireLeaseAsync(
                db,
                organizationId,
                currentDocument.Id,
                new AcquireManagedDocumentEditLeaseRequest(
                    currentDocument.ConcurrencyToken,
                    Guid.NewGuid()));

        var secondRevision =
            await editing.AutosaveAsync(
                db,
                organizationId,
                currentDocument.Id,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    created.Revision.RevisionId,
                    Guid.NewGuid(),
                    """{"type":"doc","version":2}"""));

        await editing.ReleaseLeaseAsync(
            db,
            organizationId,
            currentDocument.Id,
            new ReleaseManagedDocumentEditLeaseRequest(
                lease.LeaseToken));

        var reloaded =
            await workspace.GetCaptureAsync(
                db,
                organizationId,
                assessment.Id,
                firstCapture.CaptureId);

        Assert.Equal(
            created.Revision.RevisionId,
            reloaded.Items[0]
                .ManagedDocumentContentRevisionId);

        Assert.NotEqual(
            secondRevision.RevisionId,
            reloaded.Items[0]
                .ManagedDocumentContentRevisionId);

        Assert.Equal(
            firstCapture.SnapshotSha256Hash,
            reloaded.SnapshotSha256Hash);
    }

    [Fact]
    public async Task CaptureNumbers_AreMonotonicPerPurpose()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        await CreateContentDocumentAsync(
            db,
            organizationId,
            userId,
            assessment.Id,
            "Policy");

        var service =
            CreateWorkspaceService(
                organizationId,
                userId);

        var first =
            await service.CaptureAsync(
                db,
                organizationId,
                assessment.Id,
                new CreateAssessmentDocumentCaptureRequest(
                    assessment.ConcurrencyToken,
                    AssessmentDocumentCapturePurposes
                        .PreparationPackage));

        var second =
            await service.CaptureAsync(
                db,
                organizationId,
                assessment.Id,
                new CreateAssessmentDocumentCaptureRequest(
                    first.ResultingAssessmentConcurrencyToken,
                    AssessmentDocumentCapturePurposes
                        .PreparationPackage));

        var closure =
            await service.CaptureAsync(
                db,
                organizationId,
                assessment.Id,
                new CreateAssessmentDocumentCaptureRequest(
                    second.ResultingAssessmentConcurrencyToken,
                    AssessmentDocumentCapturePurposes
                        .ClosureSnapshot));

        Assert.Equal(
            1,
            first.CaptureNumber);

        Assert.Equal(
            2,
            second.CaptureNumber);

        Assert.Equal(
            1,
            closure.CaptureNumber);
    }

    [Fact]
    public async Task WrongTargetOrganization_IsForbidden()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var assessment =
            await CreateAssessmentAsync(
                db);

        var service =
            CreateWorkspaceService(
                Guid.NewGuid(),
                userId);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.GetWorkspaceAsync(
                        db,
                        organizationId,
                        assessment.Id));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    private static async Task<Assessment>
        CreateAssessmentAsync(
            TenantDbContext db)
    {
        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),
                Name =
                    "Document Capture Assessment",
                Framework =
                    "CMMC",
                Level =
                    "2",
                Revision =
                    "2.0",
                AssessmentType =
                    "Assessment",
                Status =
                    "Draft",
                CreationMode =
                    "Manual",
                VersionNumber =
                    1,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        return assessment;
    }

    private static async Task<ContentDocumentResult>
        CreateContentDocumentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid userId,
            Guid assessmentId,
            string title)
    {
        var setup =
            await CreateBaseDocumentAsync(
                db,
                organizationId,
                userId,
                assessmentId,
                title);

        var editing =
            CreateEditingService(
                organizationId,
                userId);

        var lease =
            await editing.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var revision =
            await editing.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    Guid.NewGuid(),
                    """{"type":"doc","content":[]}"""));

        await editing.ReleaseLeaseAsync(
            db,
            organizationId,
            setup.Document.DocumentId,
            new ReleaseManagedDocumentEditLeaseRequest(
                lease.LeaseToken));

        return new ContentDocumentResult(
            setup.Document.DocumentId,
            revision);
    }

    private static async Task<BaseDocumentResult>
        CreateBaseDocumentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid userId,
            Guid assessmentId,
            string title)
    {
        var registry =
            CreateRegistryService(
                organizationId,
                userId);

        var key =
            "document-" +
            Guid.NewGuid()
                .ToString("N");

        var created =
            await registry.CreateDefinitionAsync(
                db,
                organizationId,
                new CreateManagedDocumentDefinitionRequest(
                    key,
                    ManagedDocumentScopes.Organization,
                    title,
                    ManagedDocumentTypes.Policy,
                    "governance",
                    null,
                    null));

        var published =
            await registry
                .PublishDefinitionVersionAsync(
                    db,
                    organizationId,
                    created.DefinitionId,
                    created.VersionId,
                    new PublishManagedDocumentDefinitionVersionRequest(
                        created.ConcurrencyToken));

        var document =
            await registry.CreateDocumentAsync(
                db,
                organizationId,
                new CreateManagedDocumentRequest(
                    published.VersionId,
                    title,
                    AssessmentId:
                        assessmentId));

        return new BaseDocumentResult(
            published,
            document);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "assessment-documents-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

    private static
        AssessmentDocumentWorkspaceTenantService
        CreateWorkspaceService(
            Guid organizationId,
            Guid userId) =>
        new(
            new StaticSecurityContext(
                Context(
                    organizationId,
                    userId)));

    private static
        ManagedDocumentEditingTenantService
        CreateEditingService(
            Guid organizationId,
            Guid userId) =>
        new(
            new StaticSecurityContext(
                Context(
                    organizationId,
                    userId)));

    private static
        ManagedDocumentRegistryTenantService
        CreateRegistryService(
            Guid organizationId,
            Guid userId) =>
        new(
            new StaticSecurityContext(
                Context(
                    organizationId,
                    userId)));

    private static ActiveSecurityContext Context(
        Guid organizationId,
        Guid userId) =>
        new(
            UserId:
                userId,
            TargetOrganizationId:
                organizationId,
            ActorOrganizationId:
                organizationId,
            AssessmentId:
                null,
            AccessPath:
                AccessPath.DirectMember,
            Designation:
                null,
            AccessGrantId:
                null,
            Permissions:
                new HashSet<string>(
                    StringComparer.Ordinal));

    private sealed record BaseDocumentResult(
        ManagedDocumentDefinitionResult Definition,
        ManagedDocumentResult Document);

    private sealed record ContentDocumentResult(
        Guid DocumentId,
        ManagedDocumentContentRevisionResult Revision);

    private sealed class StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _context;

        public StaticSecurityContext(
            ActiveSecurityContext context)
        {
            _context =
                context;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult<
                ActiveSecurityContext?>(
                    _context);
    }
}