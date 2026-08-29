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

public partial class AssessmentObjectiveOperationalTenantServiceTests
{
    [Fact]
    public async Task
        FinalDetermination_RejectsStaleOperationalConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedAsync(db);

        var preparationService =
            CreateService(
                DirectContext(
                    fixture));

        _ =
            await preparationService
                .UpdateObjectivePreparationStatusesAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectivePreparationStatusesRequest>(
                        (
                            "ExpectedOperationalConcurrencyToken",
                            null
                        ),
                        (
                            "PreparationStatuses",
                            new[]
                            {
                                "NeedsArtifact"
                            }
                        )));

        db.ChangeTracker.Clear();

        var firstState =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .SingleAsync();

        var staleToken =
            firstState.ConcurrencyToken;

        _ =
            await preparationService
                .UpdateObjectivePreparationStatusesAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectivePreparationStatusesRequest>(
                        (
                            "ExpectedOperationalConcurrencyToken",
                            staleToken
                        ),
                        (
                            "PreparationStatuses",
                            new[]
                            {
                                "NeedsDocumentation"
                            }
                        )));

        db.ChangeTracker.Clear();

        var formalService =
            CreateService(
                ExternalContext(
                    fixture,
                    fixture.AssessmentId));

        await ExpectStatusAsync(
            409,
            async () =>
            {
                _ =
                    await formalService
                        .UpdateObjectiveFinalDeterminationAsync(
                            db,
                            fixture.TargetOrganizationId,
                            fixture.AssessmentId,
                            fixture.NodeId,
                            Request<
                                UpdateAssessmentObjectiveFinalDeterminationRequest>(
                                (
                                    "ExpectedAssessmentConcurrencyToken",
                                    fixture.AssessmentConcurrencyToken
                                ),
                                (
                                    "ExpectedExecutionConcurrencyToken",
                                    null
                                ),
                                (
                                    "ExpectedOperationalConcurrencyToken",
                                    staleToken
                                ),
                                (
                                    "FinalDetermination",
                                    "Met"
                                )));
            });

        db.ChangeTracker.Clear();

        var node =
            await db.Set<
                    AssessmentFrameworkNode>()
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Id ==
                        fixture.NodeId);

        Assert.Null(
            node.Determination);

        Assert.Equal(
            2,
            await db.Set<
                    AssessmentObjectiveOperationalRevision>()
                .CountAsync());

        Assert.Equal(
            0,
            await db.Set<
                    AssessmentObjectiveOperationalRevision>()
                .CountAsync(
                    x =>
                        x.EventType ==
                        "ObjectiveFinalDeterminationUpdated"));
    }

    [Fact]
    public async Task
        FinalDetermination_AcceptsCurrentOperationalConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedAsync(db);

        var preparationService =
            CreateService(
                DirectContext(
                    fixture));

        _ =
            await preparationService
                .UpdateObjectivePreparationStatusesAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectivePreparationStatusesRequest>(
                        (
                            "ExpectedOperationalConcurrencyToken",
                            null
                        ),
                        (
                            "PreparationStatuses",
                            new[]
                            {
                                "NeedsDocumentation"
                            }
                        )));

        db.ChangeTracker.Clear();

        var operationalState =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .SingleAsync();

        var currentToken =
            operationalState.ConcurrencyToken;

        var formalService =
            CreateService(
                ExternalContext(
                    fixture,
                    fixture.AssessmentId));

        _ =
            await formalService
                .UpdateObjectiveFinalDeterminationAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectiveFinalDeterminationRequest>(
                        (
                            "ExpectedAssessmentConcurrencyToken",
                            fixture.AssessmentConcurrencyToken
                        ),
                        (
                            "ExpectedExecutionConcurrencyToken",
                            null
                        ),
                        (
                            "ExpectedOperationalConcurrencyToken",
                            currentToken
                        ),
                        (
                            "FinalDetermination",
                            "Met"
                        )));

        db.ChangeTracker.Clear();

        var node =
            await db.Set<
                    AssessmentFrameworkNode>()
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Id ==
                        fixture.NodeId);

        var refreshedState =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            "Met",
            node.Determination);

        Assert.NotEqual(
            currentToken,
            refreshedState.ConcurrencyToken);

        Assert.Equal(
            1,
            await db.Set<
                    AssessmentObjectiveOperationalRevision>()
                .CountAsync(
                    x =>
                        x.EventType ==
                        "ObjectiveFinalDeterminationUpdated"));
    }

    [Fact]
    public async Task
        FinalDetermination_NoOpStillRejectsStaleOperationalConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var fixture =
            await SeedAsync(
                db,
                initialDetermination:
                    "Met");

        var preparationService =
            CreateService(
                DirectContext(
                    fixture));

        _ =
            await preparationService
                .UpdateObjectivePreparationStatusesAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectivePreparationStatusesRequest>(
                        (
                            "ExpectedOperationalConcurrencyToken",
                            null
                        ),
                        (
                            "PreparationStatuses",
                            new[]
                            {
                                "NeedsDocumentation"
                            }
                        )));

        db.ChangeTracker.Clear();

        var firstState =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .SingleAsync();

        var staleToken =
            firstState.ConcurrencyToken;

        _ =
            await preparationService
                .UpdateObjectivePreparationStatusesAsync(
                    db,
                    fixture.TargetOrganizationId,
                    fixture.AssessmentId,
                    fixture.NodeId,
                    Request<
                        UpdateAssessmentObjectivePreparationStatusesRequest>(
                        (
                            "ExpectedOperationalConcurrencyToken",
                            staleToken
                        ),
                        (
                            "PreparationStatuses",
                            new[]
                            {
                                "NeedsArtifact"
                            }
                        )));

        db.ChangeTracker.Clear();

        var formalService =
            CreateService(
                ExternalContext(
                    fixture,
                    fixture.AssessmentId));

        await ExpectStatusAsync(
            409,
            async () =>
            {
                _ =
                    await formalService
                        .UpdateObjectiveFinalDeterminationAsync(
                            db,
                            fixture.TargetOrganizationId,
                            fixture.AssessmentId,
                            fixture.NodeId,
                            Request<
                                UpdateAssessmentObjectiveFinalDeterminationRequest>(
                                (
                                    "ExpectedAssessmentConcurrencyToken",
                                    fixture.AssessmentConcurrencyToken
                                ),
                                (
                                    "ExpectedExecutionConcurrencyToken",
                                    null
                                ),
                                (
                                    "ExpectedOperationalConcurrencyToken",
                                    staleToken
                                ),
                                (
                                    "FinalDetermination",
                                    "Met"
                                )));
            });

        db.ChangeTracker.Clear();

        var node =
            await db.Set<
                    AssessmentFrameworkNode>()
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Id ==
                        fixture.NodeId);

        Assert.Equal(
            "Met",
            node.Determination);

        Assert.Equal(
            0,
            await db.Set<
                    AssessmentObjectiveOperationalRevision>()
                .CountAsync(
                    x =>
                        x.EventType ==
                        "ObjectiveFinalDeterminationUpdated"));
    }
}