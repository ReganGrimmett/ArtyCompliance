using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationManualAdmissionFixture : IAsyncDisposable
{
    internal ArtimationApprovedSourceFixture Source { get; }
    internal PublishedArtimationRecipeDescriptor Recipe { get; private set; } = null!;
    internal ArtifactDefinitionPublicationResult Artifact { get; private set; } = null!;
    internal ArtimationConnectionVersionDescriptor Connection { get; private set; } = null!;
    internal ArtimationRecipeDraft RecipeDraft { get; } = new("Governed identity evidence", "Manual admission acceptance", 1,
        ArtimationRunnerTypes.Web, "microsoft.graph", """{"steps":[{"kind":"Screenshot","selector":"#evidence"}]}""",
        ["Commercial"], ["graph.microsoft.com"]);
    private readonly TenantDbContext? _ownerDb;
    private readonly DbContextOptions<TenantDbContext>? _ownerOptions;
    internal Guid Owner { get; }
    internal TenantDbContext Db => Source.Db;
    internal Guid Target => Source.Target;
    internal TenantDbContext RecipeDb => _ownerDb ?? Db;
    internal ActiveSecurityContext Current { get; }
    internal ArtimationActorContext RecipeActor => new(Current.UserId, Owner, Owner, "DirectMember", null, null);
    internal AdmitManualArtimationRunCommand Command => new(Artifact.ArtifactDefinitionId, Artifact.VersionId,
        Connection.ConnectionId, Connection.ConnectionVersionId, null, "manual-run-acceptance");
    internal ArtimationRunAdmissionService Service => new(Source.Authority,
        new ArtimationPublishedRecipeAdmissionResolver(Source.Control, new OwnerScopes(this)),
        new ArtimationJobTenantService(Source.Authority));
    internal List<Guid> RecipeScopeTargets { get; } = new();
    private ArtimationManualAdmissionFixture(ArtimationApprovedSourceFixture source, bool provider)
    {
        Source = source;
        Owner = provider ? Guid.NewGuid() : source.Target;
        if (provider)
        {
            _ownerOptions = new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;
            _ownerDb = new(_ownerOptions);
        }
        Current = new(source.Actor.UserId!.Value, source.Target, source.Target, null, AccessPath.DirectMember, null, null,
            new HashSet<string>([P.Collection.Collect, P.Automation.View, P.Connection.View,
                ArtyPermissions.Artifact.View, ArtyPermissions.Assessment.View], StringComparer.Ordinal));
    }
    internal static async Task<ArtimationManualAdmissionFixture> CreateAsync(bool provider = false)
    {
        var fixture = new ArtimationManualAdmissionFixture(await ArtimationApprovedSourceFixture.CreateAsync(), provider);
        try
        {
            if (provider)
            {
                await using var central = fixture.Source.OpenControl();
                central.Organizations.Add(new Organization { Id = fixture.Owner, Name = "Recipe owner", Slug = "recipe-owner", CreatedAtUtc = DateTime.UtcNow });
                await central.SaveChangesAsync();
            }
            fixture.Connection = await fixture.Source.PublishAsync();
            var recipes = new ArtimationRecipeTenantService(fixture.RecipeDb);
            var created = await recipes.CreateAsync(new("manual.identity",
                provider ? ArtimationRecipeSourceTypes.Provider : ArtimationRecipeSourceTypes.Organization, fixture.Owner, fixture.Owner, fixture.RecipeActor));
            var draft = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, fixture.RecipeDraft, fixture.RecipeActor));
            fixture.Recipe = await recipes.PublishAsync(new(created.Id, draft.ConcurrencyToken, fixture.RecipeActor));
            var artifacts = new ArtifactDefinitionTenantService(fixture.Db);
            var artifactActor = new DefinitionActorContext(fixture.Current.UserId, fixture.Owner,
                provider ? "ProviderDelegated" : "DirectMember", provider ? "Operator" : null, provider ? Guid.NewGuid() : null);
            var definition = await artifacts.CreateAsync(new(fixture.Target, "manual.identity",
                provider ? ArtifactDefinitionSourceTypes.Provider : ArtifactDefinitionSourceTypes.Customer, fixture.Owner, artifactActor));
            var frameworkId = Guid.NewGuid(); var frameworkVersionId = Guid.NewGuid(); var logicalNodeId = Guid.NewGuid();
            var framework = new FrameworkDefinition
            {
                Id = frameworkId, Code = "MANUAL-ACCEPTANCE", Name = "Manual acceptance framework",
                Layer = Arty.Application.Frameworks.FrameworkLayers.OrganizationConfiguration,
                OriginOrganizationId = fixture.Target, CurrentPublishedVersionId = frameworkVersionId,
                CreatedByUserId = fixture.Current.UserId, CreatedAtUtc = DateTime.UtcNow
            };
            var frameworkVersion = new FrameworkVersion
            {
                Id = frameworkVersionId, FrameworkId = frameworkId, VersionLabel = "1.0", Revision = "1",
                Status = Arty.Application.Frameworks.FrameworkVersionStatuses.Published,
                CreatedByUserId = fixture.Current.UserId, PublishedByUserId = fixture.Current.UserId,
                CreatedAtUtc = DateTime.UtcNow, PublishedAtUtc = DateTime.UtcNow
            };
            frameworkVersion.Nodes.Add(new FrameworkNode
            {
                LogicalNodeId = logicalNodeId, FrameworkVersionId = frameworkVersionId, Key = "manual-objective",
                CanonicalType = Arty.Application.Frameworks.FrameworkNodeTypes.Objective, DisplayType = "Objective",
                Code = "MANUAL.1", Title = "Manual evidence objective", IsAssessable = true, AllowNotApplicable = true
            });
            framework.Versions.Add(frameworkVersion); fixture.Db.Frameworks.Add(framework); await fixture.Db.SaveChangesAsync();
            var artifactDraft = new ArtifactDefinitionDraft("Identity evidence", "Governed identity collection", "identity.conditional_access",
                ArtifactRequirementLevels.Required, ArtifactCollectionMethods.Automatic, "Collect governed evidence", "{}", null, null,
                fixture.Recipe.ArtimationDefinitionId, fixture.Recipe.ArtimationVersionId, null, null,
                [new(frameworkId, frameworkVersionId, logicalNodeId, ArtifactDefinitionMappingScopes.Node)], []);
            var saved = await artifacts.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, artifactDraft, artifactActor));
            fixture.Artifact = await artifacts.PublishAsync(new(definition.Id, saved.ConcurrencyToken, artifactActor, fixture.Target));
            fixture.Db.ChangeTracker.Clear(); fixture.RecipeDb.ChangeTracker.Clear();
            return fixture;
        }
        catch { await fixture.DisposeAsync(); throw; }
    }
    internal async Task<Guid> AddAssessmentAsync(string? invalid = null)
    {
        var assessment = new Assessment { Name = "Manual evidence assessment", IsFinalized = invalid == "finalized" };
        Db.Assessments.Add(assessment);
        Db.Set<AssessmentArtifactRequirement>().Add(new()
        {
            AssessmentId = assessment.Id, ArtifactDefinitionId = Artifact.ArtifactDefinitionId,
            ArtifactDefinitionVersionId = invalid == "artifact-version" ? Guid.NewGuid() : Artifact.VersionId, ArtimationDefinitionId = Recipe.ArtimationDefinitionId,
            ArtimationVersionId = invalid == "recipe-version" ? Guid.NewGuid() : Recipe.ArtimationVersionId, DefinitionKey = "manual.identity", Name = "Identity evidence",
            ArtifactType = "identity.conditional_access", RequirementLevel = ArtifactRequirementLevels.Required,
            CollectionMethod = ArtifactCollectionMethods.Automatic
        });
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear(); return assessment.Id;
    }
    public async ValueTask DisposeAsync()
    {
        if (_ownerDb is not null) await _ownerDb.DisposeAsync();
        await Source.DisposeAsync();
    }
    private sealed class OwnerScopes(ArtimationManualAdmissionFixture fixture) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            fixture.RecipeScopeTargets.Add(targetOrganizationId);
            if (targetOrganizationId != fixture.Owner || fixture._ownerOptions is null)
                return fixture.Source.Tenants.OpenAsync(targetOrganizationId, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var db = new TenantDbContext(fixture._ownerOptions);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
}