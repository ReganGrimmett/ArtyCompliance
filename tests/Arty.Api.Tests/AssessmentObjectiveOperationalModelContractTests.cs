using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalModelContractTests
{
    [Fact]
    public void OperationalState_ContainsPurposeBuiltPreparationFields()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalState);

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .TrendingDetermination)));

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .ImplementationStatement)));

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .SummaryNotesJson)));

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .C3PaoAssessmentNotesJson)));

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .PreparationStatuses)));

        Assert.NotNull(
            type.GetProperty(
                nameof(
                    AssessmentObjectiveOperationalState
                        .C3PaoEvidenceStatuses)));
    }

    [Fact]
    public void OperationalState_DoesNotReintroduceRemovedObjectiveExecutionFields()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalState);

        foreach (
            var propertyName
            in new[]
            {
                "WorkflowStatus",
                "WorkflowState",
                "EvaluationState",
                "AssessmentMethods",
                "AssessmentMethodsJson",
                "AssignedAssessorUserId",
                "DueDate",
                "DueDateUtc",
                "FinalDetermination"
            })
        {
            Assert.Null(
                type.GetProperty(
                    propertyName));
        }
    }

    [Fact]
    public void PreparationAndC3PaoEvidenceStatus_AreSeparateNormalizedCollections()
    {
        Assert.NotEqual(
            typeof(
                AssessmentObjectivePreparationStatus),
            typeof(
                AssessmentObjectiveC3PaoEvidenceStatus));

        Assert.NotNull(
            typeof(
                AssessmentObjectivePreparationStatus)
                .GetProperty(
                    nameof(
                        AssessmentObjectivePreparationStatus
                            .Status)));

        Assert.NotNull(
            typeof(
                AssessmentObjectiveC3PaoEvidenceStatus)
                .GetProperty(
                    nameof(
                        AssessmentObjectiveC3PaoEvidenceStatus
                            .Status)));
    }

    [Fact]
    public void OperationalRevision_PreservesActorTargetAndAccessProvenance()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalRevision);

        foreach (
            var propertyName
            in new[]
            {
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .ChangedByUserId),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .TargetOrganizationId),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .ActorOrganizationId),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .AccessPath),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .Designation),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .AccessGrantId),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .BeforeJson),
                nameof(
                    AssessmentObjectiveOperationalRevision
                        .AfterJson)
            })
        {
            Assert.NotNull(
                type.GetProperty(
                    propertyName));
        }
    }
}