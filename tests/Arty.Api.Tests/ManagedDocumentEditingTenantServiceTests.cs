using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Documents;

public sealed class
    ManagedDocumentEditingTenantServiceTests
{
    [Fact]
    public async Task EditLease_IsExclusive_AndRetainsSecurityContext()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var lease =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var persisted =
            await db.ManagedDocumentEditLeases
                .SingleAsync();

        Assert.Equal(
            userId,
            persisted.HolderUserId);

        Assert.Equal(
            organizationId,
            persisted.TargetOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            persisted.AccessPath);

        Assert.Equal(
            lease.LeaseToken,
            persisted.LeaseToken);

        var competing =
            CreateEditingService(
                organizationId,
                Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    competing.AcquireLeaseAsync(
                        db,
                        organizationId,
                        setup.Document.DocumentId,
                        new AcquireManagedDocumentEditLeaseRequest(
                            lease.DocumentConcurrencyToken,
                            Guid.NewGuid())));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task SameClient_ReacquiresExistingLease_Idempotently()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var clientId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var first =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    clientId));

        var second =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    Guid.NewGuid(),
                    clientId));

        Assert.Equal(
            first.LeaseId,
            second.LeaseId);

        Assert.Equal(
            first.LeaseToken,
            second.LeaseToken);

        Assert.True(
            second.Resumed);

        Assert.Equal(
            1,
            await db.ManagedDocumentEditLeases
                .CountAsync());
    }

    [Fact]
    public async Task ExpiredLease_IsReleased_AndReclaimed()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var first =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var expired =
            await db.ManagedDocumentEditLeases
                .SingleAsync(
                    x =>
                        x.Id ==
                            first.LeaseId);

        expired.ExpiresAtUtc =
            DateTime.UtcNow.AddSeconds(-5);

        await db.SaveChangesAsync();

        var currentDocument =
            await db.ManagedDocuments
                .SingleAsync();

        var second =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    currentDocument.ConcurrencyToken,
                    Guid.NewGuid()));

        Assert.NotEqual(
            first.LeaseId,
            second.LeaseId);

        Assert.NotNull(
            expired.ReleasedAtUtc);

        Assert.Equal(
            ManagedDocumentEditLeaseReleaseReasons
                .Expired,
            expired.ReleaseReason);
    }

    [Fact]
    public async Task Autosave_CreatesImmutableCanonicalRevision()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var lease =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var saved =
            await service.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    Guid.NewGuid(),
                    """{"z":2,"a":{"y":2,"x":1}}"""));

        Assert.Equal(
            1,
            saved.RevisionNumber);

        Assert.Equal(
            """{"a":{"x":1,"y":2},"z":2}""",
            saved.ContentJson);

        Assert.Equal(
            64,
            saved.ContentSha256Hash.Length);

        var document =
            await db.ManagedDocuments
                .SingleAsync();

        Assert.Equal(
            saved.RevisionId,
            document.CurrentContentRevisionId);

        Assert.Equal(
            2,
            document.NextContentRevisionNumber);
    }

    [Fact]
    public async Task Autosave_ClientSaveId_IsIdempotent()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var clientSaveId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var lease =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var first =
            await service.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    clientSaveId,
                    """{"type":"doc","content":[]}"""));

        var replay =
            await service.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    clientSaveId,
                    """{"content":[],"type":"doc"}"""));

        Assert.Equal(
            first.RevisionId,
            replay.RevisionId);

        Assert.Equal(
            1,
            await db.ManagedDocumentContentRevisions
                .CountAsync());
    }

    [Fact]
    public async Task Autosave_RejectsStaleCurrentRevision()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var service =
            CreateEditingService(
                organizationId,
                userId);

        var lease =
            await service.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var first =
            await service.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    Guid.NewGuid(),
                    """{"value":1}"""));

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.AutosaveAsync(
                        db,
                        organizationId,
                        setup.Document.DocumentId,
                        new ManagedDocumentAutosaveRequest(
                            lease.LeaseToken,
                            first.ResultingDocumentConcurrencyToken,
                            null,
                            Guid.NewGuid(),
                            """{"value":2}""")));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task WrongUser_CannotHeartbeatAnotherUsersLease()
    {
        var organizationId =
            Guid.NewGuid();

        var ownerUserId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                ownerUserId);

        var owner =
            CreateEditingService(
                organizationId,
                ownerUserId);

        var lease =
            await owner.AcquireLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new AcquireManagedDocumentEditLeaseRequest(
                    setup.Document.ConcurrencyToken,
                    Guid.NewGuid()));

        var attacker =
            CreateEditingService(
                organizationId,
                Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    attacker.HeartbeatAsync(
                        db,
                        organizationId,
                        setup.Document.DocumentId,
                        new ManagedDocumentEditHeartbeatRequest(
                            lease.LeaseToken)));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task ActiveLease_BlocksSubmissionForReview()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var editing =
            CreateEditingService(
                organizationId,
                userId);

        var registry =
            CreateRegistryService(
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

        var saved =
            await editing.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    Guid.NewGuid(),
                    """{"type":"doc"}"""));

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    registry.SubmitAsync(
                        db,
                        organizationId,
                        setup.Document.DocumentId,
                        new ManagedDocumentWorkflowRequest(
                            saved.ResultingDocumentConcurrencyToken)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task ContentOnlyDocument_CanBeReviewedAndFinalized_WithPinnedRevision()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var setup =
            await CreateDocumentAsync(
                db,
                organizationId,
                userId);

        var editing =
            CreateEditingService(
                organizationId,
                userId);

        var registry =
            CreateRegistryService(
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

        var saved =
            await editing.AutosaveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentAutosaveRequest(
                    lease.LeaseToken,
                    lease.DocumentConcurrencyToken,
                    null,
                    Guid.NewGuid(),
                    """{"type":"doc","content":[{"type":"paragraph"}]}"""));

        var released =
            await editing.ReleaseLeaseAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ReleaseManagedDocumentEditLeaseRequest(
                    lease.LeaseToken));

        var submitted =
            await registry.SubmitAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    released.DocumentConcurrencyToken));

        var approved =
            await registry.ApproveAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    submitted.ConcurrencyToken));

        var finalized =
            await registry.FinalizeAsync(
                db,
                organizationId,
                setup.Document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    approved.ConcurrencyToken));

        Assert.True(
            finalized.IsFinalized);

        var document =
            await db.ManagedDocuments
                .SingleAsync();

        Assert.Equal(
            saved.RevisionId,
            document.ReviewContentRevisionId);

        Assert.Equal(
            saved.RevisionId,
            document.FinalizedContentRevisionId);

        var editException =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    editing.AcquireLeaseAsync(
                        db,
                        organizationId,
                        document.Id,
                        new AcquireManagedDocumentEditLeaseRequest(
                            document.ConcurrencyToken,
                            Guid.NewGuid())));

        Assert.Equal(
            409,
            editException.StatusCode);
    }

    private static async Task<SetupResult>
        CreateDocumentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid userId)
    {
        var registry =
            CreateRegistryService(
                organizationId,
                userId);

        var created =
            await registry.CreateDefinitionAsync(
                db,
                organizationId,
                new CreateManagedDocumentDefinitionRequest(
                    "editable-policy",
                    ManagedDocumentScopes.Organization,
                    "Editable Policy",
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
                    "Editable Policy"));

        return new SetupResult(
            published,
            document);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "managed-editing-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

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

    private sealed record SetupResult(
        ManagedDocumentDefinitionResult Definition,
        ManagedDocumentResult Document);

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