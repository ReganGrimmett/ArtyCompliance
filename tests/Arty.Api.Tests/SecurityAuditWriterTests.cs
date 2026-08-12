using Arty.Api.Data;
using Arty.Api.Services.Auditing;
using Arty.Application.Auditing;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Auditing;

public sealed class SecurityAuditWriterTests
{
    [Fact]
    public async Task WriteAsync_PersistsSecurityContextAttribution()
    {
        await using var dbContext =
            CreateDbContext();

        var httpContext =
            new DefaultHttpContext
            {
                TraceIdentifier =
                    "trace-154q"
            };

        httpContext.Request.Method =
            "POST";

        httpContext.Request.Path =
            "/api/auth/entra/context/workspace";

        var accessor =
            new HttpContextAccessor
            {
                HttpContext =
                    httpContext
            };

        var writer =
            new SecurityAuditWriter(
                dbContext,
                accessor);

        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var accessGrantId =
            Guid.NewGuid();

        await writer.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    SecurityAuditEventTypes
                        .WorkspaceSelection,

                Outcome:
                    SecurityAuditOutcomes
                        .Succeeded,

                UserId:
                    "user-154q",

                TargetOrganizationId:
                    targetOrganizationId,

                ActorOrganizationId:
                    actorOrganizationId,

                AccessPath:
                    "ProviderDelegated",

                Designation:
                    "Consultant",

                AccessGrantId:
                    accessGrantId));

        var auditEvent =
            await dbContext
                .SecurityAuditEvents
                .SingleAsync();

        Assert.Equal(
            SecurityAuditEventTypes
                .WorkspaceSelection,
            auditEvent.EventType);

        Assert.Equal(
            SecurityAuditOutcomes
                .Succeeded,
            auditEvent.Outcome);

        Assert.Equal(
            "user-154q",
            auditEvent.UserId);

        Assert.Equal(
            targetOrganizationId,
            auditEvent.TargetOrganizationId);

        Assert.Equal(
            actorOrganizationId,
            auditEvent.ActorOrganizationId);

        Assert.Equal(
            "ProviderDelegated",
            auditEvent.AccessPath);

        Assert.Equal(
            "Consultant",
            auditEvent.Designation);

        Assert.Equal(
            accessGrantId,
            auditEvent.AccessGrantId);

        Assert.Equal(
            "POST",
            auditEvent.RequestMethod);

        Assert.Equal(
            "/api/auth/entra/context/workspace",
            auditEvent.RequestPath);

        Assert.False(
            string.IsNullOrWhiteSpace(
                auditEvent.CorrelationId));
    }

    [Fact]
    public async Task WriteAsync_NormalizesOptionalText()
    {
        await using var dbContext =
            CreateDbContext();

        var writer =
            new SecurityAuditWriter(
                dbContext,
                new HttpContextAccessor());

        await writer.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    " security.context.validation ",

                Outcome:
                    " Denied ",

                UserId:
                    " user-1 ",

                AccessPath:
                    " DirectMember ",

                Permission:
                    " artifact.view ",

                Reason:
                    " denied reason "));

        var auditEvent =
            await dbContext
                .SecurityAuditEvents
                .SingleAsync();

        Assert.Equal(
            "security.context.validation",
            auditEvent.EventType);

        Assert.Equal(
            "Denied",
            auditEvent.Outcome);

        Assert.Equal(
            "user-1",
            auditEvent.UserId);

        Assert.Equal(
            "DirectMember",
            auditEvent.AccessPath);

        Assert.Equal(
            "artifact.view",
            auditEvent.Permission);

        Assert.Equal(
            "denied reason",
            auditEvent.Reason);
    }

    [Fact]
    public async Task WriteAsync_RejectsMissingEventType()
    {
        await using var dbContext =
            CreateDbContext();

        var writer =
            new SecurityAuditWriter(
                dbContext,
                new HttpContextAccessor());

        await Assert.ThrowsAsync<
            ArgumentException>(
            () =>
                writer.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            " ",

                        Outcome:
                            SecurityAuditOutcomes
                                .Denied)));
    }

    [Fact]
    public async Task WriteAsync_RejectsMissingOutcome()
    {
        await using var dbContext =
            CreateDbContext();

        var writer =
            new SecurityAuditWriter(
                dbContext,
                new HttpContextAccessor());

        await Assert.ThrowsAsync<
            ArgumentException>(
            () =>
                writer.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .ContextValidation,

                        Outcome:
                            " ")));
    }

    private static ArtyDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new ArtyDbContext(
            options);
    }
}
