using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class AssessmentExecutionOpenWorkItemProjectionTests
{
    private sealed record Fixture(
        Guid OrganizationId, Guid UserId, Guid AssessmentId,
        Guid FamilyId, Guid ControlId, Guid ObjectiveId, Guid OtherObjectiveId);

    private sealed class Security(ActiveSecurityContext? value) : ICurrentSecurityContext
    {
        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default) => Task.FromResult(value);
    }

    private static TenantDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TenantDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<Fixture> SeedAsync(TenantDbContext db)
    {
        var assessment = new Assessment
        {
            Id = Guid.NewGuid(), Name = "Open task projection fixture",
            FrameworkId = Guid.NewGuid(), FrameworkVersionId = Guid.NewGuid(),
            Framework = "Fixture Framework", Level = "Fixture", Revision = "Pinned",
            AssessmentType = "Internal", Status = "In Progress", WorkflowState = "InProgress",
            VersionNumber = 1, ConcurrencyToken = Guid.NewGuid()
        };
        AssessmentFrameworkNode Node(string type, string code, Guid? parent, bool assessable)
        {
            var node = new AssessmentFrameworkNode
            {
                Id = Guid.NewGuid(), AssessmentId = assessment.Id,
                FrameworkVersionId = assessment.FrameworkVersionId!.Value,
                FrameworkNodeId = Guid.NewGuid(), LogicalNodeId = Guid.NewGuid(),
                ParentAssessmentNodeId = parent, NodeKey = code, Code = code, Title = code,
                CanonicalType = type, DisplayType = type, IsAssessable = assessable,
                IsScoreBearing = false, AllowNotApplicable = true,
                WorkflowState = "NotStarted", ResponsibilityType = "Customer",
                Assessment = assessment
            };
            assessment.FrameworkNodes.Add(node);
            return node;
        }
        var family = Node("Domain", "F1", null, false);
        var control = Node("Requirement", "F1.1", family.Id, false);
        control.DisplayType = "Control";
        var objective = Node("Objective", "F1.1[a]", control.Id, true);
        var other = Node("Objective", "F1.1[b]", control.Id, true);
        db.Assessments.Add(assessment);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new(Guid.NewGuid(), Guid.NewGuid(), assessment.Id,
            family.Id, control.Id, objective.Id, other.Id);
    }

    private static ActiveSecurityContext Context(
        Fixture f, bool taskView = true, Guid? assessmentScope = null,
        AccessPath accessPath = AccessPath.DirectMember)
    {
        var permissions = new HashSet<string>(StringComparer.Ordinal)
        {
            ArtyPermissions.AssessmentExecution.View
        };
        if (taskView) permissions.Add(ArtyPermissions.Work.View);
        return new ActiveSecurityContext(
            f.UserId, f.OrganizationId,
            accessPath == AccessPath.ExternalGrant ? null
                : accessPath == AccessPath.ProviderDelegated ? Guid.NewGuid() : f.OrganizationId,
            assessmentScope ?? f.AssessmentId, accessPath,
            accessPath == AccessPath.DirectMember ? null : AccessDesignation.Assessor,
            accessPath == AccessPath.DirectMember ? null : Guid.NewGuid(),
            permissions);
    }

    private static AssessmentExecutionTenantService Service(ActiveSecurityContext? context) =>
        new(new Security(context));

    private static AssessmentWorkItem TaskItem(Fixture f, DateTime? completed = null, bool archived = false) =>
        new()
        {
            Id = Guid.NewGuid(), AssessmentId = f.AssessmentId,
            WorkItemKey = "FIXTURE", Title = "Task fixture", Status = WorkItemStatuses.Backlog,
            CompletedAtUtc = completed, IsArchived = archived, CreatedByUserId = f.UserId
        };

    private static AssessmentWorkItemLink Link(AssessmentWorkItem item, Guid target, bool revoked = false) =>
        new()
        {
            Id = Guid.NewGuid(), WorkItemId = item.Id, TargetId = target,
            LinkType = WorkItemLinkTypes.AssessmentNode, IsRevoked = revoked
        };

    private static async Task StoreAsync(TenantDbContext db, AssessmentWorkItem item,
        params AssessmentWorkItemLink[] links)
    {
        db.Add(item);
        db.AddRange(links);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private static AssessmentExecutionNodeResult Node(AssessmentExecutionWorkspaceResult result, Guid id) =>
        Assert.Single(result.Nodes.Where(node => node.AssessmentFrameworkNodeId == id));

    private static async Task<AssessmentExecutionWorkspaceResult> ReadAsync(
        TenantDbContext db, Fixture f, ActiveSecurityContext? context = null) =>
        await Service(context ?? Context(f)).GetWorkspaceAsync(db, f.OrganizationId, f.AssessmentId);

    private static async Task<Guid> StoreCanonicalEvidenceAsync(
        TenantDbContext db,
        Fixture fixture,
        string storageState,
        Guid? objectiveAssociationNodeId = null,
        Guid? artifactOwnerOrganizationId = null)
    {
        var artifact = new Artifact
        {
            Id = Guid.NewGuid(),
            Name = "Conditional Access Policy",
            ArtifactType = "identity.conditional_access",
            CollectionMethod = "Automatic",
            Status = "Pending",
            OwnershipKind = "Organization",
            OwnerOrganizationId = artifactOwnerOrganizationId ?? fixture.OrganizationId
        };
        var version = new ArtifactVersion
        {
            Id = Guid.NewGuid(),
            ArtifactId = artifact.Id,
            VersionNumber = 1,
            FileName = "conditional-access.png",
            ContentType = "image/png",
            StorageObjectKey = "assessment/conditional-access.png",
            StorageState = storageState,
            LifecycleState = ArtifactVersionLifecycleStates.Draft,
            CreatedAtUtc = DateTime.UtcNow
        };
        artifact.CurrentVersionId = version.Id;
        var requirement = new AssessmentArtifactRequirement
        {
            AssessmentId = fixture.AssessmentId,
            ArtifactDefinitionId = Guid.NewGuid(),
            ArtifactDefinitionVersionId = Guid.NewGuid(),
            ArtifactId = artifact.Id,
            DefinitionKey = "conditional-access",
            Name = artifact.Name,
            ArtifactType = artifact.ArtifactType,
            RequirementLevel = "Required",
            CollectionMethod = artifact.CollectionMethod,
            Status = AssessmentArtifactRequirementStatuses.Pending
        };
        var binding = new AssessmentArtifactRequirementControlBinding
        {
            AssessmentId = fixture.AssessmentId,
            AssessmentArtifactRequirementId = requirement.Id,
            AssessmentFrameworkNodeId = fixture.ObjectiveId,
            ArtifactDefinitionVersionId = requirement.ArtifactDefinitionVersionId,
            FrameworkVersionIdSnapshot = Guid.NewGuid(),
            LogicalNodeIdSnapshot = Guid.NewGuid(),
            NodeKeySnapshot = "F1.1[a]",
            CodeSnapshot = "F1.1[a]",
            TitleSnapshot = "Objective"
        };
        var association = new AssessmentArtifactAssociation
        {
            AssessmentId = fixture.AssessmentId,
            ArtifactId = artifact.Id,
            ArtifactOwnerOrganizationId = artifactOwnerOrganizationId ?? fixture.OrganizationId,
            ArtifactNameSnapshot = artifact.Name,
            LinkedByUserId = fixture.UserId,
            IsActive = true,
            LinkedAtUtc = DateTime.UtcNow
        };
        var objectiveAssociation = new AssessmentObjectiveArtifactAssociation
        {
            AssessmentArtifactAssociationId = association.Id,
            AssessmentId = fixture.AssessmentId,
            AssessmentFrameworkNodeId = objectiveAssociationNodeId ?? fixture.ObjectiveId,
            ObjectiveCodeSnapshot = "F1.1[a]",
            CreatedByUserId = fixture.UserId
        };
        db.AddRange(artifact, version, requirement, binding, association, objectiveAssociation);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return artifact.Id;
    }

    [Fact]
    public async Task CanonicalObjectiveBinding_ReportsReleasedAssessmentArtifactAsCollected()
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db);
        await StoreCanonicalEvidenceAsync(db, fixture, ArtifactStorageStates.Released);

        var result = await ReadAsync(db, fixture);

        Assert.Equal(1, Node(result, fixture.ObjectiveId).EvidenceRequirementCount);
        Assert.Equal(1, Node(result, fixture.ObjectiveId).CollectedEvidenceCount);
        Assert.Equal(0, Node(result, fixture.OtherObjectiveId).EvidenceRequirementCount);
        Assert.Equal(0, Node(result, fixture.OtherObjectiveId).CollectedEvidenceCount);
    }

    [Theory]
    [InlineData(ArtifactStorageStates.Quarantined, true)]
    [InlineData(ArtifactStorageStates.Released, false)]
    public async Task CanonicalObjectiveBinding_DoesNotCountUnavailableOrWrongObjectiveEvidence(
        string storageState,
        bool linkExactObjective)
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db);
        await StoreCanonicalEvidenceAsync(
            db,
            fixture,
            storageState,
            linkExactObjective ? fixture.ObjectiveId : fixture.OtherObjectiveId);

        var result = await ReadAsync(db, fixture);

        Assert.Equal(1, Node(result, fixture.ObjectiveId).EvidenceRequirementCount);
        Assert.Equal(0, Node(result, fixture.ObjectiveId).CollectedEvidenceCount);
    }

    [Fact]
    public async Task CanonicalObjectiveBinding_DoesNotCountForeignOrganizationArtifact()
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db);
        await StoreCanonicalEvidenceAsync(
            db,
            fixture,
            ArtifactStorageStates.Released,
            fixture.ObjectiveId,
            Guid.NewGuid());

        var result = await ReadAsync(db, fixture);

        Assert.Equal(1, Node(result, fixture.ObjectiveId).EvidenceRequirementCount);
        Assert.Equal(0, Node(result, fixture.ObjectiveId).CollectedEvidenceCount);
    }
    [Fact]
    public async Task ObjectiveConnectedWorkspace_UsesCanonicalAssociationAndReleasedVersion()
    {
        await using var db = CreateDb();
        var fixture = await SeedAsync(db);
        var artifactId = await StoreCanonicalEvidenceAsync(db, fixture, ArtifactStorageStates.Released);
        var permissions = new HashSet<string>(Context(fixture).Permissions, StringComparer.Ordinal)
        {
            ArtyPermissions.Artifact.View,
            ArtyPermissions.AssessmentObjective.View
        };
        var context = Context(fixture) with { Permissions = permissions };

        var result = await Service(context).GetObjectiveConnectedWorkspaceAsync(
            db,
            fixture.OrganizationId,
            fixture.AssessmentId,
            fixture.ObjectiveId);

        var artifact = Assert.Single(result.Artifacts.Items);
        Assert.Equal(artifactId, artifact.ArtifactId);
        Assert.True(artifact.IsCollected);
        Assert.Equal(1, artifact.VersionNumber);
        Assert.Equal(1, result.Counts.ArtifactCount);
    }
    [Fact]
    public async Task OpenTask_HasSeparateOpenCount_WithoutChangingLegacyTotal()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var result = await ReadAsync(db, f);
        Assert.True(result.CanViewOpenWorkItems);
        Assert.Equal(ArtyPermissions.Work.View, result.OpenWorkItemViewPermission);
        Assert.Equal(1, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(1, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task CompletedTask_RemainsInLegacyCount_ButNotOpenCount()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f, DateTime.UtcNow);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var result = await ReadAsync(db, f);
        Assert.Equal(1, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(0, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task ArchivedTask_ContributesToNeitherCount()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f, archived: true);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var result = await ReadAsync(db, f);
        Assert.Equal(0, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(0, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task RevokedLink_DoesNotContribute()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId, revoked: true));
        var result = await ReadAsync(db, f);
        Assert.Equal(0, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(0, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task DuplicateActiveLinks_CountOneDistinctTaskPerNode()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId), Link(item, f.ObjectiveId),
            Link(item, f.ObjectiveId, revoked: true));
        var result = await ReadAsync(db, f);
        Assert.Equal(1, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(1, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task OneTaskLinkedToTwoObjectives_CountsOnceOnEachExactNode()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId), Link(item, f.OtherObjectiveId));
        var result = await ReadAsync(db, f);
        Assert.Equal(1, Node(result, f.ObjectiveId).OpenWorkItemCount);
        Assert.Equal(1, Node(result, f.OtherObjectiveId).OpenWorkItemCount);
        Assert.Equal(0, Node(result, f.ControlId).OpenWorkItemCount);
        Assert.Equal(0, Node(result, f.FamilyId).OpenWorkItemCount);
    }

    [Fact]
    public async Task DirectControlAndFamilyLinks_DoNotBecomeInventedObjectiveLinks()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ControlId), Link(item, f.FamilyId));
        var result = await ReadAsync(db, f);
        Assert.Equal(1, Node(result, f.ControlId).OpenWorkItemCount);
        Assert.Equal(1, Node(result, f.FamilyId).OpenWorkItemCount);
        Assert.Equal(0, Node(result, f.ObjectiveId).OpenWorkItemCount);
        Assert.Equal(0, Node(result, f.OtherObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task WrongLinkType_IsNotAnAssessmentNodeAssociation()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        var link = Link(item, f.ObjectiveId);
        link.LinkType = "OtherFixtureLink";
        await StoreAsync(db, item, link);
        Assert.Equal(0, Node(await ReadAsync(db, f), f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task ForeignAssessmentTask_CannotContributeThroughCurrentNodeLink()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var foreign = await SeedAsync(db);
        var item = TaskItem(foreign);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var result = await ReadAsync(db, f);
        Assert.Equal(0, Node(result, f.ObjectiveId).WorkItemCount);
        Assert.Equal(0, Node(result, f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task CurrentTaskLinkedToForeignNode_IsNotPublishedInEitherAssessment()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var foreign = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, foreign.ObjectiveId), Link(item, Guid.NewGuid()));
        var result = await ReadAsync(db, f);
        Assert.All(result.Nodes, node => Assert.Equal(0, node.OpenWorkItemCount));
        Assert.Equal(0, Node(await ReadAsync(db, foreign), foreign.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task OrganizationLevelTask_IsNotImplicitlyAnAssessmentTask()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        item.AssessmentId = null;
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        Assert.Equal(0, Node(await ReadAsync(db, f), f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task KnownEmptySnapshot_PublishesZeroForEveryPinnedNode()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var result = await ReadAsync(db, f);
        Assert.True(result.CanViewOpenWorkItems);
        Assert.Equal(4, result.Nodes.Count);
        Assert.All(result.Nodes, node => Assert.Equal(0, node.OpenWorkItemCount));
    }

    [Fact]
    public async Task MissingTaskPermission_PublishesUnknownAndNoTaskMetadata()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var result = await ReadAsync(db, f, Context(f, taskView: false));
        Assert.False(result.CanViewOpenWorkItems);
        Assert.All(result.Nodes, node => Assert.Null(node.OpenWorkItemCount));
        Assert.All(result.Nodes, node => Assert.Equal(0, node.WorkItemCount));
    }

    [Fact]
    public async Task MissingExecutionPermission_IsRejectedAtServiceBoundary()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var context = new ActiveSecurityContext(f.UserId, f.OrganizationId, f.OrganizationId,
            f.AssessmentId, AccessPath.DirectMember, null, null,
            new HashSet<string> { ArtyPermissions.Work.View });
        var error = await Assert.ThrowsAsync<AssessmentExecutionTenantException>(() =>
            Service(context).GetWorkspaceAsync(db, f.OrganizationId, f.AssessmentId));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task MissingSecurityContext_IsRejected()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var error = await Assert.ThrowsAsync<AssessmentExecutionTenantException>(() =>
            Service(null).GetWorkspaceAsync(db, f.OrganizationId, f.AssessmentId));
        Assert.Equal(401, error.StatusCode);
    }

    [Fact]
    public async Task ForeignTargetOrganization_IsRejected()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var error = await Assert.ThrowsAsync<AssessmentExecutionTenantException>(() =>
            Service(Context(f)).GetWorkspaceAsync(db, Guid.NewGuid(), f.AssessmentId));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task AssessmentScopedContext_CannotReadAnotherAssessment()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var other = await SeedAsync(db);
        var error = await Assert.ThrowsAsync<AssessmentExecutionTenantException>(() =>
            Service(Context(f)).GetWorkspaceAsync(db, f.OrganizationId, other.AssessmentId));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task ProviderAndExternalContexts_UseEffectivePermissionsInTargetAssessment()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        foreach (var accessPath in new[] { AccessPath.ProviderDelegated, AccessPath.ExternalGrant })
        {
            var authorized = await ReadAsync(db, f, Context(f, accessPath: accessPath));
            Assert.Equal(1, Node(authorized, f.ObjectiveId).OpenWorkItemCount);
            var denied = await ReadAsync(db, f, Context(f, taskView: false, accessPath: accessPath));
            Assert.False(denied.CanViewOpenWorkItems);
            Assert.Null(Node(denied, f.ObjectiveId).OpenWorkItemCount);
        }
    }

    [Fact]
    public async Task CompletionAndReopening_TrackPersistedCompletionTimestamp()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        item.Status = "Custom display status";
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        Assert.Equal(1, Node(await ReadAsync(db, f), f.ObjectiveId).OpenWorkItemCount);
        var tracked = await db.Set<AssessmentWorkItem>().SingleAsync(x => x.Id == item.Id);
        tracked.CompletedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(0, Node(await ReadAsync(db, f), f.ObjectiveId).OpenWorkItemCount);
        tracked = await db.Set<AssessmentWorkItem>().SingleAsync(x => x.Id == item.Id);
        tracked.CompletedAtUtc = null;
        tracked.Status = WorkItemStatuses.Complete;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        // The canonical read predicate is timestamp-based, not inferred from a label.
        Assert.Equal(1, Node(await ReadAsync(db, f), f.ObjectiveId).OpenWorkItemCount);
    }

    [Fact]
    public async Task ProjectionReads_DoNotWriteStateHistoryOrChangeConcurrency()
    {
        await using var db = CreateDb();
        var f = await SeedAsync(db);
        var item = TaskItem(f);
        await StoreAsync(db, item, Link(item, f.ObjectiveId));
        var before = await db.Assessments.AsNoTracking().SingleAsync(x => x.Id == f.AssessmentId);
        var result = await ReadAsync(db, f);
        Assert.Equal(before.ConcurrencyToken, result.AssessmentConcurrencyToken);
        Assert.Equal(before.VersionNumber, result.VersionNumber);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Empty(await db.Set<AssessmentWorkItemHistory>().ToArrayAsync());
    }

    [Fact]
    public async Task DedicatedTenantDatabase_DoesNotFallBackToAnotherDatabase()
    {
        await using var first = CreateDb();
        await using var second = CreateDb();
        var f = await SeedAsync(first);
        var item = TaskItem(f);
        await StoreAsync(first, item, Link(item, f.ObjectiveId));
        var error = await Assert.ThrowsAsync<AssessmentExecutionTenantException>(() =>
            Service(Context(f)).GetWorkspaceAsync(second, f.OrganizationId, f.AssessmentId));
        Assert.Equal(404, error.StatusCode);
        Assert.Equal(1, Node(await ReadAsync(first, f), f.ObjectiveId).OpenWorkItemCount);
    }
}
