using System.Diagnostics;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Application.Auditing;

namespace Arty.Api.Services.Auditing;

public sealed class SecurityAuditWriter
    : ISecurityAuditWriter
{
    private readonly ArtyDbContext
        _dbContext;

    private readonly IHttpContextAccessor
        _httpContextAccessor;

    public SecurityAuditWriter(
        ArtyDbContext dbContext,
        IHttpContextAccessor httpContextAccessor)
    {
        _dbContext =
            dbContext;

        _httpContextAccessor =
            httpContextAccessor;
    }

    public async Task WriteAsync(
        SecurityAuditWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(
                request.EventType))
        {
            throw new ArgumentException(
                "Audit event type is required.",
                nameof(request));
        }

        if (string.IsNullOrWhiteSpace(
                request.Outcome))
        {
            throw new ArgumentException(
                "Audit outcome is required.",
                nameof(request));
        }

        var httpContext =
            _httpContextAccessor.HttpContext;

        var correlationId =
            Activity.Current?
                .TraceId
                .ToString();

        if (string.IsNullOrWhiteSpace(
                correlationId))
        {
            correlationId =
                httpContext?
                    .TraceIdentifier;
        }

        var auditEvent =
            new SecurityAuditEvent
            {
                EventType =
                    request.EventType.Trim(),

                Outcome =
                    request.Outcome.Trim(),

                UserId =
                    Normalize(
                        request.UserId),

                TargetOrganizationId =
                    request.TargetOrganizationId,

                ActorOrganizationId =
                    request.ActorOrganizationId,

                AccessPath =
                    Normalize(
                        request.AccessPath),

                Designation =
                    Normalize(
                        request.Designation),

                AccessGrantId =
                    request.AccessGrantId,

                Permission =
                    Normalize(
                        request.Permission),

                Reason =
                    Normalize(
                        request.Reason),

                CorrelationId =
                    Normalize(
                        correlationId),

                RequestMethod =
                    Normalize(
                        httpContext?
                            .Request
                            .Method),

                RequestPath =
                    Normalize(
                        httpContext?
                            .Request
                            .Path
                            .Value),

                OccurredAtUtc =
                    DateTime.UtcNow
            };

        _dbContext.SecurityAuditEvents.Add(
            auditEvent);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
            value)
                ? null
                : value.Trim();
    }
}
