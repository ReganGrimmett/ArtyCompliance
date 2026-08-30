using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Execution;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed partial class AssessmentObjectiveOperationalTenantServiceTests
{
	private sealed record Fixture(Guid TargetOrganizationId, Guid C3PaoOrganizationId, Guid UserId, Guid GrantId, Guid AssessmentId, Guid NodeId, Guid AssessmentConcurrencyToken);

	private sealed class FakeCurrentSecurityContext : ICurrentSecurityContext
	{
		private readonly ActiveSecurityContext? _context;

		public FakeCurrentSecurityContext(ActiveSecurityContext? context)
		{
			_context = context;
		}

		public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken cancellationToken = default(CancellationToken))
		{
			return Task.FromResult(_context);
		}
	}

	[Fact]
	public async Task PreparationWrite_PersistsNormalizedStatusesAndAuditProvenance()
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db);
		AssessmentExecutionTenantService service = CreateService(DirectContext(fixture));
		await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
		{
			("ExpectedOperationalConcurrencyToken", null),
			("PreparationStatuses", new string[3] { " needsartifact ", "NeedsDocumentation", "needsartifact" })
		}));
		db.ChangeTracker.Clear();
		AssessmentObjectiveOperationalState state = await db.Set<AssessmentObjectiveOperationalState>().AsNoTracking().Include((AssessmentObjectiveOperationalState x) => x.PreparationStatuses)
			.SingleAsync();
		Assert.Equal(2, state.PreparationStatuses.Count);
		Assert.Contains((IEnumerable<AssessmentObjectivePreparationStatus>)state.PreparationStatuses, (Predicate<AssessmentObjectivePreparationStatus>)((AssessmentObjectivePreparationStatus x) => x.Status == "NeedsArtifact"));
		Assert.Contains((IEnumerable<AssessmentObjectivePreparationStatus>)state.PreparationStatuses, (Predicate<AssessmentObjectivePreparationStatus>)((AssessmentObjectivePreparationStatus x) => x.Status == "NeedsDocumentation"));
		Assert.NotEqual(Guid.Empty, state.ConcurrencyToken);
		AssessmentObjectiveOperationalRevision revision = Assert.Single(await db.Set<AssessmentObjectiveOperationalRevision>().AsNoTracking().ToListAsync());
		Assert.Contains("Preparation", revision.EventType);
		Assert.Equal(fixture.UserId, revision.ChangedByUserId);
		Assert.Equal(fixture.TargetOrganizationId, revision.TargetOrganizationId);
		Assert.Equal(fixture.TargetOrganizationId, revision.ActorOrganizationId);
		Assert.Equal(AccessPath.DirectMember.ToString(), revision.AccessPath);
		Assert.Null(revision.AccessGrantId);
	}

	[Fact]
	public async Task StaleOperationalConcurrencyToken_IsRejectedWithoutSecondRevision()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(DirectContext(fixture));
			await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
			{
				("ExpectedOperationalConcurrencyToken", null),
				("PreparationStatuses", new string[1] { "NeedsArtifact" })
			}));
			await ExpectStatusAsync(409, async delegate
			{
				await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", Guid.NewGuid()),
					("PreparationStatuses", new string[1] { "NeedsDocumentation" })
				}));
			});
			Assert.Equal(1, await db.Set<AssessmentObjectiveOperationalRevision>().CountAsync());
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task CompleteWithOutstandingNeed_IsRejectedBeforePersistence()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(DirectContext(fixture));
			await ExpectStatusAsync(400, async delegate
			{
				await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("PreparationStatuses", new string[2] { "Complete", "NeedsArtifact" })
				}));
			});
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalState>().CountAsync());
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalRevision>().CountAsync());
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task MissingPreparationPermission_IsRejectedByService()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(DirectContext(permissions: new HashSet<string>(new string[1] { "assessment.objective.view" }, StringComparer.Ordinal), fixture: fixture));
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("PreparationStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalState>().CountAsync());
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task WrongTargetOrganization_IsRejectedFailClosed()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			Guid wrongOrganizationId = Guid.NewGuid();
			ActiveSecurityContext context = DirectContext(fixture)with
			{
				TargetOrganizationId = wrongOrganizationId,
				ActorOrganizationId = wrongOrganizationId
			};
			AssessmentExecutionTenantService service = CreateService(context);
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("PreparationStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task DirectMember_CannotPerformFormalC3PaoMutation()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(DirectContext(fixture));
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalState>().CountAsync());
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task ProviderDelegatedConfiguredC3Pao_CanWriteFormalEvidenceWithAuditProvenance()
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db);
		AssessmentExecutionTenantService service = CreateService(ProviderContext(fixture));
		await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
		{
			("ExpectedOperationalConcurrencyToken", null),
			("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
		}));
		db.ChangeTracker.Clear();
		AssessmentObjectiveOperationalState state = await db.Set<AssessmentObjectiveOperationalState>().AsNoTracking().Include((AssessmentObjectiveOperationalState x) => x.C3PaoEvidenceStatuses)
			.SingleAsync();
		Assert.Single(state.C3PaoEvidenceStatuses);
		Assert.Equal("NeedsArtifact", state.C3PaoEvidenceStatuses.Single().Status);
		AssessmentObjectiveOperationalRevision revision = Assert.Single(await db.Set<AssessmentObjectiveOperationalRevision>().AsNoTracking().ToListAsync());
		Assert.Contains("C3PaoEvidence", revision.EventType);
		Assert.Equal(fixture.UserId, revision.ChangedByUserId);
		Assert.Equal(fixture.TargetOrganizationId, revision.TargetOrganizationId);
		Assert.Equal(fixture.C3PaoOrganizationId, revision.ActorOrganizationId);
		Assert.Equal(AccessPath.ProviderDelegated.ToString(), revision.AccessPath);
		Assert.Equal(AccessDesignation.Assessor.ToString(), revision.Designation);
		Assert.Equal(fixture.GrantId, revision.AccessGrantId);
	}

	[Fact]
	public async Task ProviderDelegatedWrongActorOrganization_CannotPerformFormalMutation()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			ActiveSecurityContext context = ProviderContext(fixture)with
			{
				ActorOrganizationId = Guid.NewGuid()
			};
			AssessmentExecutionTenantService service = CreateService(context);
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task ExternalAssessorWithoutAssessmentScopedContext_CannotPerformFormalMutation()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(ExternalContext(fixture, null));
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task ExternalAssessorWithoutActiveAssignment_CannotPerformFormalMutation()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db, "Official", includeAssignment: true, assignmentActive: false);
			AssessmentExecutionTenantService service = CreateService(ExternalContext(fixture, fixture.AssessmentId));
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task MockAssessment_CannotPerformFormalC3PaoMutation()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db, "Mock");
			AssessmentExecutionTenantService service = CreateService(ProviderContext(fixture));
			await ExpectStatusAsync(403, async delegate
			{
				await service.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
				}));
			});
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task PreparationAndC3PaoEvidenceStatuses_RemainIndependent()
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db);
		AssessmentExecutionTenantService preparationService = CreateService(DirectContext(fixture));
		await preparationService.UpdateObjectivePreparationStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectivePreparationStatusesRequest>(new(string, object)[2]
		{
			("ExpectedOperationalConcurrencyToken", null),
			("PreparationStatuses", new string[1] { "NeedsDocumentation" })
		}));
		db.ChangeTracker.Clear();
		AssessmentObjectiveOperationalState firstState = await db.Set<AssessmentObjectiveOperationalState>().AsNoTracking().SingleAsync();
		AssessmentExecutionTenantService formalService = CreateService(ProviderContext(fixture));
		await formalService.UpdateObjectiveC3PaoEvidenceStatusesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest>(new(string, object)[2]
		{
			("ExpectedOperationalConcurrencyToken", firstState.ConcurrencyToken),
			("C3PaoEvidenceStatuses", new string[1] { "NeedsArtifact" })
		}));
		db.ChangeTracker.Clear();
		AssessmentObjectiveOperationalState state = await db.Set<AssessmentObjectiveOperationalState>().AsNoTracking().Include((AssessmentObjectiveOperationalState x) => x.PreparationStatuses)
			.Include((AssessmentObjectiveOperationalState x) => x.C3PaoEvidenceStatuses)
			.SingleAsync();
		Assert.Equal("NeedsDocumentation", Assert.Single(state.PreparationStatuses).Status);
		Assert.Equal("NeedsArtifact", Assert.Single(state.C3PaoEvidenceStatuses).Status);
	}

	[Theory]
	[InlineData(new object[] { "NotSet", "Met", null })]
	[InlineData(new object[] { "Met", null, "Met" })]
	[InlineData(new object[] { "NotMet", null, "NotMet" })]
	[InlineData(new object[] { "NotApplicable", null, "NotApplicable" })]
	public async Task FinalDetermination_UpdatesCanonicalAssessmentNode(string requested, string? initialDetermination, string? expectedPersistence)
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db, "Official", includeAssignment: true, assignmentActive: true, initialDetermination);
		AssessmentExecutionTenantService service = CreateService(ExternalContext(fixture, fixture.AssessmentId));
		await service.UpdateObjectiveFinalDeterminationAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveFinalDeterminationRequest>(new(string, object)[4]
		{
			("ExpectedAssessmentConcurrencyToken", fixture.AssessmentConcurrencyToken),
			("ExpectedExecutionConcurrencyToken", null), ("ExpectedOperationalConcurrencyToken", null), ("FinalDetermination", requested)
		}));
		db.ChangeTracker.Clear();
		Assert.Equal(expectedPersistence, (await db.Set<AssessmentFrameworkNode>().AsNoTracking().SingleAsync((AssessmentFrameworkNode x) => x.Id == fixture.NodeId)).Determination);
		AssessmentObjectiveOperationalRevision operationalRevision = Assert.Single(await db.Set<AssessmentObjectiveOperationalRevision>().AsNoTracking().ToListAsync());
		Assert.Equal("ObjectiveFinalDeterminationUpdated", operationalRevision.EventType);
		Assert.Null(typeof(AssessmentObjectiveOperationalState).GetProperty("FinalDetermination"));
	}

	[Fact]
	public async Task ExternalFinalDetermination_AuditsGrantAndNullActorOrganization()
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db);
		AssessmentExecutionTenantService service = CreateService(ExternalContext(fixture, fixture.AssessmentId));
		await service.UpdateObjectiveFinalDeterminationAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveFinalDeterminationRequest>(new(string, object)[4]
		{
			("ExpectedAssessmentConcurrencyToken", fixture.AssessmentConcurrencyToken),
			("ExpectedExecutionConcurrencyToken", null), ("ExpectedOperationalConcurrencyToken", null), ("FinalDetermination", "NotMet")
		}));
		db.ChangeTracker.Clear();
		AssessmentObjectiveOperationalRevision revision = Assert.Single(await db.Set<AssessmentObjectiveOperationalRevision>().AsNoTracking().ToListAsync());
		Assert.Equal(fixture.UserId, revision.ChangedByUserId);
		Assert.Equal(fixture.TargetOrganizationId, revision.TargetOrganizationId);
		Assert.Null(revision.ActorOrganizationId);
		Assert.Equal(AccessPath.ExternalGrant.ToString(), revision.AccessPath);
		Assert.Equal(AccessDesignation.Assessor.ToString(), revision.Designation);
		Assert.Equal(fixture.GrantId, revision.AccessGrantId);
	}

	[Fact]
	public async Task UnsafeSummaryRichText_IsRejectedBeforePersistence()
	{
		TenantDbContext db = CreateDb();
		try
		{
			Fixture fixture = await SeedAsync(db);
			AssessmentExecutionTenantService service = CreateService(DirectContext(fixture));
			AssessmentObjectiveRichTextDocument unsafeDocument = new AssessmentObjectiveRichTextDocument(1, "{\n  \"type\": \"doc\",\n  \"content\": [\n    {\n      \"type\": \"script\",\n      \"content\": []\n    }\n  ]\n}");
			await ExpectStatusAsync(400, async delegate
			{
				await service.UpdateObjectiveSummaryNotesAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId, Request<UpdateAssessmentObjectiveSummaryNotesRequest>(new(string, object)[2]
				{
					("ExpectedOperationalConcurrencyToken", null),
					("SummaryNotes", unsafeDocument)
				}));
			});
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalState>().CountAsync());
			Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalRevision>().CountAsync());
		}
		finally
		{
			if (db != null)
			{
				await db.DisposeAsync();
			}
		}
	}

	[Fact]
	public async Task LegacyGet_ProjectsOnlyDeterministicFieldsAndDoesNotPersistOperationalState()
	{
		await using TenantDbContext db = CreateDb();
		Fixture fixture = await SeedAsync(db);
		db.Set<AssessmentExecutionNodeState>().Add(new AssessmentExecutionNodeState
		{
			AssessmentId = fixture.AssessmentId,
			AssessmentFrameworkNodeId = fixture.NodeId,
			TrendingDetermination = "TrendingMet",
			ImplementationStatement = "Legacy implementation statement.",
			AssessmentNotes = "Legacy assessment notes.",
			OrganizationFacingNotes = "Legacy organization notes.",
			AssessorNotes = "Legacy assessor notes.",
			UpdatedByUserId = fixture.UserId,
			UpdatedAtUtc = DateTime.UtcNow,
			CreatedAtUtc = DateTime.UtcNow,
			ConcurrencyToken = Guid.NewGuid()
		});
		await db.SaveChangesAsync();
		db.ChangeTracker.Clear();
		AssessmentExecutionTenantService service = CreateService(ProviderContext(fixture));
		AssessmentObjectiveOperationalWorkspaceResult result = await service.GetObjectiveOperationalWorkspaceAsync(db, fixture.TargetOrganizationId, fixture.AssessmentId, fixture.NodeId);
		Assert.Equal("Met", result.TrendingDetermination);
		Assert.NotNull(
		    result.ImplementationStatement);

		Assert.Contains(
		    "Legacy implementation statement.",
		    result.ImplementationStatement!
		        .ContentJson);
		Assert.Null(result.SummaryNotes);
		Assert.Null(result.C3PaoAssessmentNotes);
		Assert.Equal(0, await db.Set<AssessmentObjectiveOperationalState>().CountAsync());
	}

	private static async Task<Fixture> SeedAsync(TenantDbContext db, string assessmentType = "Official", bool includeAssignment = true, bool assignmentActive = true, string? initialDetermination = null)
	{
		Guid targetOrganizationId = Guid.NewGuid();
		Guid c3PaoOrganizationId = Guid.NewGuid();
		Guid userId = Guid.NewGuid();
		Guid grantId = Guid.NewGuid();
		Assessment assessment = new Assessment
		{
			Id = Guid.NewGuid(),
			Name = "Objective Runtime Security Test",
			Framework = "CMMC",
			Level = "2",
			Revision = "2",
			AssessmentType = assessmentType,
			Status = "In Progress",
			WorkflowState = "InProgress",
			C3PaoOrganizationId = c3PaoOrganizationId,
			FrameworkVersionId = null,
			IsFinalized = false,
			VersionNumber = 1,
			ConcurrencyToken = Guid.NewGuid()
		};
		AssessmentFrameworkNode node = new AssessmentFrameworkNode
		{
			Id = Guid.NewGuid(),
			AssessmentId = assessment.Id,
			FrameworkVersionId = Guid.NewGuid(),
			FrameworkNodeId = Guid.NewGuid(),
			LogicalNodeId = Guid.NewGuid(),
			NodeKey = "AC.L2-3.1.1[a]",
			CanonicalType = "Objective",
			DisplayType = "Objective",
			Code = "AC.L2-3.1.1[a]",
			Title = "Authorized users are identified.",
			SortOrder = 1,
			IsAssessable = true,
			IsScoreBearing = false,
			AllowNotApplicable = true,
			RollupFromChildren = false,
			InheritanceAllowed = false,
			Determination = initialDetermination,
			WorkflowState = "NeedsEvidence",
			ResponsibilityType = "Customer",
			Assessment = assessment
		};
		assessment.FrameworkNodes.Add(node);
		if (includeAssignment)
		{
			assessment.AssessorAssignments.Add(new AssessmentAssessorAssignment
			{
				AssessmentId = assessment.Id,
				AssessorUserId = userId,
				IsLead = true,
				IsActive = assignmentActive,
				AssignedByUserId = userId,
				AssignedAtUtc = DateTime.UtcNow,
				ConcurrencyToken = Guid.NewGuid(),
				Assessment = assessment
			});
		}
		db.Assessments.Add(assessment);
		await db.SaveChangesAsync();
		Guid assessmentConcurrencyToken = assessment.ConcurrencyToken;
		db.ChangeTracker.Clear();
		return new Fixture(targetOrganizationId, c3PaoOrganizationId, userId, grantId, assessment.Id, node.Id, assessmentConcurrencyToken);
	}

	private static AssessmentExecutionTenantService CreateService(ActiveSecurityContext context)
	{
		return new AssessmentExecutionTenantService(new FakeCurrentSecurityContext(context));
	}

	private static ActiveSecurityContext DirectContext(Fixture fixture, IReadOnlySet<string>? permissions = null)
	{
		return new ActiveSecurityContext(fixture.UserId, fixture.TargetOrganizationId, fixture.TargetOrganizationId, fixture.AssessmentId, AccessPath.DirectMember, null, null, permissions ?? AllPermissions());
	}

	private static ActiveSecurityContext ProviderContext(Fixture fixture)
	{
		return new ActiveSecurityContext(fixture.UserId, fixture.TargetOrganizationId, fixture.C3PaoOrganizationId, fixture.AssessmentId, AccessPath.ProviderDelegated, AccessDesignation.Assessor, fixture.GrantId, AllPermissions());
	}

	private static ActiveSecurityContext ExternalContext(Fixture fixture, Guid? assessmentId)
	{
		IReadOnlySet<string> collection = AccessPermissionPolicy.Apply(AccessPath.ExternalGrant, AccessDesignation.Assessor, ArtyPermissions.All);
		return new ActiveSecurityContext(fixture.UserId, fixture.TargetOrganizationId, null, assessmentId, AccessPath.ExternalGrant, AccessDesignation.Assessor, fixture.GrantId, new HashSet<string>(collection, StringComparer.Ordinal));
	}

	private static IReadOnlySet<string> AllPermissions()
	{
		return new HashSet<string>(ArtyPermissions.All, StringComparer.Ordinal);
	}

	private static TenantDbContext CreateDb()
	{
		DbContextOptions<TenantDbContext> options = new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
		return new TenantDbContext(options);
	}

	private static T Request<T>(params (string Name, object? Value)[] values)
	{
		Dictionary<string, object> supplied = values.ToDictionary<(string, object), string, object>(((string Name, object Value) x) => x.Name, ((string Name, object Value) x) => x.Value, StringComparer.OrdinalIgnoreCase);
		ConstructorInfo constructorInfo = typeof(T).GetConstructors(BindingFlags.Instance | BindingFlags.Public).Single();
		object[] parameters = constructorInfo.GetParameters().Select(delegate(ParameterInfo parameter)
		{
			if (!supplied.TryGetValue(parameter.Name ?? string.Empty, out var value))
			{
				throw new InvalidOperationException($"No value was supplied for {typeof(T).Name}.{parameter.Name}.");
			}
			return value;
		}).ToArray();
		return (T)constructorInfo.Invoke(parameters);
	}

	private static async Task<Exception> ExpectStatusAsync(int expectedStatusCode, Func<Task> operation)
	{
		Exception exception = await Record.ExceptionAsync(operation);
		Assert.NotNull(exception);
		PropertyInfo statusProperty = exception.GetType().GetProperty("StatusCode", BindingFlags.Instance | BindingFlags.Public);
		Assert.NotNull(statusProperty);
		int statusCode = Assert.IsType<int>(statusProperty.GetValue(exception));
		Assert.Equal(expectedStatusCode, statusCode);
		return exception;
	}
}
