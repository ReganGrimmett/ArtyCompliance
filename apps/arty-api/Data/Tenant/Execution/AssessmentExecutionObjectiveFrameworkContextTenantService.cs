using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

internal sealed record AssessmentObjectiveFrameworkContextResult(
    string ObjectiveCode,
    string? ObjectiveStatement,
    string? ControlCode,
    string? ControlStatement,
    string FrameworkSource);

public sealed partial class AssessmentExecutionTenantService
{
    private static async Task<AssessmentObjectiveFrameworkContextResult>
        LoadObjectiveFrameworkContextAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentFrameworkNodeId,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var objective =
            await db
                .Set<AssessmentFrameworkNode>()
                .AsNoTracking()
                .Where(
                    node =>
                        node.AssessmentId ==
                            assessmentId &&
                        node.Id ==
                            assessmentFrameworkNodeId)
                .Select(
                    node =>
                        new
                        {
                            node.Code,
                            node.FrameworkNodeId,
                            node.ParentAssessmentNodeId
                        })
                .SingleOrDefaultAsync(
                    cancellationToken)
            ?? throw new InvalidOperationException(
                "Assessment Objective framework context could not be resolved.");

        var objectiveStatement =
            await db
                .Set<FrameworkNode>()
                .AsNoTracking()
                .Where(
                    node =>
                        node.Id ==
                            objective.FrameworkNodeId)
                .Select(
                    node =>
                        node.Description)
                .SingleOrDefaultAsync(
                    cancellationToken);

        string? controlCode =
            null;

        string? controlStatement =
            null;

        if (
            objective.ParentAssessmentNodeId
                .HasValue)
        {
            var control =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.AssessmentId ==
                                assessmentId &&
                            node.Id ==
                                objective
                                    .ParentAssessmentNodeId
                                    .Value)
                    .Select(
                        node =>
                            new
                            {
                                node.Code,
                                node.FrameworkNodeId
                            })
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (control is not null)
            {
                controlCode =
                    NormalizeObjectiveFrameworkText(
                        control.Code);

                controlStatement =
                    await db
                        .Set<FrameworkNode>()
                        .AsNoTracking()
                        .Where(
                            node =>
                                node.Id ==
                                    control.FrameworkNodeId)
                        .Select(
                            node =>
                                node.Description)
                        .SingleOrDefaultAsync(
                            cancellationToken);
            }
        }

        var frameworkSource =
            await db.Assessments
                .AsNoTracking()
                .Where(
                    assessment =>
                        assessment.Id ==
                            assessmentId)
                .Select(
                    assessment =>
                        assessment.Framework)
                .SingleOrDefaultAsync(
                    cancellationToken);

        var objectiveCode =
            NormalizeObjectiveFrameworkText(
                objective.Code)
            ?? throw new InvalidOperationException(
                "Assessment Objective code is missing from the pinned framework context.");

        var normalizedFrameworkSource =
            NormalizeObjectiveFrameworkText(
                frameworkSource)
            ?? throw new InvalidOperationException(
                "Assessment Framework source could not be resolved.");

        return new(
            objectiveCode,
            NormalizeObjectiveFrameworkText(
                objectiveStatement),
            controlCode,
            NormalizeObjectiveFrameworkText(
                controlStatement),
            normalizedFrameworkSource);
    }

    private static string?
        NormalizeObjectiveFrameworkText(
            string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        return value.Trim();
    }
}