using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public sealed class ProviderResourceManagementService :
    IProviderResourceManagementService
{


    public Task<ProviderResourceAssignmentReadModel> AssignAsync(
        CreateProviderAssignmentRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderResourceAssignmentReadModel
            {

                AssignmentId =
                    Guid.NewGuid(),

                ProviderOrganizationId =
                    request.ProviderOrganizationId,

                ResourceId =
                    request.ResourceId,

                AssessmentId =
                    request.AssessmentId,

                AssignmentRole =
                    request.AssignmentRole,

                Status =
                    "Assigned",

                CreatedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<ProviderWorkloadReadModel> GetWorkloadAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderWorkloadReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                AssignedAssessments =
                    0,

                UnassignedAssessments =
                    0,

                AvailableResources =
                    0,

                UtilizationPercent =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
