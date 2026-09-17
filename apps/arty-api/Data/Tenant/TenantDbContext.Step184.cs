using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.Readiness;
using Arty.Api.Data.Tenant.Ssp;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceStep184ReadinessInvariants()
    {
        EnforceImmutableReadinessHistory();
        InvalidateTrackedReadinessProjection();
    }

    private void EnforceImmutableReadinessHistory()
    {
        var invalidSnapshot =
            ChangeTracker
                .Entries<AssessmentReadinessSnapshot>()
                .FirstOrDefault(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted);

        if (invalidSnapshot is not null)
        {
            throw new InvalidOperationException(
                "Assessment readiness snapshots are immutable.");
        }

        var invalidHistory =
            ChangeTracker
                .Entries<AssessmentReadinessHistory>()
                .FirstOrDefault(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted);

        if (invalidHistory is not null)
        {
            throw new InvalidOperationException(
                "Assessment readiness history is immutable.");
        }
    }

    private void InvalidateTrackedReadinessProjection()
    {
        static bool Changed(
            EntityState state) =>
            state ==
                EntityState.Added ||
            state ==
                EntityState.Modified ||
            state ==
                EntityState.Deleted;

        var assessmentIds =
            new HashSet<Guid>();

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentFrameworkNode>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentArtifactRequirement>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentArtifactVersionBinding>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<Artifact>()
                .Where(x => Changed(x.State)))
        {
            /*
             * AssessmentId is the nullable legacy anchor.
             * Canonical Organization Artifacts may have no
             * direct Assessment ownership.
             */
            if (
                entry.Entity.AssessmentId
                    .HasValue)
            {
                assessmentIds.Add(
                    entry.Entity
                        .AssessmentId
                        .Value);
            }

            /*
             * An Artifact may support multiple Assessments.
             * Existing canonical associations must therefore
             * invalidate every affected Assessment projection.
             */
            var associatedAssessmentIds =
                Set<AssessmentArtifactAssociation>()
                    .AsNoTracking()
                    .Where(
                        association =>
                            association.ArtifactId ==
                                entry.Entity.Id &&
                            association.IsActive)
                    .Select(
                        association =>
                            association.AssessmentId)
                    .ToArray();

            foreach (
                var associatedAssessmentId
                in associatedAssessmentIds)
            {
                assessmentIds.Add(
                    associatedAssessmentId);
            }
        }

        /*
         * Association changes are themselves Assessment
         * readiness changes, even when the Artifact row is
         * otherwise unchanged.
         */
        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentArtifactAssociation>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<ManagedDocument>()
                .Where(x => Changed(x.State)))
        {
            if (entry.Entity.AssessmentId.HasValue)
            {
                assessmentIds.Add(
                    entry.Entity.AssessmentId.Value);
            }
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentSystemSecurityPlan>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentFinding>()
                .Where(x => Changed(x.State)))
        {
            if (entry.Entity.AssessmentId.HasValue)
            {
                assessmentIds.Add(
                    entry.Entity.AssessmentId.Value);
            }
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentPoamPlan>()
                .Where(x => Changed(x.State)))
        {
            assessmentIds.Add(
                entry.Entity.AssessmentId);
        }

        /*
         * ArtifactVersion and AssessmentPoamItem do not carry
         * AssessmentId directly. Resolve their canonical parent
         * without creating any alternate ownership relation.
         */
        var changedArtifactIds =
            ChangeTracker
                .Entries<ArtifactVersion>()
                .Where(x => Changed(x.State))
                .Select(x => x.Entity.ArtifactId)
                .Distinct()
                .ToArray();

        if (changedArtifactIds.Length > 0)
        {
            var trackedArtifacts =
                ChangeTracker
                    .Entries<Artifact>()
                    .Where(
                        x =>
                            changedArtifactIds
                                .Contains(x.Entity.Id))
                    .Select(x => x.Entity)
                    .ToDictionary(x => x.Id);

            foreach (var artifactId in changedArtifactIds)
            {
                if (
                    trackedArtifacts.TryGetValue(
                        artifactId,
                        out var trackedArtifact) &&
                    trackedArtifact.AssessmentId
                        .HasValue)
                {
                    assessmentIds.Add(
                        trackedArtifact
                            .AssessmentId
                            .Value);
                }
                else
                {
                    var assessmentId =
                        Set<Artifact>()
                            .AsNoTracking()
                            .Where(
                                x =>
                                    x.Id ==
                                        artifactId)
                            .Select(
                                x =>
                                    x.AssessmentId)
                            .SingleOrDefault();

                    if (assessmentId.HasValue)
                    {
                        assessmentIds.Add(
                            assessmentId.Value);
                    }
                }

                var associatedAssessmentIds =
                    Set<AssessmentArtifactAssociation>()
                        .AsNoTracking()
                        .Where(
                            association =>
                                association.ArtifactId ==
                                    artifactId &&
                                association.IsActive)
                        .Select(
                            association =>
                                association.AssessmentId)
                        .ToArray();

                foreach (
                    var associatedAssessmentId
                    in associatedAssessmentIds)
                {
                    assessmentIds.Add(
                        associatedAssessmentId);
                }
            }
        }

        var changedPlanIds =
            ChangeTracker
                .Entries<AssessmentPoamItem>()
                .Where(x => Changed(x.State))
                .Select(x => x.Entity.PlanId)
                .Distinct()
                .ToArray();

        if (changedPlanIds.Length > 0)
        {
            var trackedPlans =
                ChangeTracker
                    .Entries<AssessmentPoamPlan>()
                    .Where(
                        x =>
                            changedPlanIds
                                .Contains(x.Entity.Id))
                    .Select(x => x.Entity)
                    .ToDictionary(x => x.Id);

            foreach (var planId in changedPlanIds)
            {
                if (
                    trackedPlans.TryGetValue(
                        planId,
                        out var trackedPlan))
                {
                    assessmentIds.Add(
                        trackedPlan.AssessmentId);

                    continue;
                }

                var assessmentId =
                    Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                        .Where(x => x.Id == planId)
                        .Select(
                            x =>
                                (Guid?)x.AssessmentId)
                        .SingleOrDefault();

                if (assessmentId.HasValue)
                {
                    assessmentIds.Add(
                        assessmentId.Value);
                }
            }
        }

        foreach (var assessmentId in assessmentIds)
        {
            var trackedAssessment =
                ChangeTracker
                    .Entries<Assessment>()
                    .FirstOrDefault(
                        x =>
                            x.Entity.Id ==
                                assessmentId)?
                    .Entity;

            var assessment =
                trackedAssessment ??
                Assessments
                    .SingleOrDefault(
                        x =>
                            x.Id ==
                                assessmentId);

            if (
                assessment is null ||
                assessment.IsFinalized ||
                !assessment.ReadinessPercent.HasValue)
            {
                continue;
            }

            /*
             * Derived projection only. This does not advance
             * business VersionNumber or ConcurrencyToken.
             * Exact currentness is still established by the
             * immutable snapshot input fingerprint.
             */
            assessment.ReadinessPercent =
                null;
        }
    }
}