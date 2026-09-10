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

        var implementationStatementProperties =
            typeof(
                UpdateAssessmentObjectiveImplementationStatementRequest)
                .GetProperties();

        /*
         * The governed rich-text document remains the single
         * permission-scoped mutation payload. Concurrency and
         * edit-lease identity are transport/control metadata
         * required to preserve the canonical write boundary.
         */
        Assert.Equal(
            4,
            implementationStatementProperties.Length);

        Assert.Single(
            implementationStatementProperties,
            x =>
                x.Name !=
                    nameof(
                        UpdateAssessmentObjectiveImplementationStatementRequest
                            .ExpectedOperationalConcurrencyToken) &&
                x.Name !=
                    nameof(
                        UpdateAssessmentObjectiveImplementationStatementRequest
                            .EditLeaseToken) &&
                x.Name !=
                    nameof(
                        UpdateAssessmentObjectiveImplementationStatementRequest
                            .EditLeaseClientInstanceId));

        Assert.Equal(
            typeof(Guid?),
            typeof(
                UpdateAssessmentObjectiveImplementationStatementRequest)
                .GetProperty(
                    nameof(
                        UpdateAssessmentObjectiveImplementationStatementRequest
                            .EditLeaseToken))!
                .PropertyType);

        Assert.Equal(
            typeof(string),
            typeof(
                UpdateAssessmentObjectiveImplementationStatementRequest)
                .GetProperty(
                    nameof(
                        UpdateAssessmentObjectiveImplementationStatementRequest
                            .EditLeaseClientInstanceId))!
                .PropertyType);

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