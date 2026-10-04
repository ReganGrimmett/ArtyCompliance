using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunAdmissionService
{
    // Management verifies a future selection without staging a Job, Binding or run receipt.
    internal static bool PlanRequiresGovernedScript(ArtimationExecutablePlan plan) => RequiresScript(plan);
    internal static Task RequireScheduleAssessmentAsync(TenantDbContext db, Guid? assessmentId,
        ArtifactDefinitionVersion artifact, PublishedArtimationRecipeDescriptor recipe, CancellationToken cancellationToken) =>
        RequireAssessmentAsync(db, assessmentId, artifact, recipe, cancellationToken);
}