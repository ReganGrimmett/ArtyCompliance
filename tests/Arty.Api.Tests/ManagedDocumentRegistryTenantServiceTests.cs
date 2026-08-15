using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Documents;

public sealed class ManagedDocumentRegistryTenantServiceTests
{
    [Fact]
    public async Task OrganizationDefinition_IsOwnedByTargetOrganization()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var result =
            await service.CreateDefinitionAsync(
                db,
                organizationId,
                DefinitionRequest(
                    "org-policy"));

        var definition =
            await db.ManagedDocumentDefinitions
                .SingleAsync(
                    x => x.Id == result.DefinitionId);

        Assert.Equal(
            ManagedDocumentScopes.Organization,
            definition.Scope);

        Assert.Equal(
            organizationId,
            definition.OwnerOrganizationId);
    }

    [Fact]
    public async Task ProviderDefinition_UsesActorOrganizationAsOwner()
    {
        var organizationId = Guid.NewGuid();
        var providerId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId,
                AccessPath.ProviderDelegated,
                providerId);

        var result =
            await service.CreateDefinitionAsync(
                db,
                organizationId,
                DefinitionRequest(
                    "provider-policy",
                    ManagedDocumentScopes.Provider));

        var definition =
            await db.ManagedDocumentDefinitions
                .SingleAsync(
                    x => x.Id == result.DefinitionId);

        Assert.Equal(
            providerId,
            definition.OwnerOrganizationId);
    }

    [Fact]
    public async Task TenantApi_CannotCreateArtyOwnedDefinition()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.CreateDefinitionAsync(
                        db,
                        organizationId,
                        DefinitionRequest(
                            "arty-baseline",
                            ManagedDocumentScopes.Arty)));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task PublishedDefinitionVersion_CanCreateManagedDocument()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var definition =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "policy");

        var document =
            await service.CreateDocumentAsync(
                db,
                organizationId,
                new CreateManagedDocumentRequest(
                    definition.VersionId,
                    "Access Control Policy"));

        Assert.Equal(
            ManagedDocumentWorkflowStates.Draft,
            document.WorkflowState);

        Assert.False(
            document.IsFinalized);
    }

    [Fact]
    public async Task UploadedVersion_IsQuarantined_AndStorageIsTenantBound()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var definition =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "policy");

        var document =
            await service.CreateDocumentAsync(
                db,
                organizationId,
                new CreateManagedDocumentRequest(
                    definition.VersionId,
                    "Policy"));

        var invalid =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.AddVersionAsync(
                        db,
                        organizationId,
                        document.DocumentId,
                        VersionRequest(
                            document.ConcurrencyToken,
                            "other/path/policy.pdf")));

        Assert.Equal(
            400,
            invalid.StatusCode);

        var version =
            await service.AddVersionAsync(
                db,
                organizationId,
                document.DocumentId,
                VersionRequest(
                    document.ConcurrencyToken,
                    $"organizations/{organizationId:D}/documents/policy.pdf"));

        Assert.Equal(
            ManagedDocumentSecurityStates.Quarantined,
            version.SecurityState);
    }

    [Fact]
    public async Task FinalizedDocument_RejectsAdditionalVersions()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var definition =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "policy");

        var document =
            await service.CreateDocumentAsync(
                db,
                organizationId,
                new CreateManagedDocumentRequest(
                    definition.VersionId,
                    "Policy"));

        var uploaded =
            await service.AddVersionAsync(
                db,
                organizationId,
                document.DocumentId,
                VersionRequest(
                    document.ConcurrencyToken,
                    $"organizations/{organizationId:D}/documents/policy.pdf"));

        var clean =
            await service.SetSecurityStateAsync(
                db,
                organizationId,
                document.DocumentId,
                uploaded.VersionId,
                new SetManagedDocumentSecurityStateRequest(
                    uploaded.ConcurrencyToken,
                    ManagedDocumentSecurityStates.Clean));

        var submitted =
            await service.SubmitAsync(
                db,
                organizationId,
                document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    clean.ConcurrencyToken));

        var approved =
            await service.ApproveAsync(
                db,
                organizationId,
                document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    submitted.ConcurrencyToken));

        var finalized =
            await service.FinalizeAsync(
                db,
                organizationId,
                document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    approved.ConcurrencyToken));

        Assert.True(
            finalized.IsFinalized);

        var exception =
            await Assert.ThrowsAsync<
                ManagedDocumentRegistryException>(
                () =>
                    service.AddVersionAsync(
                        db,
                        organizationId,
                        document.DocumentId,
                        VersionRequest(
                            finalized.ConcurrencyToken,
                            $"organizations/{organizationId:D}/documents/policy-v2.pdf")));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task FrameworkSourceLink_PinsExactFinalizedVersion()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var definition =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "assessment-guide",
                ManagedDocumentTypes.FrameworkSource);

        var document =
            await service.CreateDocumentAsync(
                db,
                organizationId,
                new CreateManagedDocumentRequest(
                    definition.VersionId,
                    "CMMC Assessment Guide"));

        var uploaded =
            await service.AddVersionAsync(
                db,
                organizationId,
                document.DocumentId,
                VersionRequest(
                    document.ConcurrencyToken,
                    $"organizations/{organizationId:D}/documents/cmmc-assessment-guide.pdf"));

        var clean =
            await service.SetSecurityStateAsync(
                db,
                organizationId,
                document.DocumentId,
                uploaded.VersionId,
                new SetManagedDocumentSecurityStateRequest(
                    uploaded.ConcurrencyToken,
                    ManagedDocumentSecurityStates.Clean));

        var submitted =
            await service.SubmitAsync(
                db,
                organizationId,
                document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    clean.ConcurrencyToken));

        var approved =
            await service.ApproveAsync(
                db,
                organizationId,
                document.DocumentId,
                new ManagedDocumentWorkflowRequest(
                    submitted.ConcurrencyToken));

        await service.FinalizeAsync(
            db,
            organizationId,
            document.DocumentId,
            new ManagedDocumentWorkflowRequest(
                approved.ConcurrencyToken));

        var frameworkVersionId =
            Guid.NewGuid();

        var linkId =
            await service.CreateFrameworkSourceLinkAsync(
                db,
                organizationId,
                new CreateFrameworkSourceDocumentLinkRequest(
                    frameworkVersionId,
                    uploaded.VersionId,
                    FrameworkSourceRoles.AssessmentGuide,
                    FrameworkNodeId:
                        Guid.NewGuid(),
                    PageStart:
                        10,
                    PageEnd:
                        12,
                    SectionAnchor:
                        "practice-section"));

        var link =
            await db.FrameworkSourceDocumentLinks
                .SingleAsync(
                    x => x.Id == linkId);

        Assert.Equal(
            uploaded.VersionId,
            link.ManagedDocumentVersionId);

        Assert.Equal(
            frameworkVersionId,
            link.FrameworkVersionId);
    }

    [Fact]
    public async Task DocumentationStack_PreservesExplicitOrdering()
    {
        var organizationId = Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var first =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "policy");

        var second =
            await CreatePublishedDefinitionAsync(
                service,
                db,
                organizationId,
                "procedure");

        var stack =
            await service.CreateStackTemplateAsync(
                db,
                organizationId,
                new CreateDocumentationStackTemplateRequest(
                    "default-stack",
                    ManagedDocumentScopes.Organization,
                    "Default Documentation Stack",
                    null,
                    new[]
                    {
                        new DocumentationStackItemRequest(
                            second.VersionId,
                            20),
                        new DocumentationStackItemRequest(
                            first.VersionId,
                            10)
                    }));

        var items =
            await db.DocumentationStackTemplateItems
                .Where(
                    x =>
                        x.DocumentationStackTemplateVersionId ==
                            stack.VersionId)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

        Assert.Equal(
            first.VersionId,
            items[0]
                .ManagedDocumentDefinitionVersionId);

        Assert.Equal(
            second.VersionId,
            items[1]
                .ManagedDocumentDefinitionVersionId);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }

    private static ManagedDocumentRegistryTenantService
        CreateService(
            Guid targetOrganizationId,
            AccessPath accessPath =
                AccessPath.DirectMember,
            Guid? actorOrganizationId = null)
    {
        actorOrganizationId ??=
            targetOrganizationId;

        var context =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),
                TargetOrganizationId:
                    targetOrganizationId,
                ActorOrganizationId:
                    actorOrganizationId,
                AssessmentId:
                    null,
                AccessPath:
                    accessPath,
                Designation:
                    null,
                AccessGrantId:
                    accessPath ==
                    AccessPath.DirectMember
                        ? null
                        : Guid.NewGuid(),
                Permissions:
                    new HashSet<string>(
                        StringComparer.Ordinal));

        return new ManagedDocumentRegistryTenantService(
            new StaticSecurityContext(context));
    }

    private static CreateManagedDocumentDefinitionRequest
        DefinitionRequest(
            string stableKey,
            string scope =
                ManagedDocumentScopes.Organization,
            string documentType =
                ManagedDocumentTypes.Policy) =>
        new(
            stableKey,
            scope,
            stableKey,
            documentType,
            "governance",
            null,
            null);

    private static CreateManagedDocumentVersionRequest
        VersionRequest(
            Guid concurrencyToken,
            string storageObjectKey) =>
        new(
            concurrencyToken,
            "document.pdf",
            storageObjectKey,
            "application/pdf",
            100,
            new string('a', 64));

    private static async Task<
        ManagedDocumentDefinitionResult>
        CreatePublishedDefinitionAsync(
            ManagedDocumentRegistryTenantService service,
            TenantDbContext db,
            Guid organizationId,
            string stableKey,
            string documentType =
                ManagedDocumentTypes.Policy)
    {
        var created =
            await service.CreateDefinitionAsync(
                db,
                organizationId,
                DefinitionRequest(
                    stableKey,
                    ManagedDocumentScopes.Organization,
                    documentType));

        return await service
            .PublishDefinitionVersionAsync(
                db,
                organizationId,
                created.DefinitionId,
                created.VersionId,
                new PublishManagedDocumentDefinitionVersionRequest(
                    created.ConcurrencyToken));
    }

    private sealed class StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _context;

        public StaticSecurityContext(
            ActiveSecurityContext context)
        {
            _context = context;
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