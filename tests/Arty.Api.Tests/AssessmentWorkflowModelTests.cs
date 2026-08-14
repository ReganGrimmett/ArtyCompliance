using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class AssessmentWorkflowModelTests
{
    [Fact]
    public void WorkflowSequence_IsUniquePerAssessment()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentWorkflowTransition))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                AssessmentWorkflowTransition
                                    .AssessmentId),

                            nameof(
                                AssessmentWorkflowTransition
                                    .SequenceNumber)
                        }));
    }

    [Fact]
    public void WorkflowTransition_IsImmutable()
    {
        using var db = CreateDb();

        var assessment = Assessment();

        var transition =
            new AssessmentWorkflowTransition
            {
                AssessmentId =
                    assessment.Id,

                SequenceNumber =
                    1,

                FromState =
                    "InProgress",

                ToState =
                    "UnderReview",

                TransitionType =
                    "Transition",

                TargetOrganizationId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.AddRange(
            assessment,
            transition);

        db.SaveChanges();

        transition.ToState =
            "Approved";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    [Fact]
    public void UnattributedWorkflowMutation_IsRejected()
    {
        using var db = CreateDb();

        var assessment = Assessment();

        db.Add(assessment);
        db.SaveChanges();

        assessment.WorkflowState =
            "UnderReview";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    private static Assessment Assessment()
    {
        return new Assessment
        {
            Name =
                "Workflow Assessment",

            Framework =
                "CMMC",

            Level =
                "2",

            Revision =
                "2",

            AssessmentType =
                "Self",

            Status =
                "In Progress",

            WorkflowState =
                "InProgress"
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }
}