using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests;
public sealed class OrganizationArtifactAssessmentApplicabilityTests
{
    [Fact]
    public async Task Bridged_current_mapping_links_uncollected_artifact_to_exact_assessment_objectives_and_preserves_history()
    {
        await using var f = await Fixture.Create();
        var previous = new AssessmentArtifactAssociation { AssessmentId = Guid.NewGuid(), ArtifactId = f.Artifact.Id,
            ArtifactOwnerOrganizationId = f.Target, ArtifactVersionId = Guid.NewGuid(), IsActive = true };
        f.Db.Add(previous); await f.Db.SaveChangesAsync();
        var first = await f.Link(); var retry = await f.Link();
        Assert.Null(first.ArtifactVersionId); Assert.Equal(first.AssociationId, retry.AssociationId);
        Assert.Equal(new[] { f.Node.Id }, first.AssessmentFrameworkNodeIds);
        Assert.Equal(1, first.CreatedObjectiveLinks); Assert.Equal(0, retry.CreatedObjectiveLinks);
        Assert.Equal(2, await f.Db.AssessmentArtifactAssociations.CountAsync());
        Assert.Equal(previous.ArtifactVersionId, (await f.Db.AssessmentArtifactAssociations.SingleAsync(x => x.Id == previous.Id)).ArtifactVersionId);
        Assert.Null(f.Artifact.AssessmentId); Assert.Null(f.Artifact.CurrentVersionId); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
        Assert.Single(await f.Db.Set<ArtifactEvidenceGovernanceAuditEvent>().Where(x => x.EventType == "artifact.assessment.linked").ToArrayAsync());
        Assert.Equal(f.SourceVersion, (await f.Db.OrganizationArtifactObjectiveMappings.SingleAsync()).FrameworkVersionId);
        Assert.Equal(f.TargetVersion, f.Assessment.FrameworkVersionId);
    }
    [Theory]
    [InlineData("no-bridge")][InlineData("wrong-direction")][InlineData("foreign-framework")]
    [InlineData("foreign-owner")][InlineData("foreign-mapping")][InlineData("archived")][InlineData("deleted")]
    [InlineData("missing-rule")][InlineData("technology")][InlineData("agreement")][InlineData("ambiguous")]
    public async Task Incompatible_or_unauthorized_applicability_does_not_offer_or_link_artifact(string cause)
    {
        await using var f = await Fixture.Create();
        switch (cause)
        {
            case "no-bridge": f.Db.Remove(f.Bridge); break;
            case "wrong-direction": (f.Bridge.SourceFrameworkVersionId, f.Bridge.TargetFrameworkVersionId) = (f.TargetVersion, f.SourceVersion); break;
            case "foreign-framework": f.Mapping.FrameworkId = Guid.NewGuid(); break;
            case "foreign-owner": f.Artifact.OwnerOrganizationId = Guid.NewGuid(); break;
            case "foreign-mapping": f.Mapping.TargetOrganizationId = Guid.NewGuid(); break;
            case "archived": f.Artifact.IsArchived = true; break;
            case "deleted": f.Artifact.IsDeleted = true; break;
            case "missing-rule": f.Artifact.ArtifactDefinitionVersionId = Guid.NewGuid(); break;
            case "technology": case "agreement":
                var pin = Guid.NewGuid(); f.Artifact.ArtifactDefinitionVersionId = pin;
                f.Db.Add(new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = pin,
                    TechnologyMode = cause == "technology" ? "Restricted" : "Unrestricted",
                    ServiceAgreementMode = cause == "agreement" ? "Restricted" : "Unrestricted" }); break;
            case "ambiguous": f.Db.Add(new AssessmentFrameworkNode { AssessmentId = f.Assessment.Id, FrameworkVersionId = f.TargetVersion,
                LogicalNodeId = f.Node.LogicalNodeId, IsAssessable = true, CanonicalType = "Objective" }); break;
        }
        await f.Db.SaveChangesAsync();
        Assert.Empty((await f.List()).Items);
        await Assert.ThrowsAsync<OrganizationArtifactTenantException>(() => f.Link());
        Assert.Empty(await f.Db.AssessmentArtifactAssociations.ToArrayAsync());
    }
    [Fact]
    public async Task Explicit_unmapped_objective_is_rejected_and_subobjective_is_resolved()
    {
        await using var f = await Fixture.Create();
        await Assert.ThrowsAsync<OrganizationArtifactTenantException>(() => f.Link([Guid.NewGuid()]));
        f.Node.CanonicalType = "SubObjective"; await f.Db.SaveChangesAsync();
        Assert.Equal(f.Node.Id, Assert.Single((await f.Link()).AssessmentFrameworkNodeIds));
    }
    [Fact]
    public async Task Exact_version_mapping_does_not_require_a_bridge()
    {
        await using var f = await Fixture.Create(); f.Mapping.FrameworkVersionId = f.TargetVersion; f.Db.Remove(f.Bridge); await f.Db.SaveChangesAsync();
        Assert.Equal(f.Artifact.Id, Assert.Single((await f.List()).Items).ArtifactId); Assert.Single((await f.Link()).AssessmentFrameworkNodeIds);
    }
    [Fact]
    public async Task Restricted_technology_and_service_agreement_require_actual_matching_assessment_scope()
    {
        await using var f = await Fixture.Create(); var pin = Guid.NewGuid(); var technology = Guid.NewGuid(); var agreement = Guid.NewGuid();
        f.Artifact.ArtifactDefinitionVersionId = pin;
        f.Db.AddRange(new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = pin, TechnologyMode = "Restricted", ServiceAgreementMode = "Restricted" },
            new ArtifactDefinitionTechnologyApplicability { ArtifactDefinitionVersionId = pin, InScopeTechnologyDefinitionId = technology },
            new ArtifactDefinitionServiceAgreementApplicability { ArtifactDefinitionVersionId = pin, ServiceAgreementDefinitionId = agreement },
            new AssessmentInScopeTechnology { AssessmentId = f.Assessment.Id, InScopeTechnologyDefinitionId = technology, IsInScope = false },
            new AssessmentServiceAgreement { AssessmentId = f.Assessment.Id, ServiceAgreementDefinitionId = agreement });
        await f.Db.SaveChangesAsync(); Assert.Empty((await f.List()).Items);
        (await f.Db.Set<AssessmentInScopeTechnology>().SingleAsync()).IsInScope = true; await f.Db.SaveChangesAsync();
        Assert.Single((await f.List()).Items); Assert.Single((await f.Link()).AssessmentFrameworkNodeIds);
    }
    [Fact]
    public async Task Broken_bridge_and_missing_assessment_fail_closed()
    {
        await using var f = await Fixture.Create(); f.Bridge.MatchedLogicalNodeCount--; await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.List());
        await Assert.ThrowsAsync<OrganizationArtifactTenantException>(() => new OrganizationArtifactTenantService(f.Db)
            .ListAsync(new(f.Target, null, false, 1, 50, ApplicableAssessmentId: Guid.NewGuid())));
    }
    [Fact]
    public async Task User_configured_catalog_scope_requires_OR_within_AND_across_categories_and_audits_multiselect()
    {
        await using var f = await Fixture.Create();
        var device = new ArtifactApplicabilityDefinition { TargetOrganizationId=f.Target, Name="Device Types", StableKey="device-types", SelectionMode="Single" };
        var tech = new ArtifactApplicabilityDefinition { TargetOrganizationId=f.Target, Name="Technologies", StableKey="technologies", SelectionMode="Multiple" };
        var windows = new ArtifactApplicabilityValue { TargetOrganizationId=f.Target, ArtifactApplicabilityDefinitionId=device.Id, Name="Windows", StableKey="windows" };
        var azure = new ArtifactApplicabilityValue { TargetOrganizationId=f.Target, ArtifactApplicabilityDefinitionId=device.Id, Name="Azure VM", StableKey="azure-vm" };
        var entra = new ArtifactApplicabilityValue { TargetOrganizationId=f.Target, ArtifactApplicabilityDefinitionId=tech.Id, Name="Entra", StableKey="entra" };
        f.Db.AddRange(device,tech,windows,azure,entra,
            new OrganizationArtifactApplicabilitySelection { TargetOrganizationId=f.Target,ArtifactId=f.Artifact.Id,ArtifactApplicabilityDefinitionId=device.Id,ArtifactApplicabilityValueId=windows.Id },
            new OrganizationArtifactApplicabilitySelection { TargetOrganizationId=f.Target,ArtifactId=f.Artifact.Id,ArtifactApplicabilityDefinitionId=tech.Id,ArtifactApplicabilityValueId=entra.Id });
        await f.Db.SaveChangesAsync();
        Assert.Empty((await f.List()).Items); await Assert.ThrowsAsync<OrganizationArtifactTenantException>(()=>f.Link());
        var service=new ArtifactApplicabilityTenantService(f.Db); var actor=new DefinitionActorContext(Guid.NewGuid(),f.Target,"DirectMember",null,null);
        await service.ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,f.Assessment.ConcurrencyToken,[new(device.Id,[windows.Id,azure.Id])],actor));
        Assert.Empty((await f.List()).Items);
        await service.ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,f.Assessment.ConcurrencyToken,[new(device.Id,[windows.Id,azure.Id]),new(tech.Id,[entra.Id])],actor));
        Assert.Single((await f.List()).Items); Assert.Single((await f.Link()).AssessmentFrameworkNodeIds);
        var scope=await service.ReadArtifactScopeAsync(f.Target,f.Assessment.Id); Assert.Equal(3,scope.Selections.Count); Assert.All(scope.Selections,x=>Assert.True(x.Available));
        var revision=await f.Db.AssessmentRevisions.OrderByDescending(x=>x.VersionNumber).FirstAsync();
        Assert.Equal("ArtifactCatalogScopeReplaced",revision.EventType); Assert.Contains("Before",revision.SnapshotJson);Assert.Contains("After",revision.SnapshotJson);Assert.Equal(f.Target,revision.TargetOrganizationId);Assert.Equal(f.Target,revision.ActorOrganizationId);
        var token=f.Assessment.ConcurrencyToken;await service.ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,token,[new(device.Id,[azure.Id,windows.Id]),new(tech.Id,[entra.Id])],actor));Assert.Equal(token,f.Assessment.ConcurrencyToken);
        windows.IsArchived=true;await f.Db.SaveChangesAsync();Assert.Empty((await f.List()).Items);Assert.False((await service.ReadArtifactScopeAsync(f.Target,f.Assessment.Id)).Selections.Single(x=>x.ValueId==windows.Id).Available);
    }
    [Theory]
    [InlineData("foreign-category")][InlineData("foreign-value")][InlineData("wrong-category")][InlineData("archived-value")][InlineData("disabled-category")][InlineData("duplicate")][InlineData("finalized")][InlineData("stale")]
    public async Task Scope_mutation_rejects_inactive_cross_tenant_invalid_and_stale_input_without_mutation(string cause)
    {
        await using var f=await Fixture.Create();var definition=new ArtifactApplicabilityDefinition { TargetOrganizationId=f.Target,Name="Technology",StableKey="technology" };
        var value=new ArtifactApplicabilityValue { TargetOrganizationId=f.Target,ArtifactApplicabilityDefinitionId=definition.Id,Name="Entra",StableKey="entra" };
        switch(cause){case "foreign-category":definition.TargetOrganizationId=Guid.NewGuid();break;case "foreign-value":value.TargetOrganizationId=Guid.NewGuid();break;case "wrong-category":value.ArtifactApplicabilityDefinitionId=Guid.NewGuid();break;case "archived-value":value.IsArchived=true;break;case "disabled-category":definition.IsActive=false;break;case "finalized":break;}
        f.Db.AddRange(definition,value);await f.Db.SaveChangesAsync();if(cause=="finalized")f.Assessment.IsFinalized=true;var token=f.Assessment.ConcurrencyToken;
        var command=new ReplaceAssessmentArtifactScopeCommand(f.Target,f.Assessment.Id,cause=="stale"?Guid.NewGuid():token,[new(definition.Id,cause=="duplicate"?[value.Id,value.Id]:[value.Id])],new DefinitionActorContext(Guid.NewGuid(),f.Target,"DirectMember",null,null));
        var error=await Record.ExceptionAsync(()=>new ArtifactApplicabilityTenantService(f.Db).ReplaceArtifactScopeAsync(command));Assert.NotNull(error);
        Assert.Empty(await f.Db.Set<AssessmentArtifactScopeSelection>().ToArrayAsync());Assert.Empty(await f.Db.AssessmentRevisions.ToArrayAsync());Assert.Equal(token,f.Assessment.ConcurrencyToken);
    }
    [Fact]
    public async Task PostgreSql_scope_restart_resolves_bridged_applicability_and_idempotent_uncollected_association()
    {
        if(Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION")!="1") return;
        await using var database=await Artimation.ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var f=await Fixture.Create(database.Options);
        var definition=new ArtifactApplicabilityDefinition { TargetOrganizationId=f.Target,Name="Device Types",StableKey="device-types" };
        var value=new ArtifactApplicabilityValue { TargetOrganizationId=f.Target,ArtifactApplicabilityDefinitionId=definition.Id,Name="Windows",StableKey="windows" };
        f.Db.AddRange(definition,value,new OrganizationArtifactApplicabilitySelection { TargetOrganizationId=f.Target,ArtifactId=f.Artifact.Id,ArtifactApplicabilityDefinitionId=definition.Id,ArtifactApplicabilityValueId=value.Id });await f.Db.SaveChangesAsync();
        Assert.Empty((await f.List()).Items);
        await new ArtifactApplicabilityTenantService(f.Db).ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,f.Assessment.ConcurrencyToken,[new(definition.Id,[value.Id])],new DefinitionActorContext(Guid.NewGuid(),f.Target,"DirectMember",null,null)));
        await using var restart=new TenantDbContext(database.Options);
        var scope=await new ArtifactApplicabilityTenantService(restart).ReadArtifactScopeAsync(f.Target,f.Assessment.Id);Assert.Equal(value.Id,Assert.Single(scope.Selections).ValueId);
        var service=new OrganizationArtifactTenantService(restart);
        var applicable=await service.ListAsync(new(f.Target,null,false,1,25,ApplicableAssessmentId:f.Assessment.Id));Assert.Equal(f.Artifact.Id,Assert.Single(applicable.Items).ArtifactId);
        var command=new LinkOrganizationArtifactToAssessmentCommand(f.Target,f.Assessment.Id,f.Artifact.Id,null,[],"Scope acceptance",new DefinitionActorContext(Guid.NewGuid(),f.Target,"DirectMember",null,null));
        var receipt=await service.LinkToAssessmentAsync(command);var retry=await service.LinkToAssessmentAsync(command);Assert.Equal(receipt.AssociationId,retry.AssociationId);Assert.Null(receipt.ArtifactVersionId);Assert.Equal(f.Node.Id,Assert.Single(receipt.AssessmentFrameworkNodeIds));
        var migrations=(await restart.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.EndsWith("Step241KAssessmentArtifactCatalogScope",migrations[^1]);
        var rollback=await Assert.ThrowsAsync<PostgresException>(()=>restart.GetService<IMigrator>().MigrateAsync(migrations[^2]));
        Assert.Contains("Assessment scope selections exist",rollback.MessageText);
        Assert.Single((await new ArtifactApplicabilityTenantService(restart).ReadArtifactScopeAsync(f.Target,f.Assessment.Id)).Selections);
        await new ArtifactApplicabilityTenantService(restart).ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,scope.ConcurrencyToken,[],command.Actor));
        await restart.GetService<IMigrator>().MigrateAsync(migrations[^2]);await restart.GetService<IMigrator>().MigrateAsync(migrations[^1]);
        Assert.Empty(await restart.Set<AssessmentArtifactScopeSelection>().ToArrayAsync());Assert.Single(await restart.AssessmentArtifactAssociations.ToArrayAsync());
    }
    [Fact]
    public async Task Explicit_legacy_association_cannot_bypass_configured_artifact_scope_when_no_framework_mapping_exists()
    {
        await using var f=await Fixture.Create();f.Db.Remove(f.Mapping);
        var category=new ArtifactApplicabilityDefinition { TargetOrganizationId=f.Target,Name="Device Types",StableKey="device-types" };
        var value=new ArtifactApplicabilityValue { TargetOrganizationId=f.Target,ArtifactApplicabilityDefinitionId=category.Id,Name="Windows",StableKey="windows" };
        f.Db.AddRange(category,value,new OrganizationArtifactApplicabilitySelection { TargetOrganizationId=f.Target,ArtifactId=f.Artifact.Id,ArtifactApplicabilityDefinitionId=category.Id,ArtifactApplicabilityValueId=value.Id });await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<OrganizationArtifactTenantException>(()=>f.Link());Assert.Empty(await f.Db.AssessmentArtifactAssociations.ToArrayAsync());
        await new ArtifactApplicabilityTenantService(f.Db).ReplaceArtifactScopeAsync(new(f.Target,f.Assessment.Id,f.Assessment.ConcurrencyToken,[new(category.Id,[value.Id])],new DefinitionActorContext(Guid.NewGuid(),f.Target,"DirectMember",null,null)));
        Assert.Empty((await f.Link()).AssessmentFrameworkNodeIds);
    }
    private sealed class Fixture : IAsyncDisposable
    {
        public TenantDbContext Db { get; }
        private Fixture(DbContextOptions<TenantDbContext>? options = null) => Db = new(options ?? new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("association-" + Guid.NewGuid()).Options);
        public Guid Target { get; } = Guid.NewGuid(); public Guid SourceVersion { get; } = Guid.NewGuid(); public Guid TargetVersion { get; } = Guid.NewGuid();
        public Assessment Assessment { get; private set; } = null!; public Artifact Artifact { get; private set; } = null!;
        public AssessmentFrameworkNode Node { get; private set; } = null!; public FrameworkVersionSemanticBridge Bridge { get; private set; } = null!;
        public OrganizationArtifactObjectiveMapping Mapping { get; private set; } = null!;
        public static async Task<Fixture> Create(DbContextOptions<TenantDbContext>? options = null)
        {
            var f = new Fixture(options); var framework = Guid.NewGuid(); var logical = Guid.NewGuid();
            f.Assessment = new() { FrameworkId = framework, FrameworkVersionId = f.TargetVersion };
            f.Artifact = new() { OwnerOrganizationId = f.Target, CollectionMethod = "Automatic", Name = "Conditional Access MFA" };
            f.Node = new() { AssessmentId = f.Assessment.Id, FrameworkVersionId = f.TargetVersion, LogicalNodeId = logical, CanonicalType = "Objective", IsAssessable = true, Code = "AC.1[a]" };
            f.Mapping = new() { TargetOrganizationId = f.Target, ArtifactId = f.Artifact.Id, FrameworkId = framework, FrameworkVersionId = f.SourceVersion, LogicalNodeId = logical };
            f.Bridge = new() { FrameworkId = framework, SourceFrameworkVersionId = f.SourceVersion, TargetFrameworkVersionId = f.TargetVersion,
                RelationshipType = FrameworkVersionSemanticRelationshipTypes.SemanticEquivalent, SourceNodeCount = 2, TargetNodeCount = 2,
                MatchedLogicalNodeCount = 2, SemanticFingerprint = new string('a',64) };
            var sourceNode = new FrameworkNode { FrameworkVersionId=f.SourceVersion,LogicalNodeId=logical,CanonicalType="Objective",Key="objective",Code="AC.1[a]",IsAssessable=true };
            var targetNode = new FrameworkNode { FrameworkVersionId=f.TargetVersion,LogicalNodeId=logical,CanonicalType="Objective",Key="objective",Code="AC.1[a]",IsAssessable=true };
            f.Node.FrameworkNodeId=targetNode.Id; f.Mapping.FrameworkNodeId=sourceNode.Id;
            f.Db.AddRange(new FrameworkDefinition { Id=framework,Code="scope-test",Name="Scope acceptance",OriginOrganizationId=f.Target },sourceNode,targetNode);
            f.Db.AddRange(f.Assessment, f.Artifact, f.Node, f.Mapping, f.Bridge,
                new FrameworkVersion { Id = f.SourceVersion, FrameworkId = framework, VersionLabel="source" }, new FrameworkVersion { Id = f.TargetVersion, FrameworkId = framework, VersionLabel="target" });
            await f.Db.SaveChangesAsync(); return f;
        }
        public Task<OrganizationArtifactLibraryResult> List() => new OrganizationArtifactTenantService(Db).ListAsync(new(Target, null, false, 1, 50, ApplicableAssessmentId: Assessment.Id));
        public Task<OrganizationArtifactAssessmentLinkResult> Link(Guid[]? nodes = null) => new OrganizationArtifactTenantService(Db).LinkToAssessmentAsync(
            new(Target, Assessment.Id, Artifact.Id, null, nodes ?? [], "Governed applicability association", new DefinitionActorContext(Guid.NewGuid(), Target, "DirectMember", null, null)));
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}