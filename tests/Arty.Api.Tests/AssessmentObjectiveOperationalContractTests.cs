using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalContractTests
{
    [Fact]
    public void WorkspaceContract_ContainsSeparatedPreparationAndC3PaoState()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalWorkspaceResult);

        foreach (
            var property
            in new[]
            {
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .PreparationStatuses),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .TrendingDetermination),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .ImplementationStatement),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .SummaryNotes),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .C3PaoEvidenceStatuses),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .FinalDetermination),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .C3PaoAssessmentNotes),
                nameof(
                    AssessmentObjectiveOperationalWorkspaceResult
                        .Capabilities)
            })
        {
            Assert.NotNull(
                type.GetProperty(
                    property));
        }
    }

    [Fact]
    public void WorkspaceContract_DoesNotExposeRemovedObjectiveExecutionFields()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalWorkspaceResult);

        foreach (
            var property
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
                "FrameworkVersion"
            })
        {
            Assert.Null(
                type.GetProperty(
                    property));
        }
    }

    [Fact]
    public void MutationContracts_AreSeparatedByPermissionBoundary()
    {
        Assert.Single(
            typeof(
                UpdateAssessmentObjectivePreparationStatusesRequest)
                .GetProperties(),
            x =>
                x.Name !=
                nameof(
                    UpdateAssessmentObjectivePreparationStatusesRequest
                        .ExpectedOperationalConcurrencyToken));

        Assert.Single(
            typeof(
                UpdateAssessmentObjectiveTrendingRequest)
                .GetProperties(),
            x =>
                x.Name !=
                nameof(
                    UpdateAssessmentObjectiveTrendingRequest
                        .ExpectedOperationalConcurrencyToken));

        Assert.Single(
            typeof(
                UpdateAssessmentObjectiveImplementationStatementRequest)
                .GetProperties(),
            x =>
                x.Name !=
                nameof(
                    UpdateAssessmentObjectiveImplementationStatementRequest
                        .ExpectedOperationalConcurrencyToken));

        Assert.Single(
            typeof(
                UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest)
                .GetProperties(),
            x =>
                x.Name !=
                nameof(
                    UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest
                        .ExpectedOperationalConcurrencyToken));
    }

    [Fact]
    public void Capabilities_ExposeCanonicalObjectActionsWithoutDuplicatingTheirPermissions()
    {
        var type =
            typeof(
                AssessmentObjectiveOperationalCapabilities);

        foreach (
            var property
            in new[]
            {
                nameof(
                    AssessmentObjectiveOperationalCapabilities
                        .CanViewArtifacts),
                nameof(
                    AssessmentObjectiveOperationalCapabilities
                        .CanViewDocuments),
                nameof(
                    AssessmentObjectiveOperationalCapabilities
                        .CanCreateFinding),
                nameof(
                    AssessmentObjectiveOperationalCapabilities
                        .CanCreatePoam),
                nameof(
                    AssessmentObjectiveOperationalCapabilities
                        .CanCreateTask)
            })
        {
            Assert.NotNull(
                type.GetProperty(
                    property));
        }
    }

    [Fact]
    public void
        FinalDeterminationRequest_IncludesOperationalConcurrencyToken()
    {
        var property =
            typeof(
                UpdateAssessmentObjectiveFinalDeterminationRequest)
                .GetProperty(
                    "ExpectedOperationalConcurrencyToken");

        Assert.NotNull(
            property);

        Assert.Equal(
            typeof(Guid?),
            property.PropertyType);
    }
}