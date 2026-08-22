using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Assurance;
using Arty.Application.Assurance;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Assurance;

public sealed class AssuranceRulesTests
{
    [Fact]
    public void Open_review_can_enter_review()
    {
        Assert.True(
            AssuranceRules.CanTransitionReview(
                AssuranceReviewStates.Open,
                AssuranceReviewStates.InReview));
    }

    [Fact]
    public void Completed_review_is_terminal()
    {
        Assert.False(
            AssuranceRules.CanTransitionReview(
                AssuranceReviewStates.Completed,
                AssuranceReviewStates.InReview));
    }

    [Fact]
    public void Changes_requested_review_can_complete()
    {
        Assert.True(
            AssuranceRules.CanTransitionReview(
                AssuranceReviewStates.ChangesRequested,
                AssuranceReviewStates.Completed));
    }

    [Fact]
    public void Open_observation_can_be_acknowledged()
    {
        Assert.True(
            AssuranceRules.CanTransitionObservation(
                AssuranceObservationStates.Open,
                AssuranceObservationStates.Acknowledged));
    }

    [Fact]
    public void Acknowledged_observation_can_resolve()
    {
        Assert.True(
            AssuranceRules.CanTransitionObservation(
                AssuranceObservationStates.Acknowledged,
                AssuranceObservationStates.Resolved));
    }

    [Fact]
    public void Resolved_observation_cannot_reopen()
    {
        Assert.False(
            AssuranceRules.CanTransitionObservation(
                AssuranceObservationStates.Resolved,
                AssuranceObservationStates.Open));
    }

    [Fact]
    public void Open_and_acknowledged_observations_block_completion()
    {
        Assert.True(
            AssuranceRules.IsBlockingObservation(
                AssuranceObservationStates.Open));

        Assert.True(
            AssuranceRules.IsBlockingObservation(
                AssuranceObservationStates.Acknowledged));

        Assert.False(
            AssuranceRules.IsBlockingObservation(
                AssuranceObservationStates.Resolved));
    }

    [Fact]
    public void Assurance_targets_include_governed_content_but_exclude_provider_ip()
    {
        Assert.Contains(
            AssuranceTargetTypes.ManagedDocumentRevision,
            AssuranceTargetTypes.Allowed);

        Assert.Contains(
            AssuranceTargetTypes.SspRevision,
            AssuranceTargetTypes.Allowed);

        Assert.DoesNotContain(
            "ArtifactDefinition",
            AssuranceTargetTypes.Allowed);

        Assert.DoesNotContain(
            "ArtimationDefinition",
            AssuranceTargetTypes.Allowed);

        Assert.DoesNotContain(
            "ArtimationVersion",
            AssuranceTargetTypes.Allowed);

        Assert.DoesNotContain(
            "Connection",
            AssuranceTargetTypes.Allowed);
    }

    [Fact]
    public void Assurance_persistence_is_concurrent_and_restrictive()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        using var db =
            new TenantDbContext(options);

        var entityTypes =
            new[]
            {
                typeof(AssessmentAssuranceReview),
                typeof(AssessmentAssuranceObservation),
                typeof(AssessmentAssuranceComment),
                typeof(AssessmentAssuranceHistory)
            };

        foreach (var type in entityTypes)
        {
            var entity =
                db.Model.FindEntityType(type);

            Assert.NotNull(entity);

            Assert.All(
                entity!.GetForeignKeys(),
                foreignKey =>
                    Assert.Equal(
                        DeleteBehavior.Restrict,
                        foreignKey.DeleteBehavior));
        }

        Assert.True(
            db.Model
                .FindEntityType(
                    typeof(
                        AssessmentAssuranceReview))!
                .FindProperty(
                    nameof(
                        AssessmentAssuranceReview
                            .ConcurrencyToken))!
                .IsConcurrencyToken);

        Assert.True(
            db.Model
                .FindEntityType(
                    typeof(
                        AssessmentAssuranceObservation))!
                .FindProperty(
                    nameof(
                        AssessmentAssuranceObservation
                            .ConcurrencyToken))!
                .IsConcurrencyToken);
    }
}