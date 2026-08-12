namespace Arty.Application.Auditing;

public interface ISecurityAuditWriter
{
    Task WriteAsync(
        SecurityAuditWriteRequest request,
        CancellationToken cancellationToken = default);
}
